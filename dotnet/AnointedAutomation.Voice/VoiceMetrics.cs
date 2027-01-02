// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Threading;

namespace AnointedAutomation.Voice
{

    /// <summary>Counters only: no ids, no content. Exposed by the host on /metrics.</summary>
    public sealed class VoiceMetrics
    {
        private long _authFailures;
        private long _bytesIn;
        private long _bytesOut;
        private long _connectionsAccepted;
        private long _connectionsActive;
        private long _controlCommands;
        private long _framesDroppedQueue;
        private long _framesDroppedRate;
        private long _framesForwarded;
        private long _framesIn;
        private long _invalidations;
        private long _kicks;
        private long _mediaFramesDropped;
        private long _mediaFramesIn;
        private long _mediaFramesOut;
        private long _mediaFramesRateLimited;
        private long _playersActive;
        private long _roomsActive;

        /// <summary>Rejected tokens, secrets and pre-auth timeouts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long AuthFailures { get { return Interlocked.Read(ref _authFailures); } }

        /// <summary>Audio payload bytes received.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long BytesIn { get { return Interlocked.Read(ref _bytesIn); } }

        /// <summary>Bytes written to client and control sockets, framing included.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long BytesOut { get { return Interlocked.Read(ref _bytesOut); } }

        /// <summary>Connections accepted since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public long ConnectionsAccepted { get { return Interlocked.Read(ref _connectionsAccepted); } }

        /// <summary>Connections open now.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long ConnectionsActive { get { return Interlocked.Read(ref _connectionsActive); } }

        /// <summary>Control commands applied.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public long ControlCommands { get { return Interlocked.Read(ref _controlCommands); } }

        /// <summary>Oldest frames dropped from full listener queues.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public long FramesDroppedQueue { get { return Interlocked.Read(ref _framesDroppedQueue); } }

        /// <summary>Frames dropped by the rate limits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public long FramesDroppedRate { get { return Interlocked.Read(ref _framesDroppedRate); } }

        /// <summary>Frames enqueued to listeners.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public long FramesForwarded { get { return Interlocked.Read(ref _framesForwarded); } }

        /// <summary>Audio frames received.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long FramesIn { get { return Interlocked.Read(ref _framesIn); } }

        /// <summary>Invalidate commands.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public long Invalidations { get { return Interlocked.Read(ref _invalidations); } }

        /// <summary>Kicks that dropped a live connection.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public long Kicks { get { return Interlocked.Read(ref _kicks); } }

        /// <summary>Oldest media frames dropped from full listener media queues.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        public long MediaFramesDropped { get { return Interlocked.Read(ref _mediaFramesDropped); } }

        /// <summary>Media frames received (encrypted, before any forwarding).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public long MediaFramesIn { get { return Interlocked.Read(ref _mediaFramesIn); } }

        /// <summary>Media frames enqueued to listeners.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public long MediaFramesOut { get { return Interlocked.Read(ref _mediaFramesOut); } }

        /// <summary>Media frames dropped by the media rate limit; the connection stays open.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        public long MediaFramesRateLimited { get { return Interlocked.Read(ref _mediaFramesRateLimited); } }

        /// <summary>Connected members across all rooms now.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public long PlayersActive { get { return Interlocked.Read(ref _playersActive); } }

        /// <summary>Rooms held by the registry now.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public long RoomsActive { get { return Interlocked.Read(ref _roomsActive); } }
        internal void ConnectionClosed() { Interlocked.Decrement(ref _connectionsActive); }

        internal void ConnectionOpened() { Interlocked.Increment(ref _connectionsAccepted); Interlocked.Increment(ref _connectionsActive); }
        internal void CountAuthFailure() { Interlocked.Increment(ref _authFailures); }
        internal void CountBytesOut(int bytes) { Interlocked.Add(ref _bytesOut, bytes); }
        internal void CountControl() { Interlocked.Increment(ref _controlCommands); }
        internal void CountForwarded(int listeners, int dropped) { Interlocked.Add(ref _framesForwarded, listeners); if (dropped > 0) { Interlocked.Add(ref _framesDroppedQueue, dropped); } }
        internal void CountFrameIn(int bytes) { Interlocked.Increment(ref _framesIn); Interlocked.Add(ref _bytesIn, bytes); }
        internal void CountInvalidation() { Interlocked.Increment(ref _invalidations); }
        internal void CountKick() { Interlocked.Increment(ref _kicks); }
        internal void CountMediaForwarded(int listeners) { Interlocked.Add(ref _mediaFramesOut, listeners); }
        internal void CountMediaFrameIn() { Interlocked.Increment(ref _mediaFramesIn); }
        internal void CountMediaQueueDrop(int dropped) { if (dropped > 0) { Interlocked.Add(ref _mediaFramesDropped, dropped); } }
        internal void CountMediaRateDrop() { Interlocked.Increment(ref _mediaFramesRateLimited); }
        internal void CountRateDrop() { Interlocked.Increment(ref _framesDroppedRate); }
        internal void PlayerJoined() { Interlocked.Increment(ref _playersActive); }
        internal void PlayerLeft() { Interlocked.Decrement(ref _playersActive); }
        internal void PlayersLeft(int count) { Interlocked.Add(ref _playersActive, -count); }
        internal void RoomClosed() { Interlocked.Decrement(ref _roomsActive); }
        internal void RoomOpened() { Interlocked.Increment(ref _roomsActive); }
    }
}
