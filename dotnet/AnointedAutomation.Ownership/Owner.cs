// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// The hosted owner of one reference payload. Every call into the shared <see cref="OwnershipCell"/> is guarded by
    /// one private lock, so one call runs at a time. A violation throws <see cref="OwnershipViolationException"/>
    /// carrying the cell result. Copies of the owner reference share one cell, so <see cref="Move"/> invalidates every
    /// copy at once and returns the single valid successor.
    /// </summary>
    /// <typeparam name="T">The reference payload type.</typeparam>
    public sealed class Owner<T> : IDisposable, ILeaseHost where T : class
    {
        private readonly object gate;
        private readonly Action<T> release;
        private readonly T value;
        private OwnershipCell cell;

        private Owner(OwnershipCell cell, T value, Action<T> release, bool isAdopted)
        {
            this.cell = cell;
            this.value = value;
            this.release = release;
            this.gate = new object();
            IsAdopted = isAdopted;
        }

        /// <summary>
        /// True when this owner was created by <see cref="Adopt"/> and false when it came from <see cref="Create"/>.
        /// </summary>
        public bool IsAdopted { get; }

        /// <summary>
        /// True while the cell is live. It is false after <see cref="Move"/> and <see cref="Dispose"/>.
        /// </summary>
        public bool IsLive
        {
            get
            {
                lock (gate)
                {
                    return cell.IsLive;
                }
            }
        }

        /// <summary>
        /// The payload. It is available only while the owner is live.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The owner was moved or released.</exception>
        public T Value
        {
            get
            {
                lock (gate)
                {
                    if (cell.IsLive)
                    {
                        return value;
                    }

                    // On a moved or released cell Release() changes nothing and returns which of the two it is.
                    OwnershipResult result = cell.Release();
                    throw new OwnershipViolationException(result);
                }
            }
        }

        /// <summary>
        /// Takes caller-asserted ownership of an existing object. Adoption cannot see aliases that existed before the
        /// call, so the caller gives up every earlier reference.
        /// </summary>
        /// <param name="existing">The object to own. Must not be null.</param>
        /// <param name="release">The cleanup that runs exactly once. Must not be null.</param>
        /// <returns>An owner with <see cref="IsAdopted"/> true.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="existing"/> or <paramref name="release"/> is null.</exception>
        public static Owner<T> Adopt(T existing, Action<T> release)
        {
            ArgumentNullException.ThrowIfNull(existing);
            ArgumentNullException.ThrowIfNull(release);
            return new Owner<T>(OwnershipCell.CreateLive(), existing, release, true);
        }

        /// <summary>
        /// Opens a shared read lease and projects the payload to an immutable view. The projection runs once while
        /// the lease is open. The shape check runs before the lease is taken: <typeparamref name="TView"/> must be an
        /// unmanaged value type, a string, or a type marked with <see cref="ImmutableViewAttribute"/>.
        /// </summary>
        /// <typeparam name="TView">The projected read view type.</typeparam>
        /// <param name="project">The projection from the payload to the view. Must not be null.</param>
        /// <returns>The open shared read lease.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="project"/> is null.</exception>
        /// <exception cref="OwnershipViolationException">The projection shape is refused with WrongMode, or the owner refuses the lease.</exception>
        public ReadLease<TView> BorrowRead<TView>(Func<T, TView> project)
        {
            ArgumentNullException.ThrowIfNull(project);
            if (!ProjectionShape<TView>.IsAllowed)
            {
                throw new OwnershipViolationException(
                    OwnershipResult.WrongMode,
                    "The read projection type " + typeof(TView).Name + " is not allowed. Use an unmanaged value type, string, or a type marked with [ImmutableView].");
            }

            uint leaseGeneration;
            lock (gate)
            {
                ThrowIfNotSuccess(cell.BeginShared(out leaseGeneration));
            }

            bool leaseTransferred = false;
            try
            {
                TView view = project(value);
                ReadLease<TView> lease = new ReadLease<TView>(this, leaseGeneration, view);
                leaseTransferred = true;
                return lease;
            }
            finally
            {
                if (!leaseTransferred)
                {
                    lock (gate)
                    {
                        cell.EndShared(leaseGeneration);
                    }
                }
            }
        }

        /// <summary>
        /// Opens the one exclusive write lease. It is refused while any shared or exclusive lease is open.
        /// </summary>
        /// <returns>The open exclusive write lease.</returns>
        /// <exception cref="OwnershipViolationException">The owner refuses the lease.</exception>
        public WriteLease<T> BorrowWrite()
        {
            uint leaseGeneration;
            lock (gate)
            {
                ThrowIfNotSuccess(cell.BeginExclusive(out leaseGeneration));
            }

            return new WriteLease<T>(this, leaseGeneration);
        }

        /// <summary>
        /// Creates the payload and takes exclusive ownership of it.
        /// </summary>
        /// <param name="factory">The exclusive factory. Must not be null and must not return null.</param>
        /// <param name="release">The cleanup that runs exactly once. Must not be null.</param>
        /// <returns>An owner with <see cref="IsAdopted"/> false.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="factory"/> or <paramref name="release"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="factory"/> returned null.</exception>
        public static Owner<T> Create(Func<T> factory, Action<T> release)
        {
            ArgumentNullException.ThrowIfNull(factory);
            ArgumentNullException.ThrowIfNull(release);
            T created = factory();
            if (created == null)
            {
                throw new ArgumentException("The factory returned null, so there is no payload to own.", nameof(factory));
            }

            return new Owner<T>(OwnershipCell.CreateLive(), created, release, false);
        }

        /// <summary>
        /// Releases the payload exactly once. The release action runs outside the lock, after the cell reports Success.
        /// </summary>
        /// <exception cref="OwnershipViolationException">The owner was already moved or released.</exception>
        public void Dispose()
        {
            lock (gate)
            {
                ThrowIfNotSuccess(cell.Release());
            }

            release(value);
        }

        /// <summary>
        /// Moves ownership to a new owner, invalidating this owner and every other copy of its reference.
        /// </summary>
        /// <returns>The single live successor that carries the payload and the release action.</returns>
        /// <exception cref="OwnershipViolationException">The owner was already moved or released.</exception>
        public Owner<T> Move()
        {
            OwnershipCell successor;
            lock (gate)
            {
                OwnershipResult result = cell.Move(out successor);
                if (result != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(result);
                }
            }

            return new Owner<T>(successor, value, release, IsAdopted);
        }

        internal OwnershipResult CheckLease(uint leaseGeneration, bool exclusive)
        {
            lock (gate)
            {
                return cell.CheckLease(leaseGeneration, exclusive);
            }
        }

        internal OwnershipResult EndLease(uint leaseGeneration, bool exclusive)
        {
            lock (gate)
            {
                if (exclusive)
                {
                    return cell.EndExclusive(leaseGeneration);
                }

                return cell.EndShared(leaseGeneration);
            }
        }

        internal T ReadPayload(uint leaseGeneration)
        {
            lock (gate)
            {
                OwnershipResult result = cell.CheckLease(leaseGeneration, true);
                LeaseResults.ThrowIfNotSuccessForValue(result);
                return value;
            }
        }

        OwnershipResult ILeaseHost.BeginLease(bool exclusive, out uint leaseGeneration)
        {
            lock (gate)
            {
                if (exclusive)
                {
                    return cell.BeginExclusive(out leaseGeneration);
                }

                return cell.BeginShared(out leaseGeneration);
            }
        }

        OwnershipResult ILeaseHost.CheckLease(uint leaseGeneration, bool exclusive)
        {
            return CheckLease(leaseGeneration, exclusive);
        }

        OwnershipResult ILeaseHost.EndLease(uint leaseGeneration, bool exclusive)
        {
            return EndLease(leaseGeneration, exclusive);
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
