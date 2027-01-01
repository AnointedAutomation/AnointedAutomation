// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;

/// <summary>
/// Provides native memory allocation and free operations.
/// </summary>
public interface INativeAllocator
{
	/// <summary>
	/// Allocates the specified number of bytes with the given alignment.
	/// </summary>
	/// <param name="byteCount">The number of bytes to allocate; must be at least 1.</param>
	/// <param name="alignment">The alignment requirement; must be a power of two.</param>
	/// <returns>The allocated memory address, or <see cref="IntPtr.Zero"/> when the allocation failed.</returns>
	IntPtr Allocate(nuint byteCount, nuint alignment);

	/// <summary>
	/// Frees previously allocated native memory exactly once.
	/// </summary>
	/// <param name="address">The address of the memory to free; must not be <see cref="IntPtr.Zero"/>.</param>
	void Free(IntPtr address);
}
