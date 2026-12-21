// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
// Edited 2026-11-28: host-pushed allowed sets and mutes live in the room until a host revoke or per-user expiry (330 s
// after the later of the user's last push and last disconnect). A room is evicted once it has no members and no host state.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Rooms, live connections and invalidations. Applies host API control commands. Holds ids and sets only:
    /// no audio, no recording, no storage. All state is in memory and is rebuilt by the host API after a restart.
    /// Room lifetime: host state (allowed sets, mutes) is often pushed before the connection it is for arrives, so a plain
    /// disconnect never drops it. Each user's state expires <see cref="EmptyRoomMaxAgeSeconds"/> after the later of their
    /// last push and last disconnect while they have no live connection (any token minted with it has expired by then).
    /// <see cref="SweepEmptyRooms"/> expires state in every room and evicts rooms with no members and no state left; leave
    /// and the room cap run the same check.
    /// </summary>
    public sealed class VoiceRegistry
    {
        /// <summary>How long an empty room keeps host state after its last host write (the token lifetime plus skew).</summary>
        public const long EmptyRoomMaxAgeSeconds = VoiceTokenFormat.MaxLifetimeSeconds + VoiceTokenFormat.ClockSkewSeconds;

        private readonly ConcurrentDictionary<string, VoiceRoom> _rooms = new ConcurrentDictionary<string, VoiceRoom>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, long> _invalidatedAt = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        private readonly object _createLock = new object();
        private readonly VoiceServerOptions _options;
        private readonly VoiceMetrics _metrics;
        private readonly Func<long> _clock;
        private long _lastCapSweepAt = long.MinValue;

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
        public VoiceRoom? FindRoom(string roomId)
        {
            VoiceRoom? room;
            return _rooms.TryGetValue(roomId, out room) ? room : null;
        }

        /// <summary>Returns the room, creating it, or null when the room cap is reached.</summary>
        public VoiceRoom? GetOrCreateRoom(string roomId)
        {
            VoiceRoom? room;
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
                    long now = _clock();
                    if (now != _lastCapSweepAt)
                    {
                        // At most one scan per second at the cap, so a flood of new room ids cannot make every create O(rooms).
                        _lastCapSweepAt = now;
                        SweepEmptyRooms();
                    }
                }
                if (_rooms.Count >= _options.MaxRooms)
                {
                    LogMessage.Warning("Voice room cap reached", new (string Key, object? Value)[] { ("maxRooms", _options.MaxRooms) });
                    return null;
                }
                room = new VoiceRoom(roomId, _options.MaxAllowedPerListener);
                _rooms[roomId] = room;
                _metrics.RoomOpened();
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
        public VoiceRoom? Admit(IVoiceConnection connection, long issuedAtUnixSeconds, out VoiceCloseReason rejectReason)
        {
            rejectReason = VoiceCloseReason.None;
            if (IsInvalidated(connection.UserId, issuedAtUnixSeconds))
            {
                rejectReason = VoiceCloseReason.Invalidated;
                return null;
            }
            while (true)
            {
                VoiceRoom? room = GetOrCreateRoom(connection.RoomId);
                if (room == null)
                {
                    rejectReason = VoiceCloseReason.ServerFull;
                    return null;
                }
                IVoiceConnection? previous;
                if (!room.Attach(connection, out previous))
                {
                    // Evicted between lookup and attach; the dictionary entry is already gone, so resolve again.
                    continue;
                }
                // Attach made this connection the room's member for its user, so one live member joined; the replaced
                // connection, when there was one, is no longer a member and leaves here (net zero on the gauge).
                _metrics.PlayerJoined();
                if (previous != null && !object.ReferenceEquals(previous, connection))
                {
                    _metrics.PlayerLeft();
                }
                // Invalidate writes its timestamp before it scans rooms. Re-checking after Attach closes the window between
                // the first check and Attach: either that scan saw this member and removed it, or this check sees the time.
                if (IsInvalidated(connection.UserId, issuedAtUnixSeconds))
                {
                    if (room.DetachCurrent(connection, _clock()))
                    {
                        _metrics.PlayerLeft();
                        EvictIfEmpty(room, HostStateCutoff());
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

        /// <summary>
        /// Removes the connection from its room if it is still the member there. Host state stays for the next connection;
        /// the room is evicted only when it is empty and its host state is gone or expired.
        /// </summary>
        public void Remove(IVoiceConnection connection)
        {
            VoiceRoom? room = FindRoom(connection.RoomId);
            if (room != null && room.DetachCurrent(connection, _clock()))
            {
                _metrics.PlayerLeft();
                EvictIfEmpty(room, HostStateCutoff());
            }
        }

        /// <summary>Expires per-user host state older than <see cref="EmptyRoomMaxAgeSeconds"/> in every room and evicts rooms left with no members and no state. Returns rooms evicted.</summary>
        public int SweepEmptyRooms()
        {
            long cutoff = HostStateCutoff();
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
                    VoiceRoom? room = FindRoom(command.RoomId);
                    if (room != null)
                    {
                        IVoiceConnection? connection = room.Revoke(command.UserId, _clock());
                        if (connection != null)
                        {
                            _metrics.PlayerLeft();
                            _metrics.CountKick();
                            connection.Close(VoiceCloseReason.Kicked);
                        }
                        EvictIfEmpty(room, HostStateCutoff());
                    }
                    return VoiceControlStatus.Ok;
                }
                case VoiceControlOp.Invalidate:
                    Invalidate(command.UserId, nowUnixSeconds);
                    return VoiceControlStatus.Ok;
                case VoiceControlOp.CloseRoom:
                {
                    VoiceRoom? room;
                    if (_rooms.TryRemove(command.RoomId, out room))
                    {
                        _metrics.RoomClosed();
                        List<IVoiceConnection> members = room.RemoveAllMembers();
                        for (int i = 0; i < members.Count; i++)
                        {
                            members[i].Close(VoiceCloseReason.RoomClosed);
                        }
                        _metrics.PlayersLeft(members.Count);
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
            long hostStateCutoff = now - EmptyRoomMaxAgeSeconds;
            foreach (KeyValuePair<string, VoiceRoom> pair in _rooms)
            {
                IVoiceConnection? connection = pair.Value.Revoke(userId, now);
                if (connection != null)
                {
                    _metrics.PlayerLeft();
                    connection.Close(VoiceCloseReason.Invalidated);
                    dropped++;
                }
                EvictIfEmpty(pair.Value, hostStateCutoff);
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
                // Only the call that actually removes the entry counts the room out, as in EvictIfEmpty and CloseRoom. A
                // room a concurrent sweep, CloseRoom or Invalidate already removed is not counted twice, and a room added
                // while this loop runs is left to normal eviction rather than dropped silently.
                if (!_rooms.TryRemove(new KeyValuePair<string, VoiceRoom>(pair.Key, pair.Value)))
                {
                    continue;
                }
                _metrics.RoomClosed();
                List<IVoiceConnection> members = pair.Value.RemoveAllMembers();
                for (int i = 0; i < members.Count; i++)
                {
                    members[i].Close(reason);
                }
                _metrics.PlayersLeft(members.Count);
            }
        }

        private VoiceControlStatus ApplyToRoom(VoiceControlCommand command)
        {
            while (true)
            {
                VoiceRoom? room = GetOrCreateRoom(command.RoomId);
                if (room == null)
                {
                    return VoiceControlStatus.RoomLimitReached;
                }
                long now = _clock();
                bool applied;
                switch (command.Op)
                {
                    case VoiceControlOp.SetAllowed:
                        applied = room.SetAllowed(command.UserId, command.Add, now);
                        break;
                    case VoiceControlOp.ChangeAllowed:
                        applied = room.ChangeAllowed(command.UserId, command.Add, command.Remove, now);
                        break;
                    default:
                        applied = room.SetMuted(command.UserId, command.Op == VoiceControlOp.Mute, now);
                        break;
                }
                if (applied)
                {
                    return VoiceControlStatus.Ok;
                }
                // Evicted between lookup and apply; resolve the room again.
            }
        }

        private long HostStateCutoff()
        {
            return _clock() - EmptyRoomMaxAgeSeconds;
        }

        private bool EvictIfEmpty(VoiceRoom room, long hostStateCutoff)
        {
            if (!room.TryEvict(hostStateCutoff))
            {
                return false;
            }
            // Only the call that actually removes the entry counts the room out; a room already removed by a concurrent
            // CloseRoom is not counted twice.
            if (!_rooms.TryRemove(new KeyValuePair<string, VoiceRoom>(room.Id, room)))
            {
                return true;
            }
            _metrics.RoomClosed();
            return true;
        }
    }
}
