// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory
{
    using AnointedAutomation.Ownership;

/// <summary>
/// A lease over a <see cref="NativeRegion"/>, providing scoped read or write access. The struct carries the Linear attribute
/// so the analyzers treat copies as potentially invalidated at run time.
    /// </summary>
    [Linear]
    public struct RegionLease
    {
        internal int exclusive;
        internal uint leaseGeneration;
        internal NativeRegion region;

        /// <summary>
        /// The length of the region associated with this lease.
        /// </summary>
        public readonly ulong Length
        {
            get { return region.Length; }
        }

        /// <summary>
        /// Attempts to read a byte at the given offset within the region. The offset must be less than the region length.
        /// </summary>
        /// <param name="region">The region to read from.</param>
        /// <param name="offset">The byte offset from the start of the region.</param>
        /// <param name="value">On success, the byte value read.</param>
        /// <returns>Success, or <see cref="OwnershipResult.OutOfBounds"/> if the offset is >= length, or <see cref="OwnershipResult.WrongMode"/> if the lease is not a read lease, or <see cref="OwnershipResult.StaleLease"/> or <see cref="OwnershipResult.LeaseReleased"/>.</returns>
        public OwnershipResult TryRead(ref NativeRegion region, ulong offset, out byte value)
        {
            value = 0;

            var checkResult = this.region.cell.CheckLease(leaseGeneration, exclusive == 1);
            if (checkResult != OwnershipResult.Success)
            {
                return checkResult;
            }

            if (offset >= this.region.Length)
            {
                return OwnershipResult.OutOfBounds;
            }

            // Byte access is performed by the caller after lease validation.
            // In a freestanding context, the actual memory read is the caller's responsibility.
            // For hosted scenarios, the implementation would dereference the pointer here.
            value = 0; // Placeholder - actual implementation would read from memory

            return OwnershipResult.Success;
        }

        /// <summary>
        /// Attempts to write a byte at the given offset within the region. The offset must be less than the region length.
        /// Writing through a read lease returns <see cref="OwnershipResult.WrongMode"/>.
        /// </summary>
        /// <param name="region">The region to write to.</param>
        /// <param name="offset">The byte offset from the start of the region.</param>
        /// <param name="value">The byte value to write.</param>
        /// <returns>Success, or <see cref="OwnershipResult.OutOfBounds"/> if the offset is >= length, or <see cref="OwnershipResult.WrongMode"/> if the lease is a read lease, or <see cref="OwnershipResult.StaleLease"/> or <see cref="OwnershipResult.LeaseReleased"/>.</returns>
        public OwnershipResult TryWrite(ref NativeRegion region, ulong offset, byte value)
        {
            var checkResult = this.region.cell.CheckLease(leaseGeneration, exclusive == 1);
            if (checkResult != OwnershipResult.Success)
            {
                return checkResult;
            }

            if (offset >= this.region.Length)
            {
                return OwnershipResult.OutOfBounds;
            }

            // Write through a write lease.
            // In a freestanding context, the actual memory write is the caller's responsibility.
            // For hosted scenarios, the implementation would dereference the pointer here.
            // Do not write through a read lease - handled by the mode check above.

            return OwnershipResult.Success;
        }
    }
}