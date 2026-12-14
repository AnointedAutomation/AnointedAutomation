// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Threading;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Limits of the voice server. These are protocol limits set in code (not environment values); the host passes only the
    /// port, the TLS certificate and the two secrets from its environment.
    /// </summary>
    public sealed class VoiceServerOptions
    {
        /// <summary>TCP port for the TLS listener (0 picks a free port, used by tests).</summary>
        public int Port { get; set; }

        /// <summary>TLS handshake plus the first frame must finish within this (design section 12: 5 s).</summary>
        public TimeSpan PreAuthTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>A client that sends nothing (audio or ping) for this long is closed.</summary>
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>A write that cannot finish within this (listener stopped reading) closes that listener only.</summary>
        public TimeSpan WriteTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>Outbound frames held per listener before the oldest are dropped (64 frames is about 80 ms of 16 streams).</summary>
        public int ListenerQueueCapacity { get; set; } = 64;

        /// <summary>Speakers one listener may hear in a room (proximity cap is 16; party rooms may be larger).</summary>
        public int MaxAllowedPerListener { get; set; } = 64;

        /// <summary>Audio frames per second a client may send (Opus 20 ms frames are 50/s).</summary>
        public double MaxFramesPerSecond { get; set; } = 60;

        /// <summary>Audio bytes per second a client may send (16 kB/s is 128 kbps, well above voice).</summary>
        public double MaxBytesPerSecond { get; set; } = 16000;

        /// <summary>Media (video and screen share) payload bytes per second a client may send (256 kB/s is about 2 Mbit/s).</summary>
        public double MediaBytesPerSecond { get; set; } = 262144;

        /// <summary>Media payload bytes a client may send in one burst before the media rate limit drops frames.</summary>
        public int MediaBurstBytes { get; set; } = 524288;

        /// <summary>Outbound media frames held per listener, in a queue separate from audio, before the oldest are dropped.</summary>
        public int MaxQueuedMediaFrames { get; set; } = 256;

        /// <summary>Over-rate frames tolerated before the connection is closed as <see cref="VoiceCloseReason.RateLimited"/>.</summary>
        public int MaxRateViolations { get; set; } = 250;

        /// <summary>Live connections in total.</summary>
        public int MaxConnections { get; set; } = 5000;

        /// <summary>Live connections from one remote address.</summary>
        public int MaxConnectionsPerAddress { get; set; } = 16;

        /// <summary>Rooms held in memory.</summary>
        public int MaxRooms { get; set; } = 20000;

        /// <summary>Throws when a limit is out of range, so a bad host config fails at startup.</summary>
        public void Validate()
        {
            if (Port < 0 || Port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(Port));
            }
            if (PreAuthTimeout <= TimeSpan.Zero || IdleTimeout <= TimeSpan.Zero || WriteTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(PreAuthTimeout), "Timeouts must be positive.");
            }
            if (ListenerQueueCapacity < 1 || MaxAllowedPerListener < 1 || MaxFramesPerSecond <= 0 || MaxBytesPerSecond <= 0
                || MediaBytesPerSecond <= 0 || MediaBurstBytes < 1 || MaxQueuedMediaFrames < 1
                || MaxRateViolations < 1 || MaxConnections < 1 || MaxConnectionsPerAddress < 1 || MaxRooms < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ListenerQueueCapacity), "Limits must be positive.");
            }
        }
    }

    /// <summary>Counters only: no ids, no content. Exposed by the host on /metrics.</summary>
    public sealed class VoiceMetrics
    {
        private long _connectionsAccepted;
        private long _connectionsActive;
        private long _authFailures;
        private long _framesIn;
        private long _bytesIn;
        private long _bytesOut;
        private long _framesForwarded;
        private long _framesDroppedQueue;
        private long _framesDroppedRate;
        private long _controlCommands;
        private long _kicks;
        private long _invalidations;
        private long _roomsActive;
        private long _playersActive;
        private long _mediaFramesIn;
        private long _mediaFramesOut;
        private long _mediaFramesDropped;
        private long _mediaFramesRateLimited;

        internal void ConnectionOpened() { Interlocked.Increment(ref _connectionsAccepted); Interlocked.Increment(ref _connectionsActive); }
        internal void ConnectionClosed() { Interlocked.Decrement(ref _connectionsActive); }
        internal void CountAuthFailure() { Interlocked.Increment(ref _authFailures); }
        internal void CountFrameIn(int bytes) { Interlocked.Increment(ref _framesIn); Interlocked.Add(ref _bytesIn, bytes); }
        internal void CountForwarded(int listeners, int dropped) { Interlocked.Add(ref _framesForwarded, listeners); if (dropped > 0) { Interlocked.Add(ref _framesDroppedQueue, dropped); } }
        internal void CountRateDrop() { Interlocked.Increment(ref _framesDroppedRate); }
        internal void CountControl() { Interlocked.Increment(ref _controlCommands); }
        internal void CountKick() { Interlocked.Increment(ref _kicks); }
        internal void CountInvalidation() { Interlocked.Increment(ref _invalidations); }
        internal void CountBytesOut(int bytes) { Interlocked.Add(ref _bytesOut, bytes); }
        internal void RoomOpened() { Interlocked.Increment(ref _roomsActive); }
        internal void RoomClosed() { Interlocked.Decrement(ref _roomsActive); }
        internal void PlayerJoined() { Interlocked.Increment(ref _playersActive); }
        internal void PlayerLeft() { Interlocked.Decrement(ref _playersActive); }
        internal void PlayersLeft(int count) { Interlocked.Add(ref _playersActive, -count); }
        internal void CountMediaFrameIn() { Interlocked.Increment(ref _mediaFramesIn); }
        internal void CountMediaForwarded(int listeners) { Interlocked.Add(ref _mediaFramesOut, listeners); }
        internal void CountMediaQueueDrop(int dropped) { if (dropped > 0) { Interlocked.Add(ref _mediaFramesDropped, dropped); } }
        internal void CountMediaRateDrop() { Interlocked.Increment(ref _mediaFramesRateLimited); }

        /// <summary>Connections accepted since start.</summary>
        public long ConnectionsAccepted { get { return Interlocked.Read(ref _connectionsAccepted); } }
        /// <summary>Connections open now.</summary>
        public long ConnectionsActive { get { return Interlocked.Read(ref _connectionsActive); } }
        /// <summary>Rejected tokens, secrets and pre-auth timeouts.</summary>
        public long AuthFailures { get { return Interlocked.Read(ref _authFailures); } }
        /// <summary>Audio frames received.</summary>
        public long FramesIn { get { return Interlocked.Read(ref _framesIn); } }
        /// <summary>Audio payload bytes received.</summary>
        public long BytesIn { get { return Interlocked.Read(ref _bytesIn); } }
        /// <summary>Bytes written to client and control sockets, framing included.</summary>
        public long BytesOut { get { return Interlocked.Read(ref _bytesOut); } }
        /// <summary>Frames enqueued to listeners.</summary>
        public long FramesForwarded { get { return Interlocked.Read(ref _framesForwarded); } }
        /// <summary>Oldest frames dropped from full listener queues.</summary>
        public long FramesDroppedQueue { get { return Interlocked.Read(ref _framesDroppedQueue); } }
        /// <summary>Frames dropped by the rate limits.</summary>
        public long FramesDroppedRate { get { return Interlocked.Read(ref _framesDroppedRate); } }
        /// <summary>Control commands applied.</summary>
        public long ControlCommands { get { return Interlocked.Read(ref _controlCommands); } }
        /// <summary>Kicks that dropped a live connection.</summary>
        public long Kicks { get { return Interlocked.Read(ref _kicks); } }
        /// <summary>Invalidate commands.</summary>
        public long Invalidations { get { return Interlocked.Read(ref _invalidations); } }
        /// <summary>Rooms held by the registry now.</summary>
        public long RoomsActive { get { return Interlocked.Read(ref _roomsActive); } }
        /// <summary>Connected members across all rooms now.</summary>
        public long PlayersActive { get { return Interlocked.Read(ref _playersActive); } }
        /// <summary>Media frames received (encrypted, before any forwarding).</summary>
        public long MediaFramesIn { get { return Interlocked.Read(ref _mediaFramesIn); } }
        /// <summary>Media frames enqueued to listeners.</summary>
        public long MediaFramesOut { get { return Interlocked.Read(ref _mediaFramesOut); } }
        /// <summary>Oldest media frames dropped from full listener media queues.</summary>
        public long MediaFramesDropped { get { return Interlocked.Read(ref _mediaFramesDropped); } }
        /// <summary>Media frames dropped by the media rate limit; the connection stays open.</summary>
        public long MediaFramesRateLimited { get { return Interlocked.Read(ref _mediaFramesRateLimited); } }
    }
}
