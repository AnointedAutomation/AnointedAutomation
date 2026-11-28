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
    /// One voice room: who is connected, who may hear whom, and who is muted. Authority by construction: audio from a speaker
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

        /// <summary>Creates an empty room.</summary>
        public VoiceRoom(string id, int maxAllowedPerListener)
        {
            Id = id;
            _maxAllowedPerListener = maxAllowedPerListener;
        }

        /// <summary>The opaque room id.</summary>
        public string Id { get; }

        /// <summary>Live members.</summary>
        public int MemberCount
        {
            get { lock (_lock) { return _members.Count; } }
        }

        /// <summary>Adds a member. Returns the older connection of the same user it replaced (to be closed), or null.</summary>
        public IVoiceConnection Attach(IVoiceConnection connection)
        {
            lock (_lock)
            {
                IVoiceConnection previous;
                _members.TryGetValue(connection.UserId, out previous);
                _members[connection.UserId] = connection;
                return previous;
            }
        }

        /// <summary>Removes the member only if it is still this exact connection (a replacement stays).</summary>
        public void Detach(IVoiceConnection connection)
        {
            lock (_lock)
            {
                IVoiceConnection current;
                if (_members.TryGetValue(connection.UserId, out current) && object.ReferenceEquals(current, connection))
                {
                    _members.Remove(connection.UserId);
                }
            }
        }

        /// <summary>Removes and returns the user's connection, or null when not connected.</summary>
        public IVoiceConnection RemoveMember(string userId)
        {
            lock (_lock)
            {
                IVoiceConnection current;
                if (_members.TryGetValue(userId, out current))
                {
                    _members.Remove(userId);
                    return current;
                }
                return null;
            }
        }

        /// <summary>Removes and returns every member (room close, shutdown).</summary>
        public List<IVoiceConnection> RemoveAllMembers()
        {
            lock (_lock)
            {
                List<IVoiceConnection> all = new List<IVoiceConnection>(_members.Values);
                _members.Clear();
                return all;
            }
        }

        /// <summary>Replaces the listener's allowed set. The listener itself and ids beyond the cap are ignored.</summary>
        public void SetAllowed(string listenerId, IReadOnlyList<string> speakerIds)
        {
            lock (_lock)
            {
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
            }
        }

        /// <summary>Adds and removes speakers in the listener's allowed set (removes applied after adds).</summary>
        public void ChangeAllowed(string listenerId, IReadOnlyList<string> addIds, IReadOnlyList<string> removeIds)
        {
            lock (_lock)
            {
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

        /// <summary>Mutes or unmutes a speaker in this room (decided by the host API, never by the client).</summary>
        public void SetMuted(string userId, bool muted)
        {
            lock (_lock)
            {
                if (muted)
                {
                    _muted.Add(userId);
                }
                else
                {
                    _muted.Remove(userId);
                }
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
