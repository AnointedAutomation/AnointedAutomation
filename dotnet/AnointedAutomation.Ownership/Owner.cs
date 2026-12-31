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

        /// <summary>Creates an owner over a value and its shared ownership cell.</summary>
        /// <param name="cell">The state that tracks borrows and moves.</param>
        /// <param name="value">The owned value.</param>
        /// <param name="release">The action that releases the value.</param>
        /// <param name="isAdopted">Whether the value was adopted from elsewhere.</param>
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

        /// <summary>Throws when the ownership contract refused an operation.</summary>
        /// <param name="result">The outcome to check.</param>
        private static void ThrowIfNotSuccess(OwnershipResult result)
        {
            if (result != OwnershipResult.Success)
            {
                throw new OwnershipViolationException(result);
            }
        }
    }
}
