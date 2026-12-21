// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Chat relay counters only: no ids, no recipients and no content. Exposed by the host on /metrics.
    /// </summary>
    public sealed class ChatMetrics
    {
        private long _authFailures;
        private long _bundlesClaimed;
        private long _bundlesPublished;
        private long _connectionsAccepted;
        private long _connectionsActive;
        private long _envelopesAccepted;
        private long _envelopesDelivered;
        private long _envelopesQueued;
        private long _rateLimited;

        /// <summary>Rejected tokens and pre-auth timeouts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long AuthFailures
        {
            get { return Interlocked.Read(ref _authFailures); }
        }

        /// <summary>Device bundles claimed since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long BundlesClaimed
        {
            get { return Interlocked.Read(ref _bundlesClaimed); }
        }

        /// <summary>Bundles published since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long BundlesPublished
        {
            get { return Interlocked.Read(ref _bundlesPublished); }
        }

        /// <summary>Connections accepted since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public long ConnectionsAccepted
        {
            get { return Interlocked.Read(ref _connectionsAccepted); }
        }

        /// <summary>Connections open now.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long ConnectionsActive
        {
            get { return Interlocked.Read(ref _connectionsActive); }
        }

        /// <summary>Accepted sends since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long EnvelopesAccepted
        {
            get { return Interlocked.Read(ref _envelopesAccepted); }
        }

        /// <summary>Envelopes written to a connected device since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public long EnvelopesDelivered
        {
            get { return Interlocked.Read(ref _envelopesDelivered); }
        }

        /// <summary>Envelopes added to an offline queue since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public long EnvelopesQueued
        {
            get { return Interlocked.Read(ref _envelopesQueued); }
        }

        /// <summary>Requests rejected by a rate limit since start.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public long RateLimited
        {
            get { return Interlocked.Read(ref _rateLimited); }
        }

        internal void ConnectionClosed()
        {
            Interlocked.Decrement(ref _connectionsActive);
        }

        internal void ConnectionOpened()
        {
            Interlocked.Increment(ref _connectionsAccepted);
            Interlocked.Increment(ref _connectionsActive);
        }

        internal void CountAuthFailure()
        {
            Interlocked.Increment(ref _authFailures);
        }

        internal void CountBundlePublished()
        {
            Interlocked.Increment(ref _bundlesPublished);
        }

        internal void CountBundlesClaimed(int count)
        {
            Interlocked.Add(ref _bundlesClaimed, count);
        }

        internal void CountEnvelopeAccepted()
        {
            Interlocked.Increment(ref _envelopesAccepted);
        }

        internal void CountEnvelopeDelivered()
        {
            Interlocked.Increment(ref _envelopesDelivered);
        }

        internal void CountEnvelopeQueued()
        {
            Interlocked.Increment(ref _envelopesQueued);
        }

        internal void CountRateLimited()
        {
            Interlocked.Increment(ref _rateLimited);
        }
    }
}
