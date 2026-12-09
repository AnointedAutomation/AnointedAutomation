// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Allocates the pinned arrays that hold key material, plaintext and intermediate secrets. In debug builds every
    /// allocation is recorded by the internal SecretTrace so tests can prove the buffers are zeroed before they are
    /// released.
    /// </summary>
    internal static class SecretBuffer
    {
        internal static byte[] Allocate(int length)
        {
            byte[] buffer = GC.AllocateUninitializedArray<byte>(length, pinned: true);
#if DEBUG
            SecretTrace.Register(buffer);
#endif
            return buffer;
        }
    }

#if DEBUG
    /// <summary>
    /// The debug-only record of pinned secret buffers. Tests take a snapshot after an operation and assert every
    /// buffer allocated by it is zero.
    /// </summary>
    internal static class SecretTrace
    {
        private static readonly object Gate = new object();
        private static readonly List<Entry> Buffers = new List<Entry>();

        internal static void Register(byte[] buffer)
        {
            lock (Gate)
            {
                Buffers.Add(new Entry(new WeakReference<byte[]>(buffer), Environment.CurrentManagedThreadId));
            }
        }

        internal static byte[][] Snapshot()
        {
            int threadId = Environment.CurrentManagedThreadId;
            lock (Gate)
            {
                List<byte[]> alive = new List<byte[]>(Buffers.Count);
                foreach (Entry entry in Buffers)
                {
                    if (entry.ThreadId == threadId && entry.Reference.TryGetTarget(out byte[]? buffer) && buffer != null)
                    {
                        alive.Add(buffer);
                    }
                }

                return alive.ToArray();
            }
        }

        internal static void Clear()
        {
            lock (Gate)
            {
                Buffers.Clear();
            }
        }

        private sealed class Entry
        {
            internal Entry(WeakReference<byte[]> reference, int threadId)
            {
                Reference = reference;
                ThreadId = threadId;
            }

            internal WeakReference<byte[]> Reference { get; }

            internal int ThreadId { get; }
        }
    }
#endif
}
