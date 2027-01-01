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
            ArgumentNullException.ThrowIfNull(existing);
            ArgumentNullException.ThrowIfNull(release);
            return new Owner<T>(OwnershipCell.CreateLive(), existing, release, true);
        }

        /// <summary>
        /// Opens a shared (read) lease that projects the payload through <paramref name="projection"/>. The lease keeps
        /// the cell in the shared state until it is disposed, so move and release are refused while it is open.
        /// </summary>
        /// <typeparam name="U">The projected (immutable) view type.</typeparam>
        /// <param name="projection">The projection from the payload to its immutable view. Must not be null.</param>
        /// <returns>A read lease whose Value is the projection.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="projection"/> is null.</exception>
        /// <exception cref="OwnershipViolationException">The owner is moved, released, or an exclusive lease is open.</exception>
        public AnointedAutomation.Ownership.ReadLease<U> BorrowRead<U>(Func<T, U> projection)
        {
            ArgumentNullException.ThrowIfNull(projection);
            uint leaseGeneration;
            lock (gate)
            {
                if (!cell.IsLive)
                {
                    OwnershipResult releaseResult = cell.Release();
                    throw new OwnershipViolationException(releaseResult);
                }

                OwnershipResult beginResult = cell.BeginShared(out leaseGeneration);
                if (beginResult != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(beginResult);
                }
            }

            U projected;
            try
            {
                projected = projection(value);
            }
            catch
            {
                lock (gate)
                {
                    cell.EndShared(leaseGeneration);
                }

                throw;
            }

            return new AnointedAutomation.Ownership.ReadLease<U>(projected, () =>
            {
                lock (gate)
                {
                    cell.EndShared(leaseGeneration);
                }
            });
        }

        /// <summary>
        /// Opens the one exclusive (write) lease over the payload. The lease keeps the cell in the exclusive state until
        /// it is disposed, so move, release and any shared lease are refused while it is open.
        /// </summary>
        /// <returns>A write lease whose Value is the payload.</returns>
        /// <exception cref="OwnershipViolationException">The owner is moved, released, or any lease is open.</exception>
        public AnointedAutomation.Ownership.WriteLease<T> BorrowWrite()
        {
            uint leaseGeneration;
            lock (gate)
            {
                if (!cell.IsLive)
                {
                    OwnershipResult releaseResult = cell.Release();
                    throw new OwnershipViolationException(releaseResult);
                }

                OwnershipResult beginResult = cell.BeginExclusive(out leaseGeneration);
                if (beginResult != OwnershipResult.Success)
                {
                    throw new OwnershipViolationException(beginResult);
                }
            }

            return new AnointedAutomation.Ownership.WriteLease<T>(value, () =>
            {
                lock (gate)
                {
                    cell.EndExclusive(leaseGeneration);
                }
            });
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

        private static void ThrowIfNotSuccess(OwnershipResult result)
        {
            if (result != OwnershipResult.Success)
            {
                throw new OwnershipViolationException(result);
            }
        }
    }
}

// Jesus is King ✝️