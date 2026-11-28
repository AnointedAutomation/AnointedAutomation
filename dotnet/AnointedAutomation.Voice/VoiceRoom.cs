// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-28 Jesus is King ✝️
using System.Collections.Generic;

namespace AnointedAutomation.Voice
{
    /// <summary>A live member of a room as the registry sees it. The server's TLS connection implements it; tests use fakes.</summary>
    public interface IVoiceConnection
    {
        /// <summary>Server-assigned connection id (logged instead of anything about the person).</summary>
        long ConnectionId { get; }

        /// <summary>User id from the validated token.</summary>
        string UserId { get; }

        /// <summary>Room id from the validated token.</summary>
        string RoomId { get; }

        /// <summary>Queues a whole outbound frame. Must not block; returns frames dropped to make room.</summary>
        int Enqueue(byte[] frame);

        /// <summary>Closes the connection with a reason. Safe to call more than once and from any thread.</summary>
        void Close(VoiceCloseReason reason);
    }

    /// <summary>
    /// One voice room: who is connected, who may hear whom, and who is muted. Allowed sets and mutes are host state: the
    /// host API pushes them, often before the connection they are for arrives, so they belong to the room and not to
    /// live membership. A plain disconnect never drops them; only a host revoke (Kick, Invalidate), CloseRoom or room
    /// eviction does. A room with no members is evictable once it holds no host state or its last host write is older
    /// than the caller's cutoff (the token lifetime), which keeps memory bounded. Authority by construction: audio from a speaker
    /// is enqueued ONLY to listeners whose allowed set (pushed by the host API) contains that speaker. No set means hear nothing.
    /// Keeps a reverse index (speaker to audience) so forwarding costs O(audience), not O(room), which matters for a
    /// proximity room holding a whole scene.
    /// </summary>
    public sealed class VoiceRoom
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, IVoiceConnection> _members = new Dictionary<string, IVoiceConnection>();
        private readonly Dictionary<string, HashSet<string>> _hearable = new Dictionary<string, HashSet<string>>();
        private readonly Dictionary<string, HashSet<string>> _audience = new Dictionary<string, HashSet<string>>();
        private readonly HashSet<string> _muted = new HashSet<string>();
        private readonly int _maxAllowedPerListener;
        private long _hostStateAt;
        private bool _evicted;

        /// <summary>Creates an empty room with no host state.</summary>
        public VoiceRoom(string id, int maxAllowedPerListener)
        {
            Id = id;
            _maxAllowedPerListener = maxAllowedPerListener;
        }

        /// <summary>True once the registry evicted this room; every mutator then refuses and the caller re-resolves the room.</summary>
        public bool IsEvicted
        {
            get { lock (_lock) { return _evicted; } }
        }

        /// <summary>The opaque room id.</summary>
        public string Id { get; }

        /// <summary>Listeners holding an allowed set.</summary>
        public int AllowedSetCount
        {
            get { lock (_lock) { return _hearable.Count; } }
        }

        /// <summary>Live members.</summary>
        public int MemberCount
        {
            get { lock (_lock) { return _members.Count; } }
        }

        /// <summary>
        /// Adds a member. Returns false when the room was evicted (the caller re-resolves the room). previous is the older
        /// connection of the same user it replaced (to be closed), or null.
        /// </summary>
        public bool Attach(IVoiceConnection connection, out IVoiceConnection previous)
        {
            lock (_lock)
            {
                previous = null;
                if (_evicted)
                {
                    return false;
                }
                _members.TryGetValue(connection.UserId, out previous);
                _members[connection.UserId] = connection;
                return true;
            }
        }

        /// <summary>
        /// Removes the member only if it is still this exact connection (a replacement stays). Host state (allowed sets,
        /// mutes) is kept for the next connection. Returns true when the room is now empty (an eviction candidate).
        /// </summary>
        public bool Detach(IVoiceConnection connection)
        {
            lock (_lock)
            {
                IVoiceConnection current;
                if (_members.TryGetValue(connection.UserId, out current) && object.ReferenceEquals(current, connection))
                {
                    _members.Remove(connection.UserId);
                }
                return _members.Count == 0;
            }
        }

        /// <summary>
        /// Host revoke (Kick, Invalidate): removes the user's allowed set and returns the user's live connection, or null
        /// when not connected. Mutes stay, since a mute is the host's decision about that speaker in this room.
        /// </summary>
        public IVoiceConnection Revoke(string userId)
        {
            lock (_lock)
            {
                HashSet<string> hearable;
                if (_hearable.TryGetValue(userId, out hearable))
                {
                    foreach (string speaker in hearable)
                    {
                        RemoveAudience(speaker, userId);
                    }
                    _hearable.Remove(userId);
                }
                IVoiceConnection current;
                if (_members.TryGetValue(userId, out current))
                {
                    _members.Remove(userId);
                    return current;
                }
                return null;
            }
        }

