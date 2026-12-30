// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System.Collections.Generic;

using System.Linq;
namespace AnointedAutomation.Voice
{
    /// <summary>A live member of a room as the registry sees it. The server's TLS connection implements it; tests use fakes.</summary>
    public interface IVoiceConnection
    {
        /// <summary>Server-assigned connection id (logged instead of anything about the person).</summary>
        long ConnectionId { get; }

        /// <summary>Room id from the validated token.</summary>
        string RoomId { get; }

        /// <summary>User id from the validated token.</summary>
        string UserId { get; }

        /// <summary>Closes the connection with a reason. Safe to call more than once and from any thread.</summary>
        void Close(VoiceCloseReason reason);

        /// <summary>Queues a whole outbound frame. Must not block; returns frames dropped to make room.</summary>
        int Enqueue(byte[] frame);

        /// <summary>Queues a whole outbound media frame in the separate media queue. Must not block; returns frames dropped to make room.</summary>
        int EnqueueMedia(byte[] frame);
    }

    /// <summary>
    /// One voice room: who is connected, who may hear whom, and who is muted. Allowed sets and mutes are host state: the
    /// host API pushes them, often before the connection they are for arrives, so a disconnect does not drop them. Each
    /// user's host state carries its own stamp (the later of the last host push and the last disconnect); once the user has
    /// no live connection and that stamp is older than the caller's cutoff (the token lifetime), the state expires. A host
    /// revoke (Kick, Invalidate), CloseRoom or room eviction drops it at once. A room with no members and no host state left
    /// is evictable, so memory stays bounded in both empty and long-lived occupied rooms. Authority by construction: audio
    /// from a speaker is enqueued ONLY to live listeners whose allowed set contains that speaker. No set means hear nothing.
    /// The reverse index (speaker to audience) holds live listeners only, so forwarding costs O(live audience).
    /// </summary>
    public sealed class VoiceRoom
    {
        private readonly int _maxAllowedPerListener;
        private readonly Dictionary<string, HashSet<string>> _audience = new Dictionary<string, HashSet<string>>();
        private readonly List<string> _expireScratch = new List<string>();
        private readonly Dictionary<string, HashSet<string>> _hearable = new Dictionary<string, HashSet<string>>();
        private readonly object _lock = new object();
        private readonly Dictionary<string, IVoiceConnection> _members = new Dictionary<string, IVoiceConnection>();
        private readonly HashSet<string> _muted = new HashSet<string>();
        private readonly Dictionary<string, long> _stateStamp = new Dictionary<string, long>();
        private bool _evicted;

        /// <summary>Creates an empty room with no host state.</summary>
        public VoiceRoom(string id, int maxAllowedPerListener)
        {
            Id = id;
            _maxAllowedPerListener = maxAllowedPerListener;
        }

        /// <summary>Listeners holding an allowed set.</summary>
        public int AllowedSetCount
        {
            get { lock (_lock) { return _hearable.Count; } }
        }

        /// <summary>The opaque room id.</summary>
        public string Id { get; }

