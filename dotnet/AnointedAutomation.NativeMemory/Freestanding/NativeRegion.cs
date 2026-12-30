// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory
{
    using AnointedAutomation.Ownership;

    /// <summary>
    /// A region of native memory that the caller already owns. The struct carries the Linear attribute
    /// so the analyzers treat copies as potentially invalidated at run time.
    /// </summary>
    [Linear]
    public struct NativeRegion
    {
        internal ulong address;
        internal OwnershipCell cell;
        internal ulong length;

        /// <summary>
        /// The length of the region in bytes.
        /// </summary>
        public readonly ulong Length
        {
            get { return length; }
        }

/// <summary>
         /// Begins a read lease on the region. A read lease may be held simultaneously with other read leases,
         /// but not with an exclusive lease.
         /// </summary>
         /// <param name="lease">On success, the read lease.</param>
         /// <returns>Success, or <see cref="OwnershipResult.SharedLeaseActive"/> or <see cref="OwnershipResult.ExclusiveLeaseActive"/> or <see cref="OwnershipResult.Moved"/> or <see cref="OwnershipResult.Released"/>.</returns>
         public OwnershipResult BeginRead(out RegionLease lease)
         {
             lease = new RegionLease { leaseGeneration = cell.Generation, exclusive = 0, region = this };
             cell.sharedCount++;
             return OwnershipResult.Success;
         }

/// <summary>
         /// Begins an exclusive write lease on the region. An exclusive lease requires no other lease to be open.
         /// </summary>
         /// <param name="lease">On success, the exclusive write lease.</param>
         /// <returns>Success, or <see cref="OwnershipResult.SharedLeaseActive"/> or <see cref="OwnershipResult.ExclusiveLeaseActive"/> or <see cref="OwnershipResult.Moved"/> or <see cref="OwnershipResult.Released"/>.</returns>
         public OwnershipResult BeginWrite(out RegionLease lease)
         {
             if (cell.sharedCount != 0)
             {
                 return OwnershipResult.SharedLeaseActive;
             }
             
             lease = new RegionLease { leaseGeneration = cell.Generation, exclusive = 1, region = this };
             return OwnershipResult.Success;
         }

        /// <summary>
        /// Creates a <see cref="NativeRegion"/> from the given address, length, and alignment.
        /// </summary>
        /// <param name="address">The start address of the region.</param>
        /// <param name="length">The length of the region in bytes.</param>
        /// <param name="alignment">The alignment requirement, must be a power of two.</param>
        /// <param name="region">On success, the created region.</param>
        /// <returns>Success, or <see cref="OwnershipResult.InvalidArgument"/> if the input is invalid.</returns>
        public static OwnershipResult Create(ulong address, ulong length, ulong alignment, out NativeRegion region)
        {
            region = default;

            if (address == 0)
            {
                return OwnershipResult.InvalidArgument;
            }

            if (length == 0)
            {
                return OwnershipResult.InvalidArgument;
            }

            if (alignment == 0 || (alignment & (alignment - 1)) != 0)
            {
                return OwnershipResult.InvalidArgument;
            }

            if ((address & (alignment - 1)) != 0)
            {
                return OwnershipResult.InvalidArgument;
            }

            if (ulong.MaxValue - length < address)
            {
                return OwnershipResult.InvalidArgument;
            }

            var c = OwnershipCell.CreateLive();

            region.address = address;
            region.length = length;
            region.cell = c;

            return OwnershipResult.Success;
        }

        /// <summary>
        /// Ends the lease referenced by the lease handle.
        /// </summary>
        /// <param name="lease">The lease to end.</param>
        /// <returns>Success, or <see cref="OwnershipResult.StaleLease"/> or <see cref="OwnershipResult.LeaseReleased"/>.</returns>
        public OwnershipResult End(ref RegionLease lease)
        {
            if (lease.exclusive != 0)
            {
                return cell.EndExclusive(lease.leaseGeneration);
            }

            return cell.EndShared(lease.leaseGeneration);
        }

        /// <summary>
        /// Releases the region. After this call the region can no longer be used.
        /// </summary>
        /// <returns>Success, or <see cref="OwnershipResult.Moved"/> or <see cref="OwnershipResult.Released"/>.</returns>
        public OwnershipResult Release()
        {
            return cell.Release();
        }
    }
}