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

    public class TokenBucketTests
    {
        [Fact]
        public void Burst_ThenRefusesUntilRefill()
        {
            long t = 0;
            TokenBucket bucket = new TokenBucket(50, 5, t);
            for (int i = 0; i < 5; i++)
            {
                Assert.True(bucket.TryTake(1, t));
            }
            Assert.False(bucket.TryTake(1, t));
            t += Stopwatch.Frequency / 5;
            Assert.True(bucket.TryTake(5, t));
            Assert.False(bucket.TryTake(1, t));
        }

        [Fact]
        public void ByteBudget_LimitsOversizeTraffic()
        {
            TokenBucket bytes = new TokenBucket(16000, 16000, 0);
            Assert.True(bytes.TryTake(1279, 0));
            int accepted = 1;
            for (int i = 0; i < 100; i++)
            {
                if (bytes.TryTake(1279, 0))
                {
                    accepted++;
                }
            }
            Assert.Equal(12, accepted);
        }

        [Fact]
        public void InvalidRate_FailsFast()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TokenBucket(0, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TokenBucket(1, 0, 0));
        }

        [Fact]
        public void NeverExceedsBurst()
        {
            TokenBucket bucket = new TokenBucket(1000, 10, 0);
            Assert.False(bucket.TryTake(11, Stopwatch.Frequency * 100));
            Assert.True(bucket.TryTake(10, Stopwatch.Frequency * 100));
        }
    }
}

