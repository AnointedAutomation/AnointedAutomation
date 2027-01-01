// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// The owner operations a read lease uses without knowing the payload type <c>T</c>.
    /// </summary>
    internal interface ILeaseHost
    {
        OwnershipResult BeginLease(bool exclusive, out uint leaseGeneration);

        OwnershipResult CheckLease(uint leaseGeneration, bool exclusive);

        OwnershipResult EndLease(uint leaseGeneration, bool exclusive);
    }

    /// <summary>
    /// The leased results shared by the read and write leases: a moved or released owner is stale to a lease.
    /// </summary>
    internal static class LeaseResults
    {
        internal static void ThrowIfNotSuccess(OwnershipResult result)
        {
            if (result != OwnershipResult.Success)
            {
                throw new OwnershipViolationException(result);
            }
        }

        internal static void ThrowIfNotSuccessForValue(OwnershipResult result)
        {
            if (result == OwnershipResult.Success)
            {
                return;
            }

            if (result == OwnershipResult.Moved || result == OwnershipResult.Released || result == OwnershipResult.StaleLease)
            {
                throw new OwnershipViolationException(OwnershipResult.StaleLease);
            }

            throw new OwnershipViolationException(result);
        }

        internal static void ThrowLeaseReleased()
        {
            throw new OwnershipViolationException(OwnershipResult.LeaseReleased);
        }
    }

    /// <summary>
    /// A shared read lease on an owner. The lease holds the projected read view and checks the lease generation on
    /// every <see cref="Value"/> read, so an ended or stale lease cannot read the payload. Dispose ends the lease.
    /// </summary>
    /// <typeparam name="TView">The projected read view type.</typeparam>
    public sealed class ReadLease<TView> : IDisposable
    {
        private readonly uint generation;
        private readonly TView value;
        private readonly ILeaseHost host;
        private bool disposed;

        internal ReadLease(ILeaseHost host, uint generation, TView value)
        {
            this.host = host;
            this.generation = generation;
            this.value = value;
        }

        /// <summary>
        /// True while the lease is open and the owner is still live.
        /// </summary>
        public bool IsActive
        {
            get
            {
                if (disposed)
                {
                    return false;
                }

                return host.CheckLease(generation, false) == OwnershipResult.Success;
            }
        }

        /// <summary>
        /// The projected read view.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease ended or the owner was moved or released.</exception>
        public TView Value
        {
            get
            {
                if (disposed)
                {
                    LeaseResults.ThrowLeaseReleased();
                }

                OwnershipResult result = host.CheckLease(generation, false);
                LeaseResults.ThrowIfNotSuccessForValue(result);
                return value;
            }
        }

        /// <summary>
        /// Ends the shared read lease.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease was already ended.</exception>
        public void Dispose()
        {
            if (disposed)
            {
                LeaseResults.ThrowLeaseReleased();
            }

            OwnershipResult result = host.EndLease(generation, false);
            LeaseResults.ThrowIfNotSuccess(result);
            disposed = true;
        }
    }
}
