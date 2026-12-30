// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// An exclusive write lease on an owned payload. One write lease may be open while no shared lease is open.
    /// The lease lives until <see cref="Dispose"/>, not until its last use, and a stale handle (one whose owner was
    /// moved or released) throws <see cref="OwnershipViolationException"/>. Construct one through
    /// <see cref="Owner{T}.BorrowWrite"/>.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    public sealed class WriteLease<T> : IDisposable where T : class
    {
        private readonly uint leaseGeneration;
        private readonly Func<uint, bool, OwnershipResult> checkLease;
        private readonly Func<uint, OwnershipResult> endLease;
        private readonly Func<T> readValue;

        /// <summary>
        /// Creates a write lease for one open exclusive lease.
        /// </summary>
        /// <param name="checkLease">Reports whether the lease is still open, guarded by the owner's lock.</param>
        /// <param name="endLease">Ends the exclusive lease, guarded by the owner's lock.</param>
        /// <param name="readValue">Reads the payload.</param>
        /// <param name="leaseGeneration">The generation returned when the exclusive lease began.</param>
        internal WriteLease(Func<uint, bool, OwnershipResult> checkLease, Func<uint, OwnershipResult> endLease, Func<T> readValue, uint leaseGeneration)
        {
            this.leaseGeneration = leaseGeneration;
            this.checkLease = checkLease;
            this.endLease = endLease;
            this.readValue = readValue;
        }

        /// <summary>
        /// True while the exclusive lease is open and the owner is still live; false after <see cref="Dispose"/>,
        /// after the owner was moved or released, or when the handle is otherwise stale.
        /// </summary>
        public bool IsActive
        {
            get { return checkLease(leaseGeneration, true) == OwnershipResult.Success; }
        }

        /// <summary>
        /// The payload.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease ended, the owner was moved or released, or the handle is stale.</exception>
        public T Value
        {
            get
            {
                OwnershipResult result = checkLease(leaseGeneration, true);
                if (result != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(result);
                }

                return readValue();
            }
        }

        /// <summary>
        /// Ends the exclusive lease. The payload stays owned; only the lease closes.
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
