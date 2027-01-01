// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Tests;

using System;
using AnointedAutomation.NativeMemory;
using AnointedAutomation.Ownership;
using Xunit;

/// <summary>
/// Tests for owning a <see cref="NativeBuffer{T}"/> through <see cref="Owner{T}"/>.
/// </summary>
public sealed class OwnedBufferTests
{
    /// <summary>
    /// Proves that disposing an owner while a read lease is open throws and does not free the buffer.
    /// </summary>
    [Fact]
    public void Dispose_DuringReadLease_Throws_BufferNotFreed()
    {
        FakeNativeAllocator allocator = new FakeNativeAllocator();
        Owner<NativeBuffer<int>> owner = Owner<NativeBuffer<int>>.Create(
            () => NativeBuffer<int>.Allocate(allocator, 16, 8),
            buffer => buffer.Dispose());
        ReadLease<NativeBufferView<int>> lease = owner.BorrowRead(buffer => buffer.View);
        Assert.Throws<OwnershipViolationException>(() => owner.Dispose());
        Assert.Equal(0, allocator.FreeCallCount);
        lease.Dispose();
    }

    /// <summary>
    /// Proves that moving an owner transfers the buffer and that releasing the successor frees the allocation exactly once.
    /// </summary>
    [Fact]
    public void Move_TransfersBuffer_ReleaseFreesOnce()
    {
        FakeNativeAllocator allocator = new FakeNativeAllocator();
        Owner<NativeBuffer<int>> owner = Owner<NativeBuffer<int>>.Create(
            () => NativeBuffer<int>.Allocate(allocator, 16, 8),
            buffer => buffer.Dispose());
        Owner<NativeBuffer<int>> successor = owner.Move();
        successor.Dispose();
        Assert.Equal(1, allocator.FreeCallCount);
    }

    /// <summary>
    /// Proves that two overlapping read leases reject a write lease.
    /// </summary>
    [Fact]
    public void ReadLeases_Overlap_WriteLeaseRejected()
    {
        FakeNativeAllocator allocator = new FakeNativeAllocator();
        Owner<NativeBuffer<int>> owner = Owner<NativeBuffer<int>>.Create(
            () => NativeBuffer<int>.Allocate(allocator, 16, 8),
            buffer => buffer.Dispose());
        ReadLease<NativeBufferView<int>> first = owner.BorrowRead(buffer => buffer.View);
        ReadLease<NativeBufferView<int>> second = owner.BorrowRead(buffer => buffer.View);
        Assert.Throws<OwnershipViolationException>(() => owner.BorrowWrite());
        first.Dispose();
        second.Dispose();
        owner.Dispose();
    }

    /// <summary>
    /// Proves that a view taken before release throws ObjectDisposedException on read and never reads memory.
    /// </summary>
    [Fact]
    public void View_AfterRelease_ThrowsObjectDisposed_NoRead()
    {
        FakeNativeAllocator allocator = new FakeNativeAllocator();
        Owner<NativeBuffer<int>> owner = Owner<NativeBuffer<int>>.Create(
            () => NativeBuffer<int>.Allocate(allocator, 16, 8),
            buffer => buffer.Dispose());
        NativeBufferView<int> view = owner.Value.View;
        owner.Dispose();
        Assert.Throws<ObjectDisposedException>(() => view.Read(0));
    }
}

// Jesus is King ✝️