// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Tests;

using System;
using System.Runtime.CompilerServices;
using Xunit;

/// <summary>
/// Tests for <see cref="SpanLease{T}"/>: the lease sees the buffer, keeps the memory alive and releases it exactly once.
/// </summary>
public class SpanLeaseTests
{
	/// <summary>Proves BorrowSpan on a disposed buffer throws ObjectDisposedException and frees nothing.</summary>
	[Fact]
	public void BorrowSpan_AfterBufferDisposed_ThrowsObjectDisposed()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		buffer.Dispose();
		Assert.Throws<ObjectDisposedException>(() => buffer.BorrowSpan());
		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Proves disposing a buffer with an open lease defers the free to the lease and still rejects new leases.</summary>
	[Fact]
	public void DisposeBuffer_WhileLeased_FreesWhenLeaseEnds()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		SpanLease<int> lease = buffer.BorrowSpan();

		buffer.Dispose();
		Assert.Equal(0, fake.FreeCallCount);
		Assert.Throws<ObjectDisposedException>(() => buffer.BorrowSpan());

		lease.Dispose();
		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Proves a lease disposed twice releases once and leaves the buffer usable.</summary>
	[Fact]
	public void DisposeLease_Twice_ReleasesOnce()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		SpanLease<int> lease = buffer.BorrowSpan();
		lease.Dispose();
		lease.Dispose();

		buffer.Write(0, 7);
		Assert.Equal(7, buffer.Read(0));
		Assert.Equal(0, fake.FreeCallCount);
	}

	/// <summary>Proves an open lease keeps an otherwise unreachable buffer alive until the lease ends.</summary>
	[Fact]
	public void OpenLease_KeepsUnreachableBufferAlive()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		SpanLease<int> lease = AllocateAndLease(fake);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		Assert.Equal(0, fake.FreeCallCount);

		lease.Dispose();
		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Proves the span of a disposed lease throws ObjectDisposedException.</summary>
	[Fact]
	public void Span_AfterLeaseDisposed_ThrowsObjectDisposed()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		Assert.Throws<ObjectDisposedException>(() => ReadSpanAfterLeaseDispose(buffer));
	}

	/// <summary>Proves the span and Read/Write see the same elements and the span length equals Length.</summary>
	[Fact]
	public void Span_SeesWritesAndWritesAreRead()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 3, 4);
		SpanLease<int> lease = buffer.BorrowSpan();
		Assert.Equal(3, lease.Span.Length);

		buffer.Write(0, 11);
		Assert.Equal(11, lease.Span[0]);

		lease.Span[1] = 22;
		Assert.Equal(22, buffer.Read(1));

		lease.Dispose();
	}

	/// <summary>Proves two leases free the memory only after the last one ends.</summary>
	[Fact]
	public void TwoLeases_FreeAfterTheLastOne()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		SpanLease<int> first = buffer.BorrowSpan();
		SpanLease<int> second = buffer.BorrowSpan();

		buffer.Dispose();
		first.Dispose();
		Assert.Equal(0, fake.FreeCallCount);

		second.Dispose();
		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Allocates a buffer that nothing but the lease refers to.</summary>
	/// <param name="fake">The allocator that records the free.</param>
	/// <returns>A lease that keeps the unreachable buffer alive.</returns>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static SpanLease<int> AllocateAndLease(FakeNativeAllocator fake)
	{
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 4, 4);
		return buffer.BorrowSpan();
	}

	/// <summary>Borrows a lease, disposes it and then reads the span, which must throw.</summary>
	/// <param name="buffer">The live buffer.</param>
	/// <returns>The span length, which is never reached.</returns>
	private static int ReadSpanAfterLeaseDispose(NativeBuffer<int> buffer)
	{
		SpanLease<int> lease = buffer.BorrowSpan();
		lease.Dispose();
		return lease.Span.Length;
	}
}
