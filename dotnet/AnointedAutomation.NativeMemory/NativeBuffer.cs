// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// A buffer of native memory that gives typed, bounds-checked access to <typeparamref name="T"/>.
/// The memory is not zeroed and is freed exactly once.
/// </summary>
/// <typeparam name="T">The unmanaged type stored in the buffer.</typeparam>
public sealed unsafe class NativeBuffer<T> : IDisposable where T : unmanaged
{
	/// <summary>The number of elements in the buffer.</summary>
	private readonly int _length;

	/// <summary>The allocation handle that owns the memory.</summary>
	private readonly NativeAllocationHandle _handle;

	/// <summary>Whether the buffer has been disposed.</summary>
	private int _disposed;

	/// <summary>Initializes a buffer that already owns an allocation.</summary>
	/// <param name="handle">The allocation handle.</param>
	/// <param name="length">The number of elements.</param>
	private NativeBuffer(NativeAllocationHandle handle, int length)
	{
		_handle = handle;
		_length = length;
	}

	/// <summary>Gets the number of elements in the buffer.</summary>
	public int Length => _length;

	/// <summary>
	/// Allocates checked, aligned native memory for <paramref name="length"/> elements through <paramref name="allocator"/>.
	/// </summary>
	/// <param name="allocator">The allocator that provides and frees the memory.</param>
	/// <param name="length">The number of elements; must be at least 1.</param>
	/// <param name="alignment">The alignment in bytes; must be a power of two.</param>
	/// <returns>A buffer that owns the allocation.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="allocator"/> is null.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="length"/> is less than 1, when <paramref name="alignment"/> is not a power of two, or when the byte count overflows.</exception>
	/// <exception cref="NativeAllocationException">Thrown when the allocator returns <see cref="IntPtr.Zero"/>.</exception>
	public static NativeBuffer<T> Allocate(INativeAllocator allocator, int length, int alignment)
	{
		if (allocator == null)
		{
			throw new ArgumentNullException(nameof(allocator));
		}

		if (length < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(length), length, "The length must be at least 1.");
		}

		if (alignment < 1 || (alignment & (alignment - 1)) != 0)
		{
			throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "The alignment must be a positive power of two.");
		}

		int elementSize = Unsafe.SizeOf<T>();
		if (length > int.MaxValue / elementSize)
		{
			throw new ArgumentOutOfRangeException(
				nameof(length),
				length,
				"The byte count " + ((long)length * elementSize) + " of " + length + " elements of " + elementSize + " bytes exceeds int.MaxValue.");
		}

		int byteCount = length * elementSize;
		IntPtr address = allocator.Allocate((nuint)byteCount, (nuint)alignment);
		if (address == IntPtr.Zero)
		{
			throw new NativeAllocationException((nuint)byteCount, (nuint)alignment);
		}

		return new NativeBuffer<T>(new NativeAllocationHandle(allocator, address), length);
	}

	/// <summary>
	/// Borrows the whole buffer as a <see cref="Span{T}"/> that keeps the memory alive until the lease is disposed.
	/// </summary>
	/// <returns>A lease over every element of the buffer.</returns>
	/// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
	public SpanLease<T> BorrowSpan()
	{
		ThrowIfDisposed();
		return new SpanLease<T>(_handle, _length);
	}

	/// <summary>
	/// Releases the allocation. An open lease keeps the memory alive until the last lease ends, and a second dispose does nothing.
	/// </summary>
	public void Dispose()
	{
		if (System.Threading.Interlocked.Exchange(ref _disposed, 1) == 1)
		{
			return;
		}

		_handle.Dispose();
		GC.SuppressFinalize(this);
	}

	/// <summary>Finalizer that disposes the buffer when it becomes unreachable.</summary>
	~NativeBuffer()
	{
		Dispose();
	}

	/// <summary>Reads the element at the specified index.</summary>
	/// <param name="index">The zero-based index of the element to read.</param>
	/// <returns>The element at the specified index.</returns>
	/// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside <c>[0, Length)</c>.</exception>
	public T Read(int index)
	{
		bool added = false;
		_handle.DangerousAddRef(ref added);
		if (!added)
		{
			throw new ObjectDisposedException(nameof(NativeBuffer<T>));
		}

		try
		{
			ThrowIfDisposed();
			ThrowIfOutOfRange(index);
			return Unsafe.Read<T>(ElementAddress(index));
		}
		finally
		{
			_handle.DangerousRelease();
		}
	}

	/// <summary>Writes the specified value to the element at the given index.</summary>
	/// <param name="index">The zero-based index of the element to write.</param>
	/// <param name="value">The value to write.</param>
	/// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside <c>[0, Length)</c>.</exception>
	public void Write(int index, T value)
	{
		bool added = false;
		_handle.DangerousAddRef(ref added);
		if (!added)
		{
			throw new ObjectDisposedException(nameof(NativeBuffer<T>));
		}

		try
		{
			ThrowIfDisposed();
			ThrowIfOutOfRange(index);
			Unsafe.Write(ElementAddress(index), value);
		}
		finally
		{
			_handle.DangerousRelease();
		}
	}

	/// <summary>Returns the address of one element without any overflow in the byte offset.</summary>
	/// <param name="index">The checked element index.</param>
	/// <returns>The address of the element.</returns>
	private T* ElementAddress(int index)
	{
		return (T*)((byte*)_handle.HandleAddress + ((nint)index * Unsafe.SizeOf<T>()));
	}

	/// <summary>Throws when the buffer has been disposed.</summary>
	/// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
	private void ThrowIfDisposed()
	{
		if (System.Threading.Interlocked.CompareExchange(ref _disposed, 0, 0) == 1)
		{
			throw new ObjectDisposedException(nameof(NativeBuffer<T>));
		}
	}

	/// <summary>Throws when the index is outside the buffer.</summary>
	/// <param name="index">The index to check.</param>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside <c>[0, Length)</c>.</exception>
	private void ThrowIfOutOfRange(int index)
	{
		if (index < 0 || index >= _length)
		{
			throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be in [0, " + _length + ").");
		}
	}
}
