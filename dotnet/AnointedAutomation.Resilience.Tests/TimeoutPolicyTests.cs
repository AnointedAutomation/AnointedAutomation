// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AnointedAutomation.Resilience.Tests
{
    /// <summary>
    /// Tests that a timeout is distinct from caller cancellation and that the deadline holds even when the operation
    /// ignores its cancellation token.
    /// </summary>
    public class TimeoutPolicyTests
    {
        /// <summary>
        /// Proves that caller cancellation surfaces as OperationCanceledException and not as a timeout.
        /// </summary>
        [Fact]
        public async Task CallerCancel_ThrowsOperationCanceledNotTimeout()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            TaskCompletionSource<int> never = new TaskCompletionSource<int>();
            using CancellationTokenSource source = new CancellationTokenSource();
            TimeoutPolicy policy = new TimeoutPolicy(TimeSpan.FromSeconds(5), clock);
            Task<int> task = policy.ExecuteAsync<int>(token => never.Task, source.Token);

            await source.CancelAsync();
            OperationCanceledException error = await Assert.ThrowsAsync<OperationCanceledException>(
                () => task.WaitAsync(TimeSpan.FromSeconds(5)));

            Assert.IsNotType<ResilienceTimeoutException>(error);
            Assert.Equal(source.Token, error.CancellationToken);
        }

        /// <summary>
        /// Proves that a cooperative operation at its deadline is canceled through its token and the caller sees
        /// ResilienceTimeoutException with the configured timeout.
        /// </summary>
        [Fact]
        public async Task Cooperative_DeadlineReached_ThrowsTimeoutAndTokenCanceled()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            bool tokenCanceled = false;
            TimeoutPolicy policy = new TimeoutPolicy(TimeSpan.FromSeconds(5), clock);
            Task<int> task = policy.ExecuteAsync<int>(
                async token =>
                {
                    using CancellationTokenRegistration registration = token.Register(() => tokenCanceled = true);
                    await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
                    return 1;
                },
                CancellationToken.None);

            Assert.False(task.IsCompleted);
            clock.Advance(TimeSpan.FromSeconds(5));
            ResilienceTimeoutException error = await Assert.ThrowsAsync<ResilienceTimeoutException>(
                () => task.WaitAsync(TimeSpan.FromSeconds(5)));

            Assert.True(tokenCanceled);
            Assert.Equal(TimeSpan.FromSeconds(5), error.Timeout);
        }

        /// <summary>
        /// Proves that a null time provider is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullTimeProvider_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new TimeoutPolicy(TimeSpan.FromSeconds(1), null!));
        }

        /// <summary>
        /// Proves that a zero timeout is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_ZeroTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new TimeoutPolicy(TimeSpan.Zero, new FakeTimeProvider()));
        }

        /// <summary>
        /// Proves that a null operation is refused before the deadline starts.
        /// </summary>
        [Fact]
        public async Task ExecuteAsync_NullOperation_Throws()
        {
            TimeoutPolicy policy = new TimeoutPolicy(TimeSpan.FromSeconds(1), new FakeTimeProvider());

            await Assert.ThrowsAsync<ArgumentNullException>(
                () => policy.ExecuteAsync<int>(null!, CancellationToken.None));
        }

        /// <summary>
        /// Proves that the policy returns at the deadline even when the operation never completes and ignores its
        /// token.
        /// </summary>
        [Fact]
        public async Task Uncooperative_ReturnsAtDeadline()
        {
            FakeTimeProvider clock = new FakeTimeProvider();
            TaskCompletionSource<int> never = new TaskCompletionSource<int>();
            TimeoutPolicy policy = new TimeoutPolicy(TimeSpan.FromSeconds(5), clock);
            Task<int> task = policy.ExecuteAsync<int>(token => never.Task, CancellationToken.None);

            Assert.False(task.IsCompleted);
            clock.Advance(TimeSpan.FromSeconds(5));
            ResilienceTimeoutException error = await Assert.ThrowsAsync<ResilienceTimeoutException>(
                () => task.WaitAsync(TimeSpan.FromSeconds(5)));

            Assert.Equal(TimeSpan.FromSeconds(5), error.Timeout);
            Assert.False(never.Task.IsCompleted);
        }
    }
}
