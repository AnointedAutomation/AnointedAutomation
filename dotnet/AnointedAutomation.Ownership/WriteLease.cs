// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// An exclusive write lease on an owner. The lease checks the lease generation on every <see cref="Value"/>
    /// read, so an ended or stale lease cannot read the payload. Dispose ends the lease.
    /// </summary>
    /// <typeparam name="T">The reference payload type.</typeparam>
    public sealed class WriteLease<T> : IDisposable where T : class
    {
        private readonly uint generation;
        private readonly Owner<T> owner;
        private bool disposed;

        internal WriteLease(Owner<T> owner, uint generation)
        {
            this.owner = owner;
            this.generation = generation;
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

                return owner.CheckLease(generation, true) == OwnershipResult.Success;
            }
        }

        /// <summary>
        /// The owned payload.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease ended or the owner was moved or released.</exception>
        public T Value
        {
            get
            {
                if (disposed)
                {
                    LeaseResults.ThrowLeaseReleased();
                }

                return owner.ReadPayload(generation);
            }
        }

        /// <summary>
        /// Ends the exclusive write lease.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The lease was already ended.</exception>
        public void Dispose()
        {
            if (disposed)
            {
                LeaseResults.ThrowLeaseReleased();
            }

            OwnershipResult result = owner.EndLease(generation, true);
            LeaseResults.ThrowIfNotSuccess(result);
            disposed = true;
        }
    }
}
