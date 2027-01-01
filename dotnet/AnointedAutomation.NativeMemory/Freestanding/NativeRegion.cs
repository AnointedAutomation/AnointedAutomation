// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory
{
    using AnointedAutomation.Ownership;

    /// <summary>
    /// A region of native memory that the caller already owns. The struct holds integer fields and one
    /// <see cref="OwnershipCell"/> only, allocates nothing, throws nothing and carries the Linear attribute so the
    /// analyzers treat copies as potentially invalidated at run time.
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
        /// Begins a shared read lease on the region. A read lease may be held at the same time as other read leases,
        /// but not while an exclusive lease is open.
        /// </summary>
        /// <param name="lease">On success, the read lease; otherwise the default lease.</param>
        /// <returns>Success, or the result of the underlying shared lease: Moved, Released or ExclusiveLeaseActive.</returns>
        public OwnershipResult BeginRead(out RegionLease lease)
        {
            uint leaseGeneration;
            OwnershipResult result = cell.BeginShared(out leaseGeneration);
            if (result != OwnershipResult.Success)
            {
                lease = default;
                return result;
            }

            lease = new RegionLease();
            lease.address = address;
            lease.length = length;
            lease.generation = leaseGeneration;
            lease.exclusive = 0;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Begins an exclusive write lease on the region. An exclusive lease needs no other open lease.
        /// </summary>
        /// <param name="lease">On success, the write lease; otherwise the default lease.</param>
        /// <returns>Success, or the result of the underlying exclusive lease: Moved, Released, ExclusiveLeaseActive or SharedLeaseActive.</returns>
        public OwnershipResult BeginWrite(out RegionLease lease)
        {
            uint leaseGeneration;
            OwnershipResult result = cell.BeginExclusive(out leaseGeneration);
            if (result != OwnershipResult.Success)
            {
                lease = default;
                return result;
            }

            lease = new RegionLease();
            lease.address = address;
            lease.length = length;
            lease.generation = leaseGeneration;
            lease.exclusive = 1;
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Creates a <see cref="NativeRegion"/> from a caller-supplied address, length and alignment.
        /// </summary>
        /// <param name="address">The start address of the region; must not be zero and must be a multiple of the alignment.</param>
        /// <param name="length">The length of the region in bytes; must not be zero.</param>
        /// <param name="alignment">The alignment of the address; must be a power of two.</param>
        /// <param name="region">On success, the created region; otherwise the default region.</param>
        /// <returns>Success, or <see cref="OwnershipResult.InvalidArgument"/> when an argument is zero, the alignment is not a power of two, the address is misaligned or address plus length overflows.</returns>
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

            if (address > ulong.MaxValue - length)
            {
                return OwnershipResult.InvalidArgument;
            }

            region.address = address;
            region.length = length;
            region.cell = OwnershipCell.CreateLive();
            return OwnershipResult.Success;
        }

        /// <summary>
        /// Ends the lease named by the lease handle. The region owns no memory, so ending a lease only closes it in the
        /// cell and never frees anything.
        /// </summary>
        /// <param name="lease">The lease to end.</param>
        /// <returns>Success, or StaleLease when the handle belongs to another generation, or LeaseReleased when no lease of that kind is open.</returns>
        public OwnershipResult End(ref RegionLease lease)
        {
            if (lease.exclusive != 0)
            {
                return cell.EndExclusive(lease.generation);
            }

            return cell.EndShared(lease.generation);
        }

        /// <summary>
        /// Ends ownership of the region. The region owns no memory, so this never frees anything; the cell becomes
        /// Released and the generation increases, so open lease handles become stale.
        /// </summary>
        /// <returns>Success, or Moved, Released, ExclusiveLeaseActive or SharedLeaseActive.</returns>
        public OwnershipResult Release()
        {
            return cell.Release();
        }
    }
}
