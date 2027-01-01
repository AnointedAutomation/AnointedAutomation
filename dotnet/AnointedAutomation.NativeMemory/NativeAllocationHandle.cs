// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// A safe handle that owns one native memory allocation and frees it exactly once.
/// The finalizer of <see cref="SafeHandle"/> is the cleanup fallback when the caller never disposes.
/// </summary>
internal sealed class NativeAllocationHandle : SafeHandle
{
	/// <summary>The allocator used to free the memory.</summary>
	private readonly INativeAllocator _allocator;

	/// <summary>
	/// Initializes a new instance of the <see cref="NativeAllocationHandle"/> class.
	/// </summary>
	/// <param name="allocator">The allocator used to free the memory.</param>
	/// <param name="address">The address of the allocated memory; must not be <see cref="IntPtr.Zero"/>.</param>
	internal NativeAllocationHandle(INativeAllocator allocator, IntPtr address)
		: base(IntPtr.Zero, true)
	{
		_allocator = allocator;
		SetHandle(address);
	}

	/// <inheritdoc />
	public override bool IsInvalid => handle == IntPtr.Zero;

	/// <summary>Gets the address of the allocation while the handle holds it alive.</summary>
	internal IntPtr HandleAddress => handle;

	/// <inheritdoc />
	protected override bool ReleaseHandle()
	{
		_allocator.Free(handle);
		return true;
	}
}
