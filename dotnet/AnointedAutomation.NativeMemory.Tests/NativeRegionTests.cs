// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Runtime.InteropServices;

using Xunit;

using AnointedAutomation.Ownership;

namespace AnointedAutomation.NativeMemory.Tests
{
    /// <summary>
    /// Unit tests for the caller-supplied region path. The regions are backed by one aligned native block allocated
    /// in the constructor and freed in <see cref="Dispose"/>.
    /// </summary>
    public sealed class NativeRegionTests : IDisposable
    {
        private const ulong BufferAlignment = 64;
        private const ulong BufferSize = 4096;

        private readonly IntPtr buffer;
        private readonly IntPtr rawBuffer;

        /// <summary>
        /// Allocates the aligned native block every test uses as the caller-supplied memory.
        /// </summary>
        public NativeRegionTests()
        {
            rawBuffer = Marshal.AllocHGlobal((int)(BufferSize + BufferAlignment));
            long aligned = (rawBuffer.ToInt64() + (long)BufferAlignment - 1) & ~((long)BufferAlignment - 1);
            buffer = new IntPtr(aligned);
        }

        /// <summary>
        /// Proves that an exclusive lease is refused while a read lease is open.
        /// </summary>
        [Fact]
        public void BeginWrite_WhileRead_SharedLeaseActive()
        {
            NativeRegion region = CreateRegion();

            RegionLease readLease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out readLease));

            Assert.Equal(OwnershipResult.SharedLeaseActive, region.BeginWrite(out _));
        }

        /// <summary>
        /// Proves that address plus length overflowing <see cref="ulong"/> is rejected.
        /// </summary>
        [Fact]
        public void Create_AddressPlusLengthOverflows_InvalidArgument()
        {
            Assert.Equal(OwnershipResult.InvalidArgument, NativeRegion.Create(ulong.MaxValue, 10, 4, out _));
        }

        /// <summary>
        /// Proves that an address that is not a multiple of the alignment is rejected.
        /// </summary>
        [Fact]
        public void Create_Misaligned_InvalidArgument()
        {
            Assert.Equal(OwnershipResult.InvalidArgument, NativeRegion.Create(4097, 4096, 4, out _));
        }

        /// <summary>
        /// Proves that address zero is rejected.
        /// </summary>
        [Fact]
        public void Create_ZeroAddress_InvalidArgument()
        {
            Assert.Equal(OwnershipResult.InvalidArgument, NativeRegion.Create(0, 4096, 4, out _));
        }

        /// <summary>
        /// Proves that length zero is rejected.
        /// </summary>
        [Fact]
        public void Create_ZeroLength_InvalidArgument()
        {
            Assert.Equal(OwnershipResult.InvalidArgument, NativeRegion.Create(1024, 0, 4, out _));
        }

        /// <summary>
        /// Frees the native block allocated for the test.
        /// </summary>
        public void Dispose()
        {
            Marshal.FreeHGlobal(rawBuffer);
        }

        /// <summary>
        /// Proves that releasing the region while a read lease is open is refused.
        /// </summary>
        [Fact]
        public void Release_WhileLease_SharedLeaseActive()
        {
            NativeRegion region = CreateRegion();

            RegionLease lease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out lease));

            Assert.Equal(OwnershipResult.SharedLeaseActive, region.Release());
        }

        /// <summary>
        /// Proves that reading through a lease that has been ended returns LeaseReleased.
        /// </summary>
        [Fact]
        public void TryRead_AfterEnd_LeaseReleased()
        {
            NativeRegion region = CreateRegion();

            RegionLease lease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out lease));
            Assert.Equal(OwnershipResult.Success, region.End(ref lease));

            byte value;
            Assert.Equal(OwnershipResult.LeaseReleased, lease.TryRead(ref region, 0, out value));
        }

        /// <summary>
        /// Proves that reading through a lease handle from before the release returns StaleLease, because the release
        /// increases the cell generation.
        /// </summary>
        [Fact]
        public void TryRead_AfterRelease_StaleLease()
        {
            NativeRegion region = CreateRegion();

            RegionLease lease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out lease));
            Assert.Equal(OwnershipResult.Success, region.End(ref lease));
            Assert.Equal(OwnershipResult.Success, region.Release());

            byte value;
            Assert.Equal(OwnershipResult.StaleLease, lease.TryRead(ref region, 0, out value));
        }

        /// <summary>
        /// Proves that an offset equal to the region length is refused as OutOfBounds without touching memory.
        /// </summary>
        [Fact]
        public void TryRead_OffsetEqualsLength_OutOfBounds()
        {
            NativeRegion region = CreateRegion();

            RegionLease lease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out lease));

            byte value;
            Assert.Equal(OwnershipResult.OutOfBounds, lease.TryRead(ref region, BufferSize, out value));
        }

        /// <summary>
        /// Proves that writing through a read lease returns WrongMode and leaves the byte unchanged.
        /// </summary>
        [Fact]
        public void TryWrite_ThroughReadLease_WrongMode()
        {
            NativeRegion region = CreateRegion();

            RegionLease writeLease;
            Assert.Equal(OwnershipResult.Success, region.BeginWrite(out writeLease));
            Assert.Equal(OwnershipResult.Success, writeLease.TryWrite(ref region, 0, 0x11));
            Assert.Equal(OwnershipResult.Success, region.End(ref writeLease));

            RegionLease readLease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out readLease));
            Assert.Equal(OwnershipResult.WrongMode, readLease.TryWrite(ref region, 0, 0xAA));

            byte value;
            Assert.Equal(OwnershipResult.Success, readLease.TryRead(ref region, 0, out value));
            Assert.Equal((byte)0x11, value);
        }

        /// <summary>
        /// Proves that a byte written through a write lease is read back through a read lease at the same offset.
        /// </summary>
        [Fact]
        public void WriteThenRead_RoundTrip()
        {
            NativeRegion region = CreateRegion();

            RegionLease writeLease;
            Assert.Equal(OwnershipResult.Success, region.BeginWrite(out writeLease));
            Assert.Equal(OwnershipResult.Success, writeLease.TryWrite(ref region, 7, 0xAA));
            Assert.Equal(OwnershipResult.Success, region.End(ref writeLease));

            RegionLease readLease;
            Assert.Equal(OwnershipResult.Success, region.BeginRead(out readLease));

            byte value;
            Assert.Equal(OwnershipResult.Success, readLease.TryRead(ref region, 7, out value));
            Assert.Equal((byte)0xAA, value);
        }

        private NativeRegion CreateRegion()
        {
            NativeRegion region;
            Assert.Equal(OwnershipResult.Success, NativeRegion.Create((ulong)(nuint)buffer, BufferSize, BufferAlignment, out region));
            return region;
        }
    }
}
