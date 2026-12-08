// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Limits of the chat relay. They are protocol limits set in code; the host passes only the port, the TLS certificate
    /// and the token validator from its configuration. No token, identity key or envelope is kept here.
    /// </summary>
    public sealed class ChatRelayOptions
    {
        /// <summary>TCP port for the TLS listener (0 picks a free port, used by tests).</summary>
        public int Port { get; set; }

        /// <summary>TLS handshake plus the first frame must finish within this.</summary>
        public TimeSpan PreAuthTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>A client that sends nothing for this long is closed.</summary>
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>A write that cannot finish within this (the client stopped reading) closes that client only.</summary>
        public TimeSpan WriteTimeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>Outbound frames held per connection before the oldest are dropped.</summary>
        public int ListenerQueueCapacity { get; set; } = 64;

        /// <summary>Live connections in total.</summary>
        public int MaxConnections { get; set; } = 5000;

        /// <summary>Live connections from one remote address.</summary>
        public int MaxConnectionsPerAddress { get; set; } = 16;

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
            if (ListenerQueueCapacity < 1 || MaxConnections < 1 || MaxConnectionsPerAddress < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ListenerQueueCapacity), "Limits must be positive.");
            }
        }
    }

    /// <summary>Counters only: no ids, no identity keys, no tokens and no message content.</summary>
    public sealed class ChatMetrics
    {
        private long _connectionsAccepted;
        private long _connectionsActive;
        private long _authFailures;
        private long _bundlesPublished;
        private long _identityMismatches;
        private long _bytesOut;

        internal void ConnectionOpened() { Interlocked.Increment(ref _connectionsAccepted); Interlocked.Increment(ref _connectionsActive); }
        internal void ConnectionClosed() { Interlocked.Decrement(ref _connectionsActive); }
        internal void CountAuthFailure() { Interlocked.Increment(ref _authFailures); }
        internal void CountBundlePublished() { Interlocked.Increment(ref _bundlesPublished); }
        internal void CountIdentityMismatch() { Interlocked.Increment(ref _identityMismatches); }
        internal void CountBytesOut(int bytes) { Interlocked.Add(ref _bytesOut, bytes); }

        /// <summary>Connections accepted since start.</summary>
        public long ConnectionsAccepted { get { return Interlocked.Read(ref _connectionsAccepted); } }
        /// <summary>Connections open now.</summary>
        public long ConnectionsActive { get { return Interlocked.Read(ref _connectionsActive); } }
        /// <summary>Rejected tokens and pre-auth failures.</summary>
        public long AuthFailures { get { return Interlocked.Read(ref _authFailures); } }
        /// <summary>Identity key bundles accepted.</summary>
        public long BundlesPublished { get { return Interlocked.Read(ref _bundlesPublished); } }
        /// <summary>Bundles refused because the device already pinned another identity key.</summary>
        public long IdentityMismatches { get { return Interlocked.Read(ref _identityMismatches); } }
        /// <summary>Bytes written to connections, framing included.</summary>
        public long BytesOut { get { return Interlocked.Read(ref _bytesOut); } }
    }
}
