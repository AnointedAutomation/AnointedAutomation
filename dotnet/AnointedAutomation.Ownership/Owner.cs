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
    public sealed class Owner<T> : IDisposable where T : class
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
            if (existing == null)
            {
                throw new ArgumentNullException(nameof(existing));
            }
            if (release == null)
            {
                throw new ArgumentNullException(nameof(release));
            }
            return new Owner<T>(OwnershipCell.CreateLive(), existing, release, true);
        }

        /// <summary>
        /// Opens a shared read lease over a projection of the payload. Any number of read leases may overlap while
        /// no write lease is open. The lease lives until <see cref="ReadLease{TView}.Dispose"/>, not until its last
        /// use, and move and release are rejected while any lease is live.
        /// </summary>
        /// <typeparam name="TView">The projected view type.</typeparam>
        /// <param name="project">Projects the payload to a view. Must not be null.</param>
        /// <returns>A read lease whose <see cref="ReadLease{TView}.Value"/> returns the projection.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="project"/> is null.</exception>
        /// <exception cref="OwnershipViolationException">A write lease is open
        /// (<see cref="OwnershipResult.ExclusiveLeaseActive"/>), or the owner was moved or released.</exception>
        public ReadLease<TView> BorrowRead<TView>(Func<T, TView> project)
        {
            if (project == null)
            {
                throw new ArgumentNullException(nameof(project));
            }

            OwnershipResult result;
            uint leaseGeneration;
            lock (gate)
            {
                result = cell.BeginShared(out leaseGeneration);
                if (result != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(result);
                }
            }

            return new ReadLease<TView>(
                (generation, exclusiveLease) =>
                {
                    lock (gate)
                    {
                        return cell.CheckLease(generation, exclusiveLease);
                    }
                },
                generation =>
                {
                    lock (gate)
                    {
                        return cell.EndShared(generation);
                    }
                },
                () => project(value),
                leaseGeneration);
        }

        /// <summary>
        /// Opens an exclusive write lease on the payload. One write lease may be open while no shared lease is
        /// open. The lease lives until <see cref="WriteLease{T}.Dispose"/>, not until its last use, and move and
        /// release are rejected while the lease is live.
        /// </summary>
        /// <returns>A write lease whose <see cref="WriteLease{T}.Value"/> returns the payload.</returns>
        /// <exception cref="OwnershipViolationException">A shared or exclusive lease is open
        /// (<see cref="OwnershipResult.SharedLeaseActive"/> or <see cref="OwnershipResult.ExclusiveLeaseActive"/>),
        /// or the owner was moved or released.</exception>
        public WriteLease<T> BorrowWrite()
        {
            OwnershipResult result;
            uint leaseGeneration;
            lock (gate)
            {
                result = cell.BeginExclusive(out leaseGeneration);
                if (result != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(result);
                }
            }

            return new WriteLease<T>(
                (generation, exclusiveLease) =>
                {
                    lock (gate)
                    {
                        return cell.CheckLease(generation, exclusiveLease);
                    }
                },
                generation =>
                {
                    lock (gate)
                    {
                        return cell.EndExclusive(generation);
                    }
                },
                () => value,
                leaseGeneration);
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
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }
            if (release == null)
            {
                throw new ArgumentNullException(nameof(release));
            }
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

        private static void ThrowIfNotSuccess(OwnershipResult result)
        {
            if (result != OwnershipResult.Success)
            {
                throw new OwnershipViolationException(result);
            }
        }
    }
}
