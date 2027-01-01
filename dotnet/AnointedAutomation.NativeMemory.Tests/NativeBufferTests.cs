// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Tests;

using System;
using System.Runtime.CompilerServices;
using Xunit;

/// <summary>
/// Tests for <see cref="NativeBuffer{T}"/>: checked allocation, bounds-checked access and exactly-once release
/// with the <see cref="System.Runtime.InteropServices.SafeHandle"/> finalizer fallback.
/// </summary>
public class NativeBufferTests
{
	/// <summary>Proves an alignment that is not a power of two is rejected before any allocation.</summary>
	[Fact]
	public void Allocate_AlignmentNotPowerOfTwo_Throws()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		Assert.Throws<ArgumentOutOfRangeException>(() => NativeBuffer<int>.Allocate(fake, 1, 3));
		Assert.Throws<ArgumentOutOfRangeException>(() => NativeBuffer<int>.Allocate(fake, 1, 5));
		Assert.Throws<ArgumentOutOfRangeException>(() => NativeBuffer<int>.Allocate(fake, 1, 0));
		Assert.Equal(0, fake.AllocateCallCount);
	}

	/// <summary>Proves an allocator that returns IntPtr.Zero becomes NativeAllocationException with the byte count and alignment.</summary>
	[Fact]
	public void Allocate_AllocatorReturnsZero_ThrowsNativeAllocationException()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator(failAllocation: true);
		NativeAllocationException exception = Assert.Throws<NativeAllocationException>(() => NativeBuffer<int>.Allocate(fake, 3, 8));
		Assert.Equal((nuint)12, exception.ByteCount);
		Assert.Equal((nuint)8, exception.Alignment);
	}

	/// <summary>Proves the byte count is checked before any allocation: long length int.MaxValue / 4 overflows and the allocator is not called.</summary>
	[Fact]
	public void Allocate_LengthTimesSizeOverflows_Throws_NoAllocation()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		Assert.Throws<ArgumentOutOfRangeException>(() => NativeBuffer<long>.Allocate(fake, int.MaxValue / 4, 64));
		Assert.Equal(0, fake.AllocateCallCount);
	}

	/// <summary>Proves a null allocator fails fast with ArgumentNullException.</summary>
	[Fact]
	public void Allocate_NullAllocator_Throws()
	{
		Assert.Throws<ArgumentNullException>(() => NativeBuffer<int>.Allocate(null!, 1, 4));
	}

	/// <summary>Proves the allocator receives length times element size and the requested alignment.</summary>
	[Fact]
	public void Allocate_PassesByteCountAndAlignment()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 10, 64);
		Assert.Equal(10, buffer.Length);
		Assert.Equal((nuint)40, fake.LastAllocate.ByteCount);
		Assert.Equal((nuint)64, fake.LastAllocate.Alignment);
	}

	/// <summary>Proves an empty buffer is rejected before any allocation.</summary>
	[Fact]
	public void Allocate_ZeroLength_Throws()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		Assert.Throws<ArgumentOutOfRangeException>(() => NativeBuffer<int>.Allocate(fake, 0, 1));
		Assert.Equal(0, fake.AllocateCallCount);
	}

	/// <summary>Proves a second Dispose does not free the memory again.</summary>
	[Fact]
	public void Dispose_Twice_FreesOnce()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 1, 4);
		buffer.Dispose();
		buffer.Dispose();
		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Proves the SafeHandle finalizer frees a buffer the caller never disposed.</summary>
	[Fact]
	public void Finalizer_FreesUndisposedBuffer()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		AllocateAndAbandon(fake);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		Assert.Equal(1, fake.FreeCallCount);
	}

	/// <summary>Proves every element reads back the value written to it, including the first and last index.</summary>
	[Fact]
	public void ReadWrite_RoundTrip()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 5, 8);
		buffer.Write(0, 42);
		buffer.Write(1, -7);
		buffer.Write(2, 0);
		buffer.Write(3, 100);
		buffer.Write(4, int.MinValue);

		Assert.Equal(42, buffer.Read(0));
		Assert.Equal(-7, buffer.Read(1));
		Assert.Equal(0, buffer.Read(2));
		Assert.Equal(100, buffer.Read(3));
		Assert.Equal(int.MinValue, buffer.Read(4));
	}

	/// <summary>Proves Read and Write after Dispose throw ObjectDisposedException.</summary>
	[Fact]
	public void Read_AfterDispose_ThrowsObjectDisposed()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 1, 4);
		buffer.Dispose();
		Assert.Throws<ObjectDisposedException>(() => buffer.Read(0));
		Assert.Throws<ObjectDisposedException>(() => buffer.Write(0, 1));
	}

	/// <summary>Proves an index equal to Length is rejected before any pointer arithmetic.</summary>
	[Fact]
	public void Read_IndexEqualsLength_Throws()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 3, 4);
		Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Read(3));
	}

	/// <summary>Proves a negative index is rejected before any pointer arithmetic.</summary>
	[Fact]
	public void Write_NegativeIndex_Throws()
	{
		FakeNativeAllocator fake = new FakeNativeAllocator();
		using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 3, 4);
		Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Write(-1, default));
	}


	/// <summary>Allocates a buffer and drops it without disposing, so only the finalizer can free it.</summary>
	/// <param name="fake">The allocator that records the free.</param>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void AllocateAndAbandon(FakeNativeAllocator fake)
	{
		NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(fake, 1, 4);
		Assert.Equal(1, buffer.Length);
	}
}
