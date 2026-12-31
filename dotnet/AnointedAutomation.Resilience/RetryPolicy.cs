// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// Retries an operation with capped exponential backoff and injectable jitter when the caller classifies a failure
    /// as transient. The caller's cancellation is never retried.
    /// </summary>
    public sealed class RetryPolicy : IResiliencePolicy
    {
        private readonly TimeSpan baseDelay;
        private readonly int maxAttempts;
        private readonly TimeSpan maxDelay;
        private readonly Func<Exception, bool> isTransient;
        private readonly IJitter jitter;
        private readonly TimeProvider timeProvider;

        /// <summary>
        /// Creates a retry policy and checks that its schedule and collaborators are valid.
        /// </summary>
        /// <param name="maxAttempts">How many tries are allowed in total, including the first. At least 1.</param>
        /// <param name="baseDelay">The delay before the first retry. Greater than zero.</param>
        /// <param name="maxDelay">The ceiling for every delay. Not below <paramref name="baseDelay"/>.</param>
        /// <param name="isTransient">Classifies an exception as transient (true) or not (false). Must not be null.</param>
        /// <param name="jitter">Turns each computed delay into the wait to use. Must not be null.</param>
        /// <param name="timeProvider">Supplies time for the retry delays. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="isTransient"/>, <paramref name="jitter"/> or
        /// <paramref name="timeProvider"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is less than 1 or
        /// <paramref name="baseDelay"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxDelay"/> is below <paramref name="baseDelay"/>.</exception>
        public RetryPolicy(
            int maxAttempts,
            TimeSpan baseDelay,
            TimeSpan maxDelay,
            Func<Exception, bool> isTransient,
            IJitter jitter,
            TimeProvider timeProvider)
        {
            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAttempts),
                    "A retry policy needs at least one attempt, but it allows " + maxAttempts + ".");
            }

            if (baseDelay <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(baseDelay),
                    "The base delay must be greater than zero, but it is " + baseDelay + ".");
            }

            if (maxDelay < baseDelay)
            {
                throw new ArgumentException(
                    "The maximum delay must not be below the base delay, but the range is ["
                        + baseDelay + ", " + maxDelay + "].",
                    nameof(maxDelay));
            }

            if (isTransient == null)
            {
                throw new ArgumentNullException(
                    nameof(isTransient),
                    "The transient classifier must not be null.");
            }

            if (jitter == null)
            {
                throw new ArgumentNullException(nameof(jitter), "The jitter must not be null.");
            }

            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider), "The time provider must not be null.");
            }

            this.maxAttempts = maxAttempts;
            this.baseDelay = baseDelay;
            this.maxDelay = maxDelay;
            this.isTransient = isTransient;
            this.jitter = jitter;
            this.timeProvider = timeProvider;
        }

        /// <summary>
        /// Computes the capped exponential delay before a retry without overflow.
        /// </summary>
        /// <param name="retryNumber">The retry number, starting at 1 for the first retry. At least 1.</param>
        /// <param name="baseDelay">The delay before the first retry. Greater than zero.</param>
        /// <param name="maxDelay">The ceiling for every delay. Not below <paramref name="baseDelay"/>.</param>
        /// <returns><c>min(maxDelay, baseDelay * 2^(retryNumber - 1))</c>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="retryNumber"/> is less than 1 or
        /// <paramref name="baseDelay"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxDelay"/> is below <paramref name="baseDelay"/>.</exception>
        public static TimeSpan ComputeDelay(int retryNumber, TimeSpan baseDelay, TimeSpan maxDelay)
        {
            if (retryNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(retryNumber),
                    "The retry number starts at 1, but it is " + retryNumber + ".");
            }

            if (baseDelay <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(baseDelay),
                    "The base delay must be greater than zero, but it is " + baseDelay + ".");
            }

            if (maxDelay < baseDelay)
            {
                throw new ArgumentException(
                    "The maximum delay must not be below the base delay, but the range is ["
                        + baseDelay + ", " + maxDelay + "].",
                    nameof(maxDelay));
            }

            long maxTicks = maxDelay.Ticks;
            long ticks = baseDelay.Ticks;
            for (int step = 1; step < retryNumber; step++)
            {
                if (ticks >= maxTicks)
                {
                    return maxDelay;
                }

                if (ticks > maxTicks / 2)
                {
                    return maxDelay;
                }

                ticks *= 2;
            }

            if (ticks > maxTicks)
            {
                ticks = maxTicks;
            }

            return TimeSpan.FromTicks(ticks);
        }

        /// <summary>
        /// Runs the operation, retrying on classified transient failures up to the attempt limit.
        /// </summary>
        /// <typeparam name="T">The result type of the operation.</typeparam>
        /// <param name="operation">The work to run. Receives the caller's cancellation token.</param>
        /// <param name="cancellationToken">The caller's cancellation token. Cancellation is never retried.</param>
        /// <returns>The result of the first successful attempt.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="operation"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The jitter returned a wait outside [0, delay].</exception>
        /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
        public async Task<T> ExecuteAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken)
        {
            if (operation == null)
            {
                throw new ArgumentNullException(nameof(operation), "The operation must not be null.");
            }

            int attempt = 0;
            while (true)
            {
                attempt++;
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    return await operation(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    if (!this.isTransient(exception))
                    {
                        throw;
                    }

                    LogMessage.Warning(
                        "Retry attempt failed",
                        exception,
                        ("attempt", attempt),
                        ("maxAttempts", this.maxAttempts));

                    if (attempt >= this.maxAttempts)
                    {
                        throw;
                    }

                    await this.WaitBeforeRetryAsync(attempt, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private async Task WaitBeforeRetryAsync(int attempt, CancellationToken cancellationToken)
        {
            TimeSpan delay = ComputeDelay(attempt, this.baseDelay, this.maxDelay);
            TimeSpan jittered = this.jitter.Apply(delay);
            if (jittered < TimeSpan.Zero || jittered > delay)
            {
                throw new InvalidOperationException(
                    "The jitter must return a delay in [0, " + delay + "], but it returned "
                        + jittered + ".");
            }

            await Task.Delay(jittered, this.timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }
}
