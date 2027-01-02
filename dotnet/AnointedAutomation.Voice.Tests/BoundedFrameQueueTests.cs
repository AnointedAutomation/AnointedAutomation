// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{

    public class BoundedFrameQueueTests
    {
        [Fact]
        public void Completed_IgnoresNewFrames()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            queue.Complete();
            Assert.Equal(0, queue.Enqueue(new byte[1]));
            Assert.Equal(0, queue.Count);
            Assert.True(queue.IsCompleted);
        }
        [Fact]
        public void Full_DropsOldest()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            byte[] a = new byte[] { 1 };
            byte[] b = new byte[] { 2 };
            byte[] c = new byte[] { 3 };
            Assert.Equal(0, queue.Enqueue(a));
            Assert.Equal(0, queue.Enqueue(b));
            Assert.Equal(1, queue.Enqueue(c));
            Assert.Equal(1, queue.DroppedCount);
            byte[]? first;
            byte[]? second;
            byte[]? none;
            Assert.True(queue.TryDequeue(out first));
            Assert.True(queue.TryDequeue(out second));
            Assert.False(queue.TryDequeue(out none));
            Assert.Same(b, first);
            Assert.Same(c, second);
        }

        [Fact]
        public void NeverGrowsPastCapacity()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(8);
            for (int i = 0; i < 1000; i++)
            {
                queue.Enqueue(new byte[1]);
            }
            Assert.Equal(8, queue.Count);
            Assert.Equal(992, queue.DroppedCount);
        }

        [Fact]
        public async Task WaitAsync_WakesOnComplete()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            Task wait = queue.WaitAsync(CancellationToken.None);
            queue.Complete();
            await wait.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(queue.IsCompleted);
        }

        [Fact]
        public async Task WaitAsync_WakesOnEnqueue()
        {
            BoundedFrameQueue queue = new BoundedFrameQueue(2);
            Task wait = queue.WaitAsync(CancellationToken.None);
            Assert.False(wait.IsCompleted);
            queue.Enqueue(new byte[1]);
            await wait.WaitAsync(TimeSpan.FromSeconds(5));
            byte[]? frame;
            Assert.True(queue.TryDequeue(out frame));
        }

        [Fact]
        public void ZeroCapacity_FailsFast()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoundedFrameQueue(0));
        }
    }
}

