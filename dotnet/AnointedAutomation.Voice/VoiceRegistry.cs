// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-28 Jesus is King ✝️
using System.Collections.Concurrent;
using System.Collections.Generic;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Rooms, live connections and invalidations. Applies host API control commands. Holds ids and sets only:
    /// no audio, no recording, no storage. All state is in memory and is rebuilt by the host API after a restart.
    /// </summary>
    public sealed class VoiceRegistry
    {
        private readonly ConcurrentDictionary<string, VoiceRoom> _rooms = new ConcurrentDictionary<string, VoiceRoom>(System.StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, long> _invalidatedAt = new ConcurrentDictionary<string, long>(System.StringComparer.Ordinal);
        private readonly object _createLock = new object();
        private readonly VoiceServerOptions _options;
        private readonly VoiceMetrics _metrics;

        /// <summary>Creates an empty registry.</summary>
        public VoiceRegistry(VoiceServerOptions options, VoiceMetrics metrics)
        {
            _options = options;
            _metrics = metrics;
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
                room = new VoiceRoom(roomId, _options.MaxAllowedPerListener);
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
            VoiceRoom room = GetOrCreateRoom(connection.RoomId);
            if (room == null)
            {
                rejectReason = VoiceCloseReason.ServerFull;
                return null;
            }
            IVoiceConnection previous = room.Attach(connection);
            if (previous != null && !object.ReferenceEquals(previous, connection))
            {
                previous.Close(VoiceCloseReason.Replaced);
            }
            return room;
        }

        /// <summary>Removes the connection from its room if it is still the member there.</summary>
        public void Remove(IVoiceConnection connection)
        {
            VoiceRoom room = FindRoom(connection.RoomId);
            if (room != null)
            {
                room.Detach(connection);
            }
        }

        /// <summary>Applies one control command from the host API.</summary>
        public VoiceControlStatus Apply(VoiceControlCommand command, long nowUnixSeconds)
        {
            _metrics.CountControl();
            switch (command.Op)
            {
                case VoiceControlOp.SetAllowed:
                {
                    VoiceRoom room = GetOrCreateRoom(command.RoomId);
                    if (room == null)
                    {
                        return VoiceControlStatus.RoomLimitReached;
                    }
                    room.SetAllowed(command.UserId, command.Add);
                    return VoiceControlStatus.Ok;
                }
                case VoiceControlOp.ChangeAllowed:
                {
                    VoiceRoom room = GetOrCreateRoom(command.RoomId);
                    if (room == null)
                    {
                        return VoiceControlStatus.RoomLimitReached;
                    }
                    room.ChangeAllowed(command.UserId, command.Add, command.Remove);
                    return VoiceControlStatus.Ok;
                }
                case VoiceControlOp.Mute:
                case VoiceControlOp.Unmute:
                {
                    VoiceRoom room = GetOrCreateRoom(command.RoomId);
                    if (room == null)
                    {
                        return VoiceControlStatus.RoomLimitReached;
                    }
                    room.SetMuted(command.UserId, command.Op == VoiceControlOp.Mute);
                    return VoiceControlStatus.Ok;
                }
                case VoiceControlOp.Kick:
                {
                    VoiceRoom room = FindRoom(command.RoomId);
                    if (room != null)
                    {
                        IVoiceConnection connection = room.RemoveMember(command.UserId);
                        if (connection != null)
                        {
                            _metrics.CountKick();
                            connection.Close(VoiceCloseReason.Kicked);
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
            foreach (KeyValuePair<string, VoiceRoom> pair in _rooms)
            {
                IVoiceConnection connection = pair.Value.RemoveMember(userId);
                if (connection != null)
                {
                    connection.Close(VoiceCloseReason.Invalidated);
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
        }
    }
}