        /// <summary>True once the registry evicted this room; every mutator then refuses and the caller re-resolves the room.</summary>
        public bool IsEvicted
        {
            get { lock (_lock) { return _evicted; } }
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
        public bool Attach(IVoiceConnection connection, out IVoiceConnection? previous)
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
                if (previous == null)
                {
                    HashSet<string>? hearable;
                    if (_hearable.TryGetValue(connection.UserId, out hearable))
                    {
                        foreach (string speaker in hearable)
                        {
                            AddAudience(speaker, connection.UserId);
                        }
                    }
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
                _stateStamp[listenerId] = now;
                HashSet<string>? current;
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

        /// <summary>
        /// Removes the member only if it is still this exact connection (a replacement stays). Host state (allowed sets,
        /// mutes) is kept for the next connection until it expires, counted from now (monotonic seconds). Returns true when
        /// the room is now empty (an eviction candidate).
        /// </summary>
        public bool Detach(IVoiceConnection connection, long now)
        {
            lock (_lock)
            {
                DetachCurrent(connection, now);
                return _members.Count == 0;
            }
        }

        /// <summary>
        /// Drops the allowed set and mute of every user with no live connection whose stamp is at or before
        /// hostStateCutoff (monotonic seconds). Returns how many users expired.
        /// </summary>
        public int ExpireHostState(long hostStateCutoff)
        {
            lock (_lock)
            {
                return ExpireLocked(hostStateCutoff);
            }
        }

        /// <summary>
        /// Enqueues the frame to every connected listener allowed to hear the speaker. Returns how many listeners got it;
        /// droppedFromQueues counts oldest frames dropped from full listener queues. A muted speaker reaches nobody.
        /// </summary>
        public int Forward(string speakerId, byte[] frame, out int droppedFromQueues)
        {
            return ForwardToAllowed(speakerId, frame, false, out droppedFromQueues);
        }

        /// <summary>
        /// Enqueues the media frame to every connected listener allowed to hear the speaker, in the separate media queue.
        /// Returns how many listeners got it; droppedFromQueues counts oldest frames dropped from full media queues.
        /// A muted speaker reaches nobody, so mute covers audio, video and screen share.
        /// </summary>
        public int ForwardMedia(string speakerId, byte[] frame, out int droppedFromQueues)
        {
            return ForwardToAllowed(speakerId, frame, true, out droppedFromQueues);
        }

        /// <summary>True when the listener may hear the speaker.</summary>
        public bool IsAllowed(string listenerId, string speakerId)
        {
            lock (_lock)
            {
                HashSet<string>? current;
                return _hearable.TryGetValue(listenerId, out current) && current.Contains(speakerId);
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

        /// <summary>
        /// Host revoke (Kick, Invalidate): removes the user's allowed set and returns the user's live connection, or null
        /// when not connected. Mutes stay, since a mute is the host's decision about that speaker in this room.
        /// </summary>
        public IVoiceConnection? Revoke(string userId, long now)
        {
            lock (_lock)
            {
                IVoiceConnection? current;
                if (_members.TryGetValue(userId, out current))
                {
                    RemoveLiveLocked(userId, now);
                }
                _hearable.Remove(userId);
                return current;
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
                _stateStamp[listenerId] = now;
                HashSet<string>? current;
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

        /// <summary>Mutes or unmutes a speaker in this room (decided by the host API, never by the client); now stamps the host state. False when evicted.</summary>
        public bool SetMuted(string userId, bool muted, long now)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return false;
                }
                _stateStamp[userId] = now;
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

        /// <summary>
        /// Expires host state stamped at or before hostStateCutoff (monotonic seconds), then marks the room evicted when it
        /// has no members and no host state left. Returns true when evicted.
        /// </summary>
        public bool TryEvict(long hostStateCutoff)
        {
            lock (_lock)
            {
                if (_evicted)
                {
                    return true;
                }
                ExpireLocked(hostStateCutoff);
                if (_members.Count != 0 || _hearable.Count != 0 || _muted.Count != 0)
                {
                    return false;
                }
                _evicted = true;
                return true;
            }
        }

        /// <summary>
        /// Removes the member only if it is still this exact connection (a replacement stays). Returns true when this call
        /// removed it, so callers can count a live member out exactly once. Host state is kept, as in <see cref="Detach"/>.
        /// </summary>
        internal bool DetachCurrent(IVoiceConnection connection, long now)
        {
            lock (_lock)
            {
                IVoiceConnection? current;
                if (!_members.TryGetValue(connection.UserId, out current) || !object.ReferenceEquals(current, connection))
                {
                    return false;
                }
                RemoveLiveLocked(connection.UserId, now);
                return true;
            }
        }

        private void AddAudience(string speakerId, string listenerId)
        {
            HashSet<string>? listeners;
            if (!_audience.TryGetValue(speakerId, out listeners))
            {
                listeners = new HashSet<string>();
                _audience[speakerId] = listeners;
            }
            listeners.Add(listenerId);
        }

        private void AddPair(HashSet<string> hearable, string listenerId, string speakerId)
        {
            if (speakerId == null || string.Equals(speakerId, listenerId, System.StringComparison.Ordinal) || hearable.Count >= _maxAllowedPerListener)
            {
                return;
            }
            if (hearable.Add(speakerId) && _members.ContainsKey(listenerId))
            {
                AddAudience(speakerId, listenerId);
            }
        }

        private int ExpireLocked(long hostStateCutoff)
        {
            _expireScratch.Clear();
                        foreach (KeyValuePair<string, long> pair in _stateStamp.Where(pair => pair.Value <= hostStateCutoff && !_members.ContainsKey(pair.Key)))
            {

                    _expireScratch.Add(pair.Key);
                
            }
            for (int i = 0; i < _expireScratch.Count; i++)
            {
                string userId = _expireScratch[i];
                _stateStamp.Remove(userId);
                _hearable.Remove(userId);
                _muted.Remove(userId);
            }
            int expired = _expireScratch.Count;
            _expireScratch.Clear();
            return expired;
        }

        private int ForwardToAllowed(string speakerId, byte[] frame, bool media, out int droppedFromQueues)
        {
            droppedFromQueues = 0;
            int delivered = 0;
            lock (_lock)
            {
                if (_muted.Contains(speakerId))
                {
                    return 0;
                }
                HashSet<string>? listeners;
                if (!_audience.TryGetValue(speakerId, out listeners))
                {
                    return 0;
                }
                foreach (string listenerId in listeners)
                {
                    IVoiceConnection? connection;
                    if (_members.TryGetValue(listenerId, out connection))
                    {
                        droppedFromQueues += media ? connection.EnqueueMedia(frame) : connection.Enqueue(frame);
                        delivered++;
                    }
                }
            }
            return delivered;
        }

        private void RemoveAudience(string speakerId, string listenerId)
        {
            HashSet<string>? listeners;
            if (_audience.TryGetValue(speakerId, out listeners))
            {
                listeners.Remove(listenerId);
                if (listeners.Count == 0)
                {
                    _audience.Remove(speakerId);
                }
            }
        }

        private void RemoveLiveLocked(string userId, long now)
        {
            _members.Remove(userId);
            _stateStamp[userId] = now;
            HashSet<string>? hearable;
            if (_hearable.TryGetValue(userId, out hearable))
            {
                foreach (string speaker in hearable)
                {
                    RemoveAudience(speaker, userId);
                }
            }
        }
    }
}
