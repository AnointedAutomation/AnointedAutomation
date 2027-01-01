// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;
using AnointedAutomation.Ownership;

/// <summary>
/// An immutable view over a <see cref="NativeBuffer{T}"/> that exposes only element reads. The view carries no write
/// surface, so a read lease that projects to it cannot mutate the buffer.
/// </summary>
/// <typeparam name="T">The unmanaged type stored in the buffer.</typeparam>
[ImmutableView]
public readonly struct NativeBufferView<T> where T : unmanaged
{
    /// <summary>The buffer this view reads from.</summary>
    private readonly NativeBuffer<T> _buffer;

    /// <summary>Initializes a view over the specified buffer.</summary>
    /// <param name="buffer">The buffer to view. Must not be null.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="buffer"/> is null.</exception>
    public NativeBufferView(NativeBuffer<T> buffer)
    {
        if (buffer == null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        _buffer = buffer;
    }

    /// <summary>Gets the number of elements in the viewed buffer.</summary>
    public int Length => _buffer.Length;

    /// <summary>Reads the element at the specified index.</summary>
    /// <param name="index">The zero-based index of the element to read.</param>
    /// <returns>The element at the specified index.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when the buffer has been disposed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside [0, Length).</exception>
    public T Read(int index)
    {
        return _buffer.Read(index);
    }
}

// Jesus is King ✝️