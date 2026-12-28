// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// The ownership state machine: live, moved or released, with shared and exclusive leases. The type is
    /// single-threaded and written for the freestanding subset: integer fields only, no exceptions, no allocation and
    /// no generics. Every call returns an <see cref="OwnershipResult"/>.
    /// </summary>
    [Linear]
    public struct OwnershipCell
    {
        private int exclusive;
        private uint generation;
        private int sharedCount;
        private int state;

        /// <summary>
        /// The generation of the cell. It increases by one on every <see cref="Move"/> and <see cref="Release"/>.
        /// </summary>
        public readonly uint Generation
        {
            get { return generation; }
        }

        /// <summary>
        /// True while the cell is live and false after a <see cref="Move"/> or <see cref="Release"/>.
        /// </summary>
        public readonly bool IsLive
        {
            get { return state == 0; }
        }

        /// <summary>
        /// Opens the one exclusive lease. An exclusive lease needs a live cell with no open lease.
        /// </summary>
        /// <param name="leaseGeneration">The generation to pass to <see cref="CheckLease"/> and <see cref="EndExclusive"/>, or zero on failure.</param>
        /// <returns>Success, or Moved, Released, ExclusiveLeaseActive or SharedLeaseActive.</returns>
        public OwnershipResult BeginExclusive(out uint leaseGeneration)
        {
            leaseGeneration = 0;
            if (state == 1)
            {
                return OwnershipResult.Moved;
            }

            if (state == 2)
            {
                return OwnershipResult.Released;
            }

            if (exclusive != 0)
            {
                return OwnershipResult.ExclusiveLeaseActive;
            }

            if (sharedCount != 0)
            {
                return OwnershipResult.SharedLeaseActive;
            }

            exclusive = 1;
            leaseGeneration = generation;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Opens one shared lease. Shared leases may overlap while no exclusive lease is open.
        /// </summary>
        /// <param name="leaseGeneration">The generation to pass to <see cref="CheckLease"/> and <see cref="EndShared"/>, or zero on failure.</param>
        /// <returns>Success, or Moved, Released, ExclusiveLeaseActive or OutOfBounds.</returns>
        public OwnershipResult BeginShared(out uint leaseGeneration)
        {
            leaseGeneration = 0;
            if (state == 1)
            {
                return OwnershipResult.Moved;
            }

            if (state == 2)
            {
                return OwnershipResult.Released;
            }

            if (exclusive != 0)
            {
                return OwnershipResult.ExclusiveLeaseActive;
            }

            if (sharedCount == int.MaxValue)
            {
                return OwnershipResult.OutOfBounds;
            }

            sharedCount = sharedCount + 1;
            leaseGeneration = generation;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Checks that a lease handle is still valid for the cell.
        /// </summary>
        /// <param name="leaseGeneration">The generation returned by the Begin call.</param>
        /// <param name="exclusiveLease">True for an exclusive lease and false for a shared lease.</param>
        /// <returns>Success only while the cell is live, the generation matches and a lease of that kind is open; otherwise Moved, Released, StaleLease, WrongMode or LeaseReleased.</returns>
        public readonly OwnershipResult CheckLease(uint leaseGeneration, bool exclusiveLease)
        {
            if (state == 1)
            {
                return OwnershipResult.Moved;
            }

            if (state == 2)
            {
                return OwnershipResult.Released;
            }

            if (leaseGeneration != generation)
            {
                return OwnershipResult.StaleLease;
            }

            if (exclusiveLease)
            {
                if (exclusive != 0)
                {
                    return OwnershipResult.Success;
                }

                if (sharedCount != 0)
                {
                    return OwnershipResult.WrongMode;
                }

                return OwnershipResult.LeaseReleased;
            }

            if (sharedCount != 0)
            {
                return OwnershipResult.Success;
            }

            if (exclusive != 0)
            {
                return OwnershipResult.WrongMode;
            }

            return OwnershipResult.LeaseReleased;
        }

        /// <summary>
        /// Creates a live cell in the live state at generation zero.
        /// </summary>
        /// <returns>A live cell.</returns>
        public static OwnershipCell CreateLive()
        {
            OwnershipCell cell = default;
            cell.state = 0;
            cell.sharedCount = 0;
            cell.exclusive = 0;
            cell.generation = 0;
            return cell;
        }

        /// <summary>
        /// Ends the exclusive lease named by the generation. A generation that differs returns StaleLease and leaves
        /// the cell alone. A matching generation with no open lease returns LeaseReleased.
        /// </summary>
        /// <param name="leaseGeneration">The generation returned by <see cref="BeginExclusive"/>.</param>
        /// <returns>Success, StaleLease or LeaseReleased.</returns>
        public OwnershipResult EndExclusive(uint leaseGeneration)
        {
            if (leaseGeneration != generation)
            {
                return OwnershipResult.StaleLease;
            }

            if (exclusive == 0)
            {
                return OwnershipResult.LeaseReleased;
            }

            exclusive = 0;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Ends the shared lease named by the generation. A generation that differs returns StaleLease and leaves the
        /// cell alone. A matching generation with no open shared lease returns LeaseReleased.
        /// </summary>
        /// <param name="leaseGeneration">The generation returned by <see cref="BeginShared"/>.</param>
        /// <returns>Success, StaleLease or LeaseReleased.</returns>
        public OwnershipResult EndShared(uint leaseGeneration)
        {
            if (leaseGeneration != generation)
            {
                return OwnershipResult.StaleLease;
            }

            if (sharedCount == 0)
            {
                return OwnershipResult.LeaseReleased;
            }

            sharedCount = sharedCount - 1;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Moves a live cell with no open lease to a fresh live successor. The source becomes moved and its generation
        /// increases by one.
        /// </summary>
        /// <param name="successor">The live successor on Success, or the default cell on failure.</param>
        /// <returns>Success, Moved, Released, ExclusiveLeaseActive or SharedLeaseActive.</returns>
        public OwnershipResult Move(out OwnershipCell successor)
        {
            successor = default;
            if (state == 1)
            {
                return OwnershipResult.Moved;
            }

            if (state == 2)
            {
                return OwnershipResult.Released;
            }

            if (exclusive != 0)
            {
                return OwnershipResult.ExclusiveLeaseActive;
            }

            if (sharedCount != 0)
            {
                return OwnershipResult.SharedLeaseActive;
            }

            state = 1;
            generation = generation + 1;
            successor = CreateLive();
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Releases a live cell with no open lease. The cell becomes released and its generation increases by one.
        /// </summary>
        /// <returns>Success, Moved, Released, ExclusiveLeaseActive or SharedLeaseActive.</returns>
        public OwnershipResult Release()
        {
            if (state == 1)
            {
                return OwnershipResult.Moved;
            }

            if (state == 2)
            {
                return OwnershipResult.Released;
            }

            if (exclusive != 0)
            {
                return OwnershipResult.ExclusiveLeaseActive;
            }

            if (sharedCount != 0)
            {
                return OwnershipResult.SharedLeaseActive;
            }

            state = 2;
            generation = generation + 1;
            return OwnershipResult.Success;
        }
    }
}
