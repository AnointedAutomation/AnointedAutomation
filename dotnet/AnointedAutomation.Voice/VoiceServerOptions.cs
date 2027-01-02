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
        /// <summary>A client that sends nothing (audio or ping) for this long is closed.</summary>
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>Outbound frames held per listener before the oldest are dropped (64 frames is about 80 ms of 16 streams).</summary>
        public int ListenerQueueCapacity { get; set; } = 64;

        /// <summary>Speakers one listener may hear in a room (proximity cap is 16; party rooms may be larger).</summary>
        public int MaxAllowedPerListener { get; set; } = 64;

        /// <summary>Audio bytes per second a client may send (16 kB/s is 128 kbps, well above voice).</summary>
        public double MaxBytesPerSecond { get; set; } = 16000;

        /// <summary>Live connections in total.</summary>
        public int MaxConnections { get; set; } = 5000;

        /// <summary>Live connections from one remote address.</summary>
        public int MaxConnectionsPerAddress { get; set; } = 16;

        /// <summary>Audio frames per second a client may send (Opus 20 ms frames are 50/s).</summary>
        public double MaxFramesPerSecond { get; set; } = 60;

        /// <summary>Outbound media frames held per listener, in a queue separate from audio, before the oldest are dropped.</summary>
        public int MaxQueuedMediaFrames { get; set; } = 256;

        /// <summary>Over-rate frames tolerated before the connection is closed as <see cref="VoiceCloseReason.RateLimited"/>.</summary>
        public int MaxRateViolations { get; set; } = 250;

        /// <summary>Rooms held in memory.</summary>
        public int MaxRooms { get; set; } = 20000;

        /// <summary>Media payload bytes a client may send in one burst before the media rate limit drops frames.</summary>
        public int MediaBurstBytes { get; set; } = 524288;

        /// <summary>Media (video and screen share) payload bytes per second a client may send (256 kB/s is about 2 Mbit/s).</summary>
        public double MediaBytesPerSecond { get; set; } = 262144;

        /// <summary>TCP port for the TLS listener (0 picks a free port, used by tests).</summary>
        public int Port { get; set; }

        /// <summary>TLS handshake plus the first frame must finish within this (design section 12: 5 s).</summary>
        public TimeSpan PreAuthTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>A write that cannot finish within this (listener stopped reading) closes that listener only.</summary>
        public TimeSpan WriteTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>Throws when a limit is out of range, so a bad host config fails at startup.</summary>
        public void Validate()
        {
            RelayValidation.CheckPort(Port, nameof(Port));
            RelayValidation.CheckTimeouts(PreAuthTimeout, IdleTimeout, WriteTimeout, nameof(PreAuthTimeout));
            RelayValidation.CheckLimits(HasInvalidRate() || HasInvalidCapacity(), nameof(ListenerQueueCapacity));
        }

        private bool HasInvalidCapacity()
        {
            return ListenerQueueCapacity < 1 || MaxAllowedPerListener < 1 || MaxQueuedMediaFrames < 1
                || MaxConnections < 1 || MaxConnectionsPerAddress < 1 || MaxRooms < 1;
        }

        private bool HasInvalidRate()
        {
            return MaxFramesPerSecond <= 0 || MaxBytesPerSecond <= 0 || MediaBytesPerSecond <= 0
                || MediaBurstBytes < 1 || MaxRateViolations < 1;
        }
    }
}
