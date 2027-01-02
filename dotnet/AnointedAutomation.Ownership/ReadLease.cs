// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// A shared read lease on an owned payload. Any number of read leases may be open at once while no write
    /// lease is open. The lease lives until <see cref="Dispose"/>, not until its last use, and a stale handle
    /// (one whose owner was moved or released) throws <see cref="OwnershipViolationException"/>. Construct one
    /// through <see cref="Owner{T}.BorrowRead{TView}"/>.
    /// </summary>
    /// <typeparam name="TView">The projected view type returned by <see cref="Value"/>.</typeparam>
    public sealed class ReadLease<TView> : IDisposable
    {
        private readonly uint leaseGeneration;
        private readonly Func<uint, bool, OwnershipResult> checkLease;
        private readonly Func<uint, OwnershipResult> endLease;
        private readonly Func<TView> readValue;

        /// <summary>
        /// Creates a read lease for one open shared lease.
        /// </summary>
        /// <param name="checkLease">Reports whether the lease is still open, guarded by the owner's lock.</param>
        /// <param name="endLease">Ends the shared lease, guarded by the owner's lock.</param>
        /// <param name="readValue">Reads the projected payload view.</param>
        /// <param name="leaseGeneration">The generation returned when the shared lease began.</param>
        internal ReadLease(Func<uint, bool, OwnershipResult> checkLease, Func<uint, OwnershipResult> endLease, Func<TView> readValue, uint leaseGeneration)
        {
            this.leaseGeneration = leaseGeneration;
            this.checkLease = checkLease;
            this.endLease = endLease;
            this.readValue = readValue;
        }

        /// <summary>
        /// True while the shared lease is open and the owner is still live; false after <see cref="Dispose"/>,
        /// after the owner was moved or released, or when the handle is otherwise stale.
        /// </summary>
        public bool IsActive
        {
            get { return checkLease(leaseGeneration, false) == OwnershipResult.Success; }
        }

        /// <summary>
        /// The projected payload view.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease ended, the owner was moved or released, or the handle is stale.</exception>
        public TView Value
        {
            get
            {
                OwnershipResult result = checkLease(leaseGeneration, false);
                if (result != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(result);
                }

                return readValue();
            }
        }

        /// <summary>
        /// Ends the shared lease. The payload stays owned; only the lease closes.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease was already released, or the handle is stale.</exception>
        public void Dispose()
        {
            OwnershipResult result = endLease(leaseGeneration);
            ThrowIfNotSuccess(result);
        }

        private static void ThrowIfNotSuccess(OwnershipResult result)
        {
            if (result != OwnershipResult.Success)
            {
                throw new OwnershipViolationException(result);
            }
        }
    }
}
