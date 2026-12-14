// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Limits of the encrypted chat relay. The host passes the port, the TLS certificate, the token secret and the 32 byte
    /// franking key from configuration; every other value has a fixed default.
    /// </summary>
    public sealed class ChatRelayOptions
    {
        /// <summary>TCP port for the TLS listener (0 picks a free port, used by tests). Must be set.</summary>
        public int Port { get; set; }

        /// <summary>TLS handshake plus the Hello frame must finish within this.</summary>
        public TimeSpan PreAuthTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>A connection that sends nothing for this long is closed.</summary>
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>A write that cannot finish within this closes that connection only.</summary>
        public TimeSpan WriteTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>Live connections in total.</summary>
        public int MaxConnections { get; set; } = 5000;

        /// <summary>Live connections from one remote address.</summary>
        public int MaxConnectionsPerAddress { get; set; } = 16;

        /// <summary>Recipient devices one Send may address.</summary>
        public int MaxRecipientsPerSend { get; set; } = 16;

        /// <summary>Largest opaque envelope, in bytes.</summary>
        public int MaxEnvelopeBytes { get; set; } = 60000;

        /// <summary>Messages held for one offline device.</summary>
        public int MaxQueuedPerDevice { get; set; } = 1000;

        /// <summary>How long an undelivered message stays in the offline queue.</summary>
        public TimeSpan QueueTimeToLive { get; set; } = TimeSpan.FromDays(7);

        /// <summary>Devices one user may publish.</summary>
        public int MaxDevicesPerUser { get; set; } = 16;

        /// <summary>One-time prekeys one published bundle may carry.</summary>
        public int OneTimePrekeysPerDeviceMax { get; set; } = 100;

        /// <summary>Sends per second one connection may make.</summary>
        public double SendsPerSecond { get; set; } = 5;

        /// <summary>Sends one connection may burst above its rate.</summary>
        public int SendBurst { get; set; } = 20;

        /// <summary>The 32 byte relay franking key. Must be set; the relay never uses it to decrypt anything.</summary>
        public byte[] FrankingServerKey { get; set; } = Array.Empty<byte>();

        /// <summary>Largest message bytes a report may reveal.</summary>
        public int MaxReportMessageBytes { get; set; } = 60000;

        /// <summary>Reports one user may submit in one hour.</summary>
        public int ReportsPerHour { get; set; } = 20;

        /// <summary>Throws when a limit is out of range, so a bad host configuration fails at startup.</summary>
        public void Validate()
        {
            if (Port < 0 || Port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(Port));
            }

            if (PreAuthTimeout <= TimeSpan.Zero || IdleTimeout <= TimeSpan.Zero || WriteTimeout <= TimeSpan.Zero || QueueTimeToLive <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(PreAuthTimeout), "Timeouts must be positive.");
            }

            if (MaxConnections < 1 || MaxConnectionsPerAddress < 1 || MaxRecipientsPerSend < 1 || MaxEnvelopeBytes < 1
                || MaxQueuedPerDevice < 1 || MaxDevicesPerUser < 1 || OneTimePrekeysPerDeviceMax < 0
                || SendsPerSecond <= 0 || SendBurst < 1 || MaxReportMessageBytes < 0 || ReportsPerHour < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(MaxConnections), "Limits must be positive.");
            }

            if (FrankingServerKey == null || FrankingServerKey.Length != 32)
            {
                throw new ArgumentException("The franking server key must be 32 bytes.", nameof(FrankingServerKey));
            }
        }
    }
}
