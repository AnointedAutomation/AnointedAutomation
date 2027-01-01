// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AnointedAutomation.Resilience.Tests
{
    /// <summary>
    /// Tests for retry classification, exact attempt counts, capped exponential backoff, injectable jitter and
    /// constructor validation.
    /// </summary>
    public class RetryPolicyTests
    {
        /// <summary>
        /// Proves that caller cancellation is not retried and does not invoke the operation when the token is already
        /// canceled.
        /// </summary>
        [Fact]
        public async Task CallerCanceled_NotRetried()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            int calls = 0;
            using CancellationTokenSource source = new CancellationTokenSource();
            await source.CancelAsync();
            RetryPolicy policy = new RetryPolicy(
                3,
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(100),
                exception => true,
                new NoJitter(),
                clock);

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => policy.ExecuteAsync<int>(
                    token =>
                    {
                        calls++;
                        return Task.FromResult(1);
                    },
                    source.Token));

            Assert.Equal(0, calls);
        }

        /// <summary>
        /// Proves that the delay doubles from the base delay and stops at the ceiling.
        /// </summary>
        [Theory]
        [InlineData(1, 100)]
        [InlineData(2, 200)]
        [InlineData(3, 400)]
        [InlineData(4, 800)]
        [InlineData(5, 1000)]
        [InlineData(6, 1000)]
        public void ComputeDelay_Doubles_CappedAtMax(int retryNumber, double expectedMilliseconds)
        {
            TimeSpan delay = RetryPolicy.ComputeDelay(
                retryNumber,
                TimeSpan.FromMilliseconds(100),
                TimeSpan.FromSeconds(1));

            Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), delay);
        }

        /// <summary>
        /// Proves that a large retry number stops at the ceiling without Ticks overflow.
        /// </summary>
        [Fact]
        public void ComputeDelay_Retry64_NoOverflow()
        {
            TimeSpan delay = RetryPolicy.ComputeDelay(
                64,
                TimeSpan.FromMilliseconds(100),
                TimeSpan.FromSeconds(1));

            Assert.Equal(TimeSpan.FromSeconds(1), delay);
        }

        /// <summary>
        /// Proves that a maximum delay below the base delay is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_MaxBelowBase_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new RetryPolicy(
                    2,
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromMilliseconds(100),
                    exception => true,
                    new NoJitter(),
                    new FakeTimeProvider()));
        }

        /// <summary>
        /// Proves that zero attempts is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_ZeroAttempts_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryPolicy(
                    0,
                    TimeSpan.FromMilliseconds(100),
                    TimeSpan.FromSeconds(1),
                    exception => true,
                    new NoJitter(),
                    new FakeTimeProvider()));
        }

        /// <summary>
        /// Proves that the policy waits exactly the jitter result before the next attempt, driven by the fake clock.
        /// </summary>
        [Fact]
        public async Task Delay_UsesJitterResult()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            DateTimeOffset start = clock.GetUtcNow();
            int calls = 0;
            RetryPolicy policy = new RetryPolicy(
                2,
                TimeSpan.FromMilliseconds(100),
                TimeSpan.FromSeconds(1),
                exception => true,
                new HalfJitter(),
                clock);

            Task<int> task = policy.ExecuteAsync<int>(
                token =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        throw new InvalidOperationException("Transient failure.");
                    }

                    return Task.FromResult(7);
                },
                CancellationToken.None);

            Assert.Equal(1, calls);
            Assert.False(task.IsCompleted);
            clock.Advance(TimeSpan.FromMilliseconds(49));
            Assert.False(task.IsCompleted);

            clock.Advance(TimeSpan.FromMilliseconds(1));
            int result = await task.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(7, result);
            Assert.Equal(2, calls);
            Assert.Equal(TimeSpan.FromMilliseconds(50), clock.GetUtcNow() - start);
        }

        /// <summary>
        /// Proves that a null operation is refused before any attempt runs.
        /// </summary>
        [Fact]
        public async Task ExecuteAsync_NullOperation_Throws()
        {
            RetryPolicy policy = new RetryPolicy(
                2,
                TimeSpan.FromMilliseconds(100),
                TimeSpan.FromSeconds(1),
                exception => true,
                new NoJitter(),
                new FakeTimeProvider());

            await Assert.ThrowsAsync<ArgumentNullException>(
                () => policy.ExecuteAsync<int>(null!, CancellationToken.None));
        }

        /// <summary>
        /// Proves that the policy stops at maxAttempts, makes exactly that many calls, and rethrows the last exception
        /// instance unchanged.
        /// </summary>
        [Fact]
        public async Task Exhausted_RethrowsLastException_ExactAttempts()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            int calls = 0;
            InvalidOperationException? lastException = null;
            RetryPolicy policy = new RetryPolicy(
                4,
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(100),
                exception => true,
                new NoJitter(),
                clock);
            Task<int> task = policy.ExecuteAsync<int>(
                token =>
                {
                    calls++;
                    lastException = new InvalidOperationException("Transient failure " + calls + ".");
                    throw lastException;
                },
                CancellationToken.None);

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CompleteWithClockAsync(task, clock));

            Assert.Equal(4, calls);
            Assert.Same(lastException, error);
        }

        /// <summary>
        /// Proves that a jitter result outside [0, delay] is refused with InvalidOperationException.
        /// </summary>
        [Fact]
        public async Task Jitter_ReturnsAboveDelay_Throws()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            int calls = 0;
            RetryPolicy policy = new RetryPolicy(
                2,
                TimeSpan.FromMilliseconds(100),
                TimeSpan.FromSeconds(1),
                exception => true,
                new AboveDelayJitter(),
                clock);

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => policy.ExecuteAsync<int>(
                    token =>
                    {
                        calls++;
                        throw new InvalidOperationException("Transient failure.");
                    },
                    CancellationToken.None));

            Assert.Equal(1, calls);
            Assert.Contains("jitter", error.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a failure the caller classifies as not transient is thrown at once without a retry.
        /// </summary>
        [Fact]
        public async Task NonTransient_NoRetry()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            int calls = 0;
            RetryPolicy policy = new RetryPolicy(
                3,
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(100),
                exception => false,
                new NoJitter(),
                clock);

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => policy.ExecuteAsync<int>(
                    token =>
                    {
                        calls++;
                        throw new InvalidOperationException("Permanent failure.");
                    },
                    CancellationToken.None));

            Assert.Equal(1, calls);
            Assert.Equal("Permanent failure.", error.Message);
        }

        /// <summary>
        /// Proves that a transient failure is retried until the operation succeeds and that all three attempts run.
        /// </summary>
        [Fact]
        public async Task TransientThenSuccess_ThreeAttempts()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            int calls = 0;
            RetryPolicy policy = new RetryPolicy(
                3,
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(100),
                exception => true,
                new NoJitter(),
                clock);
            Task<int> task = policy.ExecuteAsync<int>(
                token =>
                {
                    calls++;
                    if (calls < 3)
                    {
                        throw new InvalidOperationException("Transient failure " + calls + ".");
                    }

                    return Task.FromResult(42);
                },
                CancellationToken.None);

            int result = await CompleteWithClockAsync(task, clock);

            Assert.Equal(42, result);
            Assert.Equal(3, calls);
        }

        private static async Task<T> CompleteWithClockAsync<T>(Task<T> task, FakeTimeProvider clock)
        {
            for (int attempt = 0; attempt < 100 && !task.IsCompleted; attempt++)
            {
                clock.Advance(TimeSpan.FromDays(1));
                await Task.Yield();
            }

            return await task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        private sealed class AboveDelayJitter : IJitter
        {
            public TimeSpan Apply(TimeSpan delay)
            {
                return TimeSpan.FromTicks(delay.Ticks + 1);
            }
        }

        private sealed class HalfJitter : IJitter
        {
            public TimeSpan Apply(TimeSpan delay)
            {
                return TimeSpan.FromTicks(delay.Ticks / 2);
            }
        }
    }
}
