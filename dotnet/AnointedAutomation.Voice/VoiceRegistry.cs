// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-28 Jesus is King ✝️
// Edited 2026-11-28: rooms are evicted when their last member leaves or when they stay empty past the sweep age,
// and a departing member's allowed set is dropped, so memory follows live rooms instead of growing until MaxRooms.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Rooms, live connections and invalidations. Applies host API control commands. Holds ids and sets only:
    /// no audio, no recording, no storage. All state is in memory and is rebuilt by the host API after a restart.
    /// Room lifetime: a room is evicted (with its sets and mutes) when its last member leaves. A room the host API
    /// prepared but nobody joined is evicted by <see cref="SweepEmptyRooms"/> once it has been empty for
    /// <see cref="EmptyRoomMaxAgeSeconds"/>; the host API pushes mutes and allowed sets again when it mints the next token.
    /// </summary>
    public sealed class VoiceRegistry
    {
        /// <summary>How long a room may stay empty before the sweep evicts it (the token lifetime plus skew).</summary>
        public const long EmptyRoomMaxAgeSeconds = VoiceTokenFormat.MaxLifetimeSeconds + VoiceTokenFormat.ClockSkewSeconds;

        private readonly ConcurrentDictionary<string, VoiceRoom> _rooms = new ConcurrentDictionary<string, VoiceRoom>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, long> _invalidatedAt = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        private readonly object _createLock = new object();
        private readonly VoiceServerOptions _options;
        private readonly VoiceMetrics _metrics;
        private readonly Func<long> _clock;

        /// <summary>Creates an empty registry on the monotonic clock.</summary>
        public VoiceRegistry(VoiceServerOptions options, VoiceMetrics metrics)
            : this(options, metrics, MonotonicSeconds)
        {
        }

        /// <summary>Creates an empty registry with an explicit monotonic seconds clock (tests drive time with it).</summary>
        public VoiceRegistry(VoiceServerOptions options, VoiceMetrics metrics, Func<long> monotonicSecondsClock)
        {
            if (options == null) { throw new ArgumentNullException(nameof(options)); }
            if (metrics == null) { throw new ArgumentNullException(nameof(metrics)); }
            if (monotonicSecondsClock == null) { throw new ArgumentNullException(nameof(monotonicSecondsClock)); }
            _options = options;
            _metrics = metrics;
            _clock = monotonicSecondsClock;
        }

        /// <summary>Seconds since boot, never goes backwards.</summary>
        public static long MonotonicSeconds()
        {
            return Environment.TickCount64 / 1000;
        }

        /// <summary>Rooms currently held.</summary>
        public int RoomCount
        {
            get { return _rooms.Count; }
        }

        /// <summary>Returns the room or null.</summary>
        public VoiceRoom FindRoom(string roomId)
        {
            VoiceRoom room;
            return _rooms.TryGetValue(roomId, out room) ? room : null;
        }

        /// <summary>Returns the room, creating it, or null when the room cap is reached.</summary>
        public VoiceRoom GetOrCreateRoom(string roomId)
        {
            VoiceRoom room;
            if (_rooms.TryGetValue(roomId, out room))
            {
                return room;
            }
            lock (_createLock)
            {
                if (_rooms.TryGetValue(roomId, out room))
                {
                    return room;
                }
                if (_rooms.Count >= _options.MaxRooms)
                {
                    LogMessage.Warning("Voice room cap reached", ("maxRooms", _options.MaxRooms));
                    return null;
                }
                room = new VoiceRoom(roomId, _options.MaxAllowedPerListener, _clock());
                _rooms[roomId] = room;
                return room;
            }
        }

        /// <summary>True when the user was invalidated at or after the token's issue time.</summary>
        public bool IsInvalidated(string userId, long issuedAtUnixSeconds)
        {
            long at;
            return _invalidatedAt.TryGetValue(userId, out at) && issuedAtUnixSeconds <= at;
        }

        /// <summary>
        /// Admits a connection whose token was validated. Returns the room, or null when the user was invalidated after the
        /// token was minted or the room cap is reached. A previous connection of the same user in the room is closed.
        /// </summary>
        public VoiceRoom Admit(IVoiceConnection connection, long issuedAtUnixSeconds, out VoiceCloseReason rejectReason)
        {
            rejectReason = VoiceCloseReason.None;
            if (IsInvalidated(connection.UserId, issuedAtUnixSeconds))
            {
                rejectReason = VoiceCloseReason.Invalidated;
                return null;
            }
            while (true)
            {
                VoiceRoom room = GetOrCreateRoom(connection.RoomId);
                if (room == null)
                {
                    rejectReason = VoiceCloseReason.ServerFull;
                    return null;
                }
                IVoiceConnection previous;
                if (!room.Attach(connection, out previous))
                {
                    // Evicted between lookup and attach; the dictionary entry is already gone, so resolve again.
                    continue;
                }
                // Invalidate writes its timestamp before it scans rooms. Re-checking after Attach closes the window between
                // the first check and Attach: either that scan saw this member and removed it, or this check sees the time.
                if (IsInvalidated(connection.UserId, issuedAtUnixSeconds))
                {
                    if (room.Detach(connection, _clock()))
                    {
                        EvictIfEmpty(room, long.MaxValue);
                    }
                    if (previous != null && !object.ReferenceEquals(previous, connection))
                    {
                        previous.Close(VoiceCloseReason.Invalidated);
                    }
                    rejectReason = VoiceCloseReason.Invalidated;
                    return null;
                }
                if (previous != null && !object.ReferenceEquals(previous, connection))
                {
                    previous.Close(VoiceCloseReason.Replaced);
                }
                return room;
            }
        }

        /// <summary>Removes the connection from its room if it is still the member there, evicting the room when empty.</summary>
        public void Remove(IVoiceConnection connection)
        {
            VoiceRoom room = FindRoom(connection.RoomId);
            if (room != null && room.Detach(connection, _clock()))
            {
                EvictIfEmpty(room, long.MaxValue);
            }
        }

        /// <summary>Evicts every room that has had no members for at least <see cref="EmptyRoomMaxAgeSeconds"/>. Returns how many.</summary>
        public int SweepEmptyRooms()
        {
            long cutoff = _clock() - EmptyRoomMaxAgeSeconds;
            int evicted = 0;
            foreach (KeyValuePair<string, VoiceRoom> pair in _rooms)
            {
                if (EvictIfEmpty(pair.Value, cutoff))
                {
                    evicted++;
                }
            }
            return evicted;
        }

        /// <summary>Applies one control command from the host API.</summary>
        public VoiceControlStatus Apply(VoiceControlCommand command, long nowUnixSeconds)
        {
            _metrics.CountControl();
            switch (command.Op)
            {
                case VoiceControlOp.SetAllowed:
                case VoiceControlOp.ChangeAllowed:
                case VoiceControlOp.Mute:
                case VoiceControlOp.Unmute:
                    return ApplyToRoom(command);
                case VoiceControlOp.Kick:
                {
                    VoiceRoom room = FindRoom(command.RoomId);
                    if (room != null)
                    {
                        IVoiceConnection connection = room.RemoveMember(command.UserId, _clock());
                        if (connection != null)
                        {
                            _metrics.CountKick();
                            connection.Close(VoiceCloseReason.Kicked);
                            EvictIfEmpty(room, long.MaxValue);
                        }
                    }
                    return VoiceControlStatus.Ok;
                }
                case VoiceControlOp.Invalidate:
                    Invalidate(command.UserId, nowUnixSeconds);
                    return VoiceControlStatus.Ok;
                case VoiceControlOp.CloseRoom:
                {
                    VoiceRoom room;
                    if (_rooms.TryRemove(command.RoomId, out room))
                    {
                        List<IVoiceConnection> members = room.RemoveAllMembers();
                        for (int i = 0; i < members.Count; i++)
                        {
                            members[i].Close(VoiceCloseReason.RoomClosed);
                        }
                    }
                    return VoiceControlStatus.Ok;
                }
                default:
                    return VoiceControlStatus.Malformed;
            }
        }

        /// <summary>
        /// Drops every live connection of the user and rejects tokens issued at or before now. Entries older than the
        /// token lifetime are pruned, since any token they could block has expired.
        /// </summary>
        public int Invalidate(string userId, long nowUnixSeconds)
        {
            _invalidatedAt[userId] = nowUnixSeconds;
            _metrics.CountInvalidation();
            int dropped = 0;
            long now = _clock();
            foreach (KeyValuePair<string, VoiceRoom> pair in _rooms)
            {
                IVoiceConnection connection = pair.Value.RemoveMember(userId, now);
                if (connection != null)
                {
                    connection.Close(VoiceCloseReason.Invalidated);
                    EvictIfEmpty(pair.Value, long.MaxValue);
                    dropped++;
                }
            }
            long cutoff = nowUnixSeconds - VoiceTokenFormat.MaxLifetimeSeconds - VoiceTokenFormat.ClockSkewSeconds;
            foreach (KeyValuePair<string, long> pair in _invalidatedAt)
            {
                if (pair.Value < cutoff)
                {
                    long ignored;
                    _invalidatedAt.TryRemove(pair.Key, out ignored);
                }
            }
            return dropped;
        }

        /// <summary>Closes every connection in every room (server stop).</summary>
        public void CloseAll(VoiceCloseReason reason)
        {
            foreach (KeyValuePair<string, VoiceRoom> pair in _rooms)
            {
                List<IVoiceConnection> members = pair.Value.RemoveAllMembers();
                for (int i = 0; i < members.Count; i++)
                {
                    members[i].Close(reason);
                }
            }
            _rooms.Clear();
        }

        private VoiceControlStatus ApplyToRoom(VoiceControlCommand command)
        {
            while (true)
            {
                VoiceRoom room = GetOrCreateRoom(command.RoomId);
                if (room == null)
                {
                    return VoiceControlStatus.RoomLimitReached;
                }
                bool applied;
                switch (command.Op)
                {
                    case VoiceControlOp.SetAllowed:
                        applied = room.SetAllowed(command.UserId, command.Add);
                        break;
                    case VoiceControlOp.ChangeAllowed:
                        applied = room.ChangeAllowed(command.UserId, command.Add, command.Remove);
                        break;
                    default:
                        applied = room.SetMuted(command.UserId, command.Op == VoiceControlOp.Mute);
                        break;
                }
                if (applied)
                {
                    return VoiceControlStatus.Ok;
                }
                // Evicted between lookup and apply; resolve the room again.
            }
        }

        private bool EvictIfEmpty(VoiceRoom room, long emptyCutoff)
        {
            if (!room.TryEvict(emptyCutoff))
            {
                return false;
            }
            _rooms.TryRemove(new KeyValuePair<string, VoiceRoom>(room.Id, room));
            return true;
        }
    }
}
