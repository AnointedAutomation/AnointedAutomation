// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory
{
    using AnointedAutomation.Ownership;

    /// <summary>
    /// A scoped read or write lease over a <see cref="NativeRegion"/>. The struct holds integer fields only, allocates
    /// nothing, throws nothing and carries the Linear attribute so the analyzers treat copies as potentially
    /// invalidated at run time.
    /// </summary>
    [Linear]
    public struct RegionLease
    {
        internal ulong address;
        internal int exclusive;
        internal uint generation;
        internal ulong length;

        /// <summary>
        /// The length of the leased region in bytes.
        /// </summary>
        public readonly ulong Length
        {
            get { return length; }
        }

        /// <summary>
        /// Reads one byte at the offset after checking the lease and the bounds.
        /// </summary>
        /// <param name="region">The region the lease was opened on.</param>
        /// <param name="offset">The byte offset from the start of the region; must be less than the region length.</param>
        /// <param name="value">On success, the byte read; otherwise zero.</param>
        /// <returns>Success, or StaleLease, Moved, Released, WrongMode or LeaseReleased from the lease check, or <see cref="OwnershipResult.OutOfBounds"/> when the offset is at or past the length.</returns>
        public readonly OwnershipResult TryRead(ref NativeRegion region, ulong offset, out byte value)
        {
            value = 0;

            if (generation != region.cell.Generation)
            {
                return OwnershipResult.StaleLease;
            }

            OwnershipResult check = region.cell.CheckLease(generation, exclusive != 0);
            if (check != OwnershipResult.Success)
            {
                return check;
            }

            if (offset >= length)
            {
                return OwnershipResult.OutOfBounds;
            }

#pragma warning disable S6640 // The checked pointer dereference is the byte access the region lease exists for.
            unsafe
            {
                byte* pointer = (byte*)address;
                value = pointer[offset];
            }
#pragma warning restore S6640

            return OwnershipResult.Success;
        }

        /// <summary>
        /// Writes one byte at the offset after checking the lease and the bounds. Writing through a read lease returns
        /// <see cref="OwnershipResult.WrongMode"/> and touches no memory.
        /// </summary>
        /// <param name="region">The region the lease was opened on.</param>
        /// <param name="offset">The byte offset from the start of the region; must be less than the region length.</param>
        /// <param name="value">The byte to write.</param>
        /// <returns>Success, or StaleLease, Moved, Released or LeaseReleased from the lease check, <see cref="OwnershipResult.WrongMode"/> through a read lease, or <see cref="OwnershipResult.OutOfBounds"/> when the offset is at or past the length.</returns>
        public readonly OwnershipResult TryWrite(ref NativeRegion region, ulong offset, byte value)
        {
            if (generation != region.cell.Generation)
            {
                return OwnershipResult.StaleLease;
            }

            OwnershipResult check = region.cell.CheckLease(generation, exclusive != 0);
            if (check != OwnershipResult.Success)
            {
                return check;
            }

            if (exclusive == 0)
            {
                return OwnershipResult.WrongMode;
            }

            if (offset >= length)
            {
                return OwnershipResult.OutOfBounds;
            }

#pragma warning disable S6640 // The checked pointer dereference is the byte access the region lease exists for.
            unsafe
            {
                byte* pointer = (byte*)address;
                pointer[offset] = value;
            }
#pragma warning restore S6640

            return OwnershipResult.Success;
        }
    }
}
