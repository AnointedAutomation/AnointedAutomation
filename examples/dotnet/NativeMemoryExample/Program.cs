// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace NativeMemoryExample;

using System;
using AnointedAutomation.NativeMemory;
using AnointedAutomation.Ownership;

/// <summary>
/// A small consumer that allocates, writes, reads and releases a native buffer through ownership, without raw pointers.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs the example and returns zero on success.
    /// </summary>
    /// <returns>Zero on success.</returns>
    private static int Main()
    {
        Owner<NativeBuffer<int>> owner = Owner<NativeBuffer<int>>.Create(
            () => NativeBuffer<int>.Allocate(SystemNativeAllocator.Instance, 16, 8),
            buffer => buffer.Dispose());

        using (WriteLease<NativeBuffer<int>> writeLease = owner.BorrowWrite())
        {
            NativeBuffer<int> buffer = writeLease.Value;
            for (int i = 0; i < 16; i++)
            {
                buffer.Write(i, i + 1);
            }
        }

        int sum = 0;
        using (ReadLease<NativeBufferView<int>> first = owner.BorrowRead(buffer => buffer.View))
        {
            for (int i = 0; i < 8; i++)
            {
                sum += first.Value.Read(i);
            }
        }

        using (ReadLease<NativeBufferView<int>> second = owner.BorrowRead(buffer => buffer.View))
        {
            for (int i = 8; i < 16; i++)
            {
                sum += second.Value.Read(i);
            }
        }

        Owner<NativeBuffer<int>> moved = owner.Move();
        Release(moved);

        if (sum != 136)
        {
            Console.WriteLine("Unexpected sum: " + sum);
            return 1;
        }

        Console.WriteLine("Sum: " + sum);
        return 0;
    }

    /// <summary>
    /// Takes ownership of the moved owner and releases it.
    /// </summary>
    /// <param name="owner">The owned buffer to release.</param>
    private static void Release(Owner<NativeBuffer<int>> owner)
    {
        owner.Dispose();
    }
}

// Jesus is King ✝️