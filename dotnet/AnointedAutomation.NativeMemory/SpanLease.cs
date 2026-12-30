// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;

/// <summary>
/// A borrowed <see cref="Span{T}"/> over a <see cref="NativeBuffer{T}"/> that keeps the memory alive until it is disposed.
/// A copied lease releases the memory when its own <see cref="Dispose"/> runs, so copy a lease only while you know this.
/// </summary>
/// <typeparam name="T">The unmanaged type stored in the buffer.</typeparam>
public unsafe ref struct SpanLease<T> where T : unmanaged
{
	/// <summary>The handle that keeps the allocation alive.</summary>
	private readonly NativeAllocationHandle _handle;

	/// <summary>Whether this lease already released the handle.</summary>
	private bool _released;

	/// <summary>The borrowed elements.</summary>
	private Span<T> _span;

	/// <summary>Initializes a lease and adds one reference that keeps the memory alive.</summary>
	/// <param name="handle">The handle of the buffer.</param>
	/// <param name="length">The number of elements.</param>
	/// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
	internal SpanLease(NativeAllocationHandle handle, int length)
	{
		_released = false;
		_span = default;
		_handle = handle;
		bool added = false;
		handle.DangerousAddRef(ref added);
		if (!added)
		{
			throw new ObjectDisposedException(nameof(NativeBuffer<T>));
		}

		_span = new Span<T>((void*)handle.HandleAddress, length);
	}

	/// <summary>Gets the borrowed elements.</summary>
	/// <exception cref="ObjectDisposedException">Thrown when the lease has been disposed.</exception>
	public Span<T> Span
	{
		get
		{
			if (_released)
			{
				throw new ObjectDisposedException(nameof(SpanLease<T>));
			}

			return _span;
		}
	}

	/// <summary>Ends the lease and releases its reference exactly once; a second call does nothing.</summary>
	public void Dispose()
	{
		if (_released)
		{
			return;
		}

		_released = true;
		_span = default;
		_handle.DangerousRelease();
	}
}
