// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

using AnointedAutomation.NativeMemory;
using AnointedAutomation.Ownership;

namespace AnointedAutomation.NativeMemory.Tests;

public static class NativeRegionTests
{
    [Fact]
    public static void BeginWrite_WhileRead_SharedLeaseActive()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease readLease;
        Assert.True(region.BeginRead(out readLease) == OwnershipResult.Success);

        Assert.Equal(OwnershipResult.SharedLeaseActive, region.BeginWrite(out _));
    }

    [Fact]
    public static void Create_AddressPlusLengthOverflows_InvalidArgument()
    {
        var result = NativeRegion.Create(ulong.MaxValue, 10, 4, out _);
        Assert.Equal(OwnershipResult.InvalidArgument, result);
    }

    [Fact]
    public static void Create_Misaligned_InvalidArgument()
    {
        var result = NativeRegion.Create(0x1001, 4096, 4, out _);
        Assert.Equal(OwnershipResult.InvalidArgument, result);
    }

    [Fact]
    public static void Create_ZeroAddress_InvalidArgument()
    {
        var result = NativeRegion.Create(0, 4096, 4, out _);
        Assert.Equal(OwnershipResult.InvalidArgument, result);
    }

    [Fact]
    public static void Create_ZeroLength_InvalidArgument()
    {
        var result = NativeRegion.Create(0x1000, 0, 4, out _);
        Assert.Equal(OwnershipResult.InvalidArgument, result);
    }

    [Fact]
    public static void Release_WhileLease_SharedLeaseActive()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease lease;
        Assert.True(region.BeginRead(out lease) == OwnershipResult.Success);

        Assert.Equal(OwnershipResult.SharedLeaseActive, region.Release());
    }

    [Fact]
    public static void TryRead_AfterEnd_LeaseReleased()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease lease;
        Assert.True(region.BeginRead(out lease) == OwnershipResult.Success);

        Assert.True(region.End(ref lease) == OwnershipResult.Success);

        byte value;
        Assert.Equal(OwnershipResult.LeaseReleased, lease.TryRead(ref region, 0, out value));
    }

    [Fact]
    public static void TryRead_AfterRelease_StaleLease()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease lease;
        Assert.True(region.BeginRead(out lease) == OwnershipResult.Success);

        Assert.True(region.Release() == OwnershipResult.Success);

        byte value;
        Assert.Equal(OwnershipResult.StaleLease, lease.TryRead(ref region, 0, out value));
    }

    [Fact]
    public static void TryRead_OffsetEqualsLength_OutOfBounds()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease lease;
        Assert.True(region.BeginRead(out lease) == OwnershipResult.Success);

        Assert.Equal(OwnershipResult.OutOfBounds, lease.TryRead(ref region, 4096, out _));
    }

    [Fact]
    public static void TryWrite_ThroughReadLease_WrongMode()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease writeLease;
        Assert.True(region.BeginWrite(out writeLease) == OwnershipResult.Success);

        RegionLease readLease;
        Assert.True(region.BeginRead(out readLease) == OwnershipResult.Success);

        Assert.Equal(OwnershipResult.WrongMode, readLease.TryWrite(ref region, 0, 0xAA));
    }

    [Fact]
    public static void WriteThenRead_RoundTrip()
    {
        var region = new NativeRegion();
        Assert.True(NativeRegion.Create(0x1000, 4096, 4, out _) == OwnershipResult.Success);

        RegionLease lease;
        Assert.True(region.BeginWrite(out lease) == OwnershipResult.Success);

        byte testByte = 0xAA;
        Assert.True(lease.TryWrite(ref region, 0, testByte) == OwnershipResult.Success);

        RegionLease readLease;
        Assert.True(region.BeginRead(out readLease) == OwnershipResult.Success);

        byte readValue;
        Assert.True(readLease.TryRead(ref region, 0, out readValue) == OwnershipResult.Success);
        Assert.Equal(testByte, readValue);
    }
}