// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Tests;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// A fake <see cref="INativeAllocator"/> for tests. It records every allocate and free call, can be told to
/// return <see cref="IntPtr.Zero"/> to simulate allocation failure, and backs real memory with
/// <see cref="NativeMemory.AlignedAlloc"/> so reads and writes touch valid memory.
/// </summary>
public sealed class FakeNativeAllocator : INativeAllocator
{
	/// <summary>Whether <see cref="Allocate"/> returns <see cref="IntPtr.Zero"/>.</summary>
	private readonly bool _failAllocation;

	/// <summary>The number of allocate calls.</summary>
	private int _allocateCallCount;

	/// <summary>The number of free calls.</summary>
	private int _freeCallCount;

	/// <summary>The last allocate call, or null when none happened.</summary>
	private AllocateRecord? _lastAllocate;

	/// <summary>The last free call, or null when none happened.</summary>
	private FreeRecord? _lastFree;

	/// <summary>Initializes a new instance of the <see cref="FakeNativeAllocator"/> class.</summary>
	/// <param name="failAllocation">When true, <see cref="Allocate"/> returns <see cref="IntPtr.Zero"/>.</param>
	public FakeNativeAllocator(bool failAllocation = false)
	{
		_failAllocation = failAllocation;
	}

	/// <summary>Gets the number of times <see cref="Allocate"/> was called.</summary>
	public int AllocateCallCount => _allocateCallCount;

	/// <summary>Gets the number of times <see cref="Free"/> was called.</summary>
	public int FreeCallCount => _freeCallCount;

	/// <summary>Gets the byte count, alignment and address of the last allocate call.</summary>
	/// <exception cref="InvalidOperationException">Thrown when no allocate call happened.</exception>
	public AllocateRecord LastAllocate => _lastAllocate ?? throw new InvalidOperationException("No allocate call was recorded.");

	/// <summary>Gets the address of the last free call.</summary>
	/// <exception cref="InvalidOperationException">Thrown when no free call happened.</exception>
	public FreeRecord LastFree => _lastFree ?? throw new InvalidOperationException("No free call was recorded.");

	/// <inheritdoc />
	public unsafe IntPtr Allocate(nuint byteCount, nuint alignment)
	{
		_allocateCallCount++;
		if (_failAllocation)
		{
			_lastAllocate = new AllocateRecord(byteCount, alignment, IntPtr.Zero);
			return IntPtr.Zero;
		}

		IntPtr address = (IntPtr)NativeMemory.AlignedAlloc(byteCount, alignment);
		_lastAllocate = new AllocateRecord(byteCount, alignment, address);
		return address;
	}

	/// <inheritdoc />
	public unsafe void Free(IntPtr address)
	{
		_freeCallCount++;
		_lastFree = new FreeRecord(address);
		NativeMemory.AlignedFree((void*)address);
	}

	/// <summary>One recorded allocate call.</summary>
	/// <param name="ByteCount">The requested byte count.</param>
	/// <param name="Alignment">The requested alignment.</param>
	/// <param name="Address">The returned address.</param>
	public sealed record AllocateRecord(nuint ByteCount, nuint Alignment, IntPtr Address);

	/// <summary>One recorded free call.</summary>
	/// <param name="Address">The freed address.</param>
	public sealed record FreeRecord(IntPtr Address);
}
