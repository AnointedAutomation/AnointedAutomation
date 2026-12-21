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
        /// <summary>The 32 byte relay franking key. Must be set; the relay never uses it to decrypt anything.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public byte[] FrankingServerKey { get; set; } = Array.Empty<byte>();

        /// <summary>A connection that sends nothing for this long is closed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>Live connections in total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int MaxConnections { get; set; } = 5000;

        /// <summary>Live connections from one remote address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int MaxConnectionsPerAddress { get; set; } = 16;

        /// <summary>Devices one user may publish.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public int MaxDevicesPerUser { get; set; } = 16;

        /// <summary>Largest opaque envelope, in bytes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int MaxEnvelopeBytes { get; set; } = 60000;

        /// <summary>Messages held for one offline device.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public int MaxQueuedPerDevice { get; set; } = 1000;

        /// <summary>Recipient devices one Send may address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public int MaxRecipientsPerSend { get; set; } = 16;

        /// <summary>Largest message bytes a report may reveal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public int MaxReportMessageBytes { get; set; } = 60000;

        /// <summary>One-time prekeys one published bundle may carry.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public int OneTimePrekeysPerDeviceMax { get; set; } = 100;

        /// <summary>TCP port for the TLS listener (0 picks a free port, used by tests). Must be set.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int Port { get; set; }

        /// <summary>TLS handshake plus the Hello frame must finish within this.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TimeSpan PreAuthTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>How long an undelivered message stays in the offline queue.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public TimeSpan QueueTimeToLive { get; set; } = TimeSpan.FromDays(7);

        /// <summary>Reports one user may submit in one hour.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        public int ReportsPerHour { get; set; } = 20;

        /// <summary>Sends one connection may burst above its rate.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public int SendBurst { get; set; } = 20;

        /// <summary>Sends per second one connection may make.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public double SendsPerSecond { get; set; } = 5;

        /// <summary>A write that cannot finish within this closes that connection only.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan WriteTimeout { get; set; } = TimeSpan.FromSeconds(5);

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
