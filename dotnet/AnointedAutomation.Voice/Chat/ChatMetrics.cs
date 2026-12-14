// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Chat relay counters only: no ids, no recipients and no content. Exposed by the host on /metrics.
    /// </summary>
    public sealed class ChatMetrics
    {
        private long _connectionsAccepted;
        private long _connectionsActive;
        private long _authFailures;
        private long _bundlesPublished;
        private long _bundlesClaimed;
        private long _envelopesAccepted;
        private long _envelopesDelivered;
        private long _envelopesQueued;
        private long _rateLimited;

        internal void ConnectionOpened()
        {
            Interlocked.Increment(ref _connectionsAccepted);
            Interlocked.Increment(ref _connectionsActive);
        }

        internal void ConnectionClosed()
        {
            Interlocked.Decrement(ref _connectionsActive);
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

        /// <summary>Connections accepted since start.</summary>
        public long ConnectionsAccepted
        {
            get { return Interlocked.Read(ref _connectionsAccepted); }
        }

        /// <summary>Connections open now.</summary>
        public long ConnectionsActive
        {
            get { return Interlocked.Read(ref _connectionsActive); }
        }

        /// <summary>Rejected tokens and pre-auth timeouts.</summary>
        public long AuthFailures
        {
            get { return Interlocked.Read(ref _authFailures); }
        }

        /// <summary>Bundles published since start.</summary>
        public long BundlesPublished
        {
            get { return Interlocked.Read(ref _bundlesPublished); }
        }

        /// <summary>Device bundles claimed since start.</summary>
        public long BundlesClaimed
        {
            get { return Interlocked.Read(ref _bundlesClaimed); }
        }

        /// <summary>Accepted sends since start.</summary>
        public long EnvelopesAccepted
        {
            get { return Interlocked.Read(ref _envelopesAccepted); }
        }

        /// <summary>Envelopes written to a connected device since start.</summary>
        public long EnvelopesDelivered
        {
            get { return Interlocked.Read(ref _envelopesDelivered); }
        }

        /// <summary>Envelopes added to an offline queue since start.</summary>
        public long EnvelopesQueued
        {
            get { return Interlocked.Read(ref _envelopesQueued); }
        }

        /// <summary>Requests rejected by a rate limit since start.</summary>
        public long RateLimited
        {
            get { return Interlocked.Read(ref _rateLimited); }
        }
    }
}
