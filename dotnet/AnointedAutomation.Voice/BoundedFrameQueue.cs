// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Fixed-capacity ring of outbound frames for one listener: many producers (speakers), one consumer (the write loop).
    /// When full, the OLDEST frame is dropped so a slow listener never grows a buffer and never delays anyone else.
    /// The ring is allocated once; enqueue and dequeue do not allocate.
    /// </summary>
    public sealed class BoundedFrameQueue
    {
        private readonly byte[]?[] _items;
        private readonly System.Threading.Lock _lock = new System.Threading.Lock();
        private readonly SemaphoreSlim _signal = new SemaphoreSlim(0, 1);
        private bool _completed;
        private int _count;
        private long _dropped;
        private int _head;
        private bool _signaled;

        /// <summary>Creates a queue holding at most capacity frames.</summary>
        public BoundedFrameQueue(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Queue capacity must be at least 1.");
            }
            _items = new byte[capacity][];
        }

        /// <summary>Maximum frames held.</summary>
        public int Capacity
        {
            get { return _items.Length; }
        }

        /// <summary>Frames currently held.</summary>
        public int Count
        {
            get { lock (_lock) { return _count; } }
        }

        /// <summary>Frames dropped because the queue was full.</summary>
        public long DroppedCount
        {
            get { return Interlocked.Read(ref _dropped); }
        }

        /// <summary>True after <see cref="Complete"/>.</summary>
        public bool IsCompleted
        {
            get { lock (_lock) { return _completed; } }
        }

        /// <summary>Stops accepting frames and wakes the consumer. Frames already queued can still be drained.</summary>
        public void Complete()
        {
            bool release = false;
            lock (_lock)
            {
                if (_completed)
                {
                    return;
                }
                _completed = true;
                if (!_signaled)
                {
                    _signaled = true;
                    release = true;
                }
            }
            if (release)
            {
                _signal.Release();
            }
        }

        /// <summary>
        /// Adds a frame. Returns the number of frames dropped to make room (0 or 1). A completed queue ignores the frame.
        /// </summary>
        public int Enqueue(byte[] frame)
        {
            int dropped = 0;
            bool release = false;
            lock (_lock)
            {
                if (_completed)
                {
                    return 0;
                }
                if (_count == _items.Length)
                {
                    _items[_head] = null;
                    _head = (_head + 1) % _items.Length;
                    _count--;
                    dropped = 1;
                }
                _items[(_head + _count) % _items.Length] = frame;
                _count++;
                if (!_signaled)
                {
                    _signaled = true;
                    release = true;
                }
            }
            if (dropped > 0)
            {
                Interlocked.Increment(ref _dropped);
            }
            if (release)
            {
                _signal.Release();
            }
            return dropped;
        }

        /// <summary>Takes the oldest frame, or returns false when empty.</summary>
        public bool TryDequeue([NotNullWhen(true)] out byte[]? frame)
        {
            lock (_lock)
            {
                if (_count == 0)
                {
                    frame = null;
                    return false;
                }
                frame = _items[_head];
                if (frame == null)
                {
                    throw new InvalidOperationException("The frame ring holds a null slot below its count.");
                }
                _items[_head] = null;
                _head = (_head + 1) % _items.Length;
                _count--;
                return true;
            }
        }

        /// <summary>
        /// Waits until a frame may be available or the queue completed. Wakeups can be spurious: the consumer drains
        /// with <see cref="TryDequeue"/> after every wait and checks <see cref="IsCompleted"/> when empty.
        /// </summary>
        public async Task WaitAsync(CancellationToken cancellationToken)
        {
            await _signal.WaitAsync(cancellationToken).ConfigureAwait(false);
            lock (_lock)
            {
                _signaled = false;
            }
        }
    }
}
