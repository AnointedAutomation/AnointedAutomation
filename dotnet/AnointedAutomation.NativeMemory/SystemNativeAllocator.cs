// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// The process-wide allocator that uses the system's aligned native memory functions.
/// </summary>
public sealed unsafe class SystemNativeAllocator : INativeAllocator
{
	/// <summary>The singleton instance.</summary>
	public static readonly SystemNativeAllocator Instance = new();

	/// <summary>Private constructor to enforce the singleton pattern.</summary>
	private SystemNativeAllocator()
	{
	}

	/// <inheritdoc />
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="byteCount"/> is 0 or <paramref name="alignment"/> is not a power of two.</exception>
	/// <exception cref="OutOfMemoryException">Thrown when the operating system cannot provide the memory.</exception>
	public IntPtr Allocate(nuint byteCount, nuint alignment)
	{
		if (byteCount == 0)
		{
			throw new ArgumentOutOfRangeException(nameof(byteCount), byteCount, "The byte count must be at least 1.");
		}

		return (IntPtr)NativeMemory.AlignedAlloc(byteCount, alignment);
	}

	/// <inheritdoc />
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="address"/> is <see cref="IntPtr.Zero"/>.</exception>
	public void Free(IntPtr address)
	{
		if (address == IntPtr.Zero)
		{
			throw new ArgumentOutOfRangeException(nameof(address), address, "The address to free must not be zero.");
		}

		NativeMemory.AlignedFree((void*)address);
	}
}