        /// <summary>
        /// Marks the room evicted when it has no members and either holds no host state or its last host write happened at
        /// or before hostStateCutoff (monotonic seconds). Returns true when evicted.
        /// </summary>
        public bool TryEvict(long hostStateCutoff)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return true;
                }
                if (_members.Count != 0)
                {
                    return false;
                }
                bool hasHostState = _hearable.Count != 0 || _muted.Count != 0;
                if (hasHostState && _hostStateAt > hostStateCutoff)
                {
                    return false;
                }
                _evicted = true;
                return true;
            }
        }

        /// <summary>Removes and returns every member (room close, shutdown).</summary>
        public List<IVoiceConnection> RemoveAllMembers()
        {
            lock (_lock)
            {
                List<IVoiceConnection> all = new List<IVoiceConnection>(_members.Values);
                _members.Clear();
                _evicted = true;
                return all;
            }
        }

        /// <summary>Replaces the listener's allowed set; now (monotonic seconds) stamps the host state. The listener itself and ids beyond the cap are ignored. False when evicted.</summary>
        public bool SetAllowed(string listenerId, IReadOnlyList<string> speakerIds, long now)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return false;
                }
                _hostStateAt = now;
                HashSet<string> current;
                if (_hearable.TryGetValue(listenerId, out current))
                {
                    foreach (string speaker in current)
                    {
                        RemoveAudience(speaker, listenerId);
                    }
                    current.Clear();
                }
                else
                {
                    current = new HashSet<string>();
                }
                for (int i = 0; i < speakerIds.Count; i++)
                {
                    AddPair(current, listenerId, speakerIds[i]);
                }
                if (current.Count == 0)
                {
                    _hearable.Remove(listenerId);
                }
                else
                {
                    _hearable[listenerId] = current;
                }
                return true;
            }
        }

        /// <summary>Adds and removes speakers in the listener's allowed set (removes applied after adds); now stamps the host state. False when evicted.</summary>
        public bool ChangeAllowed(string listenerId, IReadOnlyList<string> addIds, IReadOnlyList<string> removeIds, long now)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return false;
                }
                _hostStateAt = now;
                HashSet<string> current;
                if (!_hearable.TryGetValue(listenerId, out current))
                {
                    current = new HashSet<string>();
                }
                for (int i = 0; i < addIds.Count; i++)
                {
                    AddPair(current, listenerId, addIds[i]);
                }
                for (int i = 0; i < removeIds.Count; i++)
                {
                    if (current.Remove(removeIds[i]))
                    {
                        RemoveAudience(removeIds[i], listenerId);
                    }
                }
                if (current.Count == 0)
                {
                    _hearable.Remove(listenerId);
                }
                else
                {
                    _hearable[listenerId] = current;
                }
                return true;
            }
        }

        /// <summary>True when the listener may hear the speaker.</summary>
        public bool IsAllowed(string listenerId, string speakerId)
        {
            lock (_lock)
            {
                HashSet<string> current;
                return _hearable.TryGetValue(listenerId, out current) && current.Contains(speakerId);
            }
        }

        /// <summary>Mutes or unmutes a speaker in this room (decided by the host API, never by the client); now stamps the host state. False when evicted.</summary>
        public bool SetMuted(string userId, bool muted, long now)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return false;
                }
                _hostStateAt = now;
                if (muted)
                {
                    _muted.Add(userId);
                }
                else
                {
                    _muted.Remove(userId);
                }
                return true;
            }
        }

        /// <summary>True when the user is muted here.</summary>
        public bool IsMuted(string userId)
        {
            lock (_lock)
            {
                return _muted.Contains(userId);
            }
        }

        /// <summary>
        /// Enqueues the frame to every connected listener allowed to hear the speaker. Returns how many listeners got it;
        /// droppedFromQueues counts oldest frames dropped from full listener queues. A muted speaker reaches nobody.
        /// </summary>
        public int Forward(string speakerId, byte[] frame, out int droppedFromQueues)
        {
            droppedFromQueues = 0;
            int delivered = 0;
            lock (_lock)
            {
                if (_muted.Contains(speakerId))
                {
                    return 0;
                }
                HashSet<string> listeners;
                if (!_audience.TryGetValue(speakerId, out listeners))
                {
                    return 0;
                }
                foreach (string listenerId in listeners)
                {
                    IVoiceConnection connection;
                    if (_members.TryGetValue(listenerId, out connection))
                    {
                        droppedFromQueues += connection.Enqueue(frame);
                        delivered++;
                    }
                }
            }
            return delivered;
        }

        private void AddPair(HashSet<string> hearable, string listenerId, string speakerId)
        {
            if (speakerId == null || string.Equals(speakerId, listenerId, System.StringComparison.Ordinal) || hearable.Count >= _maxAllowedPerListener)
            {
                return;
            }
            if (!hearable.Add(speakerId))
            {
                return;
            }
            HashSet<string> listeners;
            if (!_audience.TryGetValue(speakerId, out listeners))
            {
                listeners = new HashSet<string>();
                _audience[speakerId] = listeners;
            }
            listeners.Add(listenerId);
        }

        private void RemoveAudience(string speakerId, string listenerId)
        {
            HashSet<string> listeners;
            if (_audience.TryGetValue(speakerId, out listeners))
            {
                listeners.Remove(listenerId);
                if (listeners.Count == 0)
                {
                    _audience.Remove(speakerId);
                }
            }
        }
    }
}
