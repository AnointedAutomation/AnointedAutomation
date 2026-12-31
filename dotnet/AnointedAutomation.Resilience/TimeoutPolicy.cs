// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// Stops waiting for an operation at a fixed deadline and reports <see cref="ResilienceTimeoutException"/>. Caller
    /// cancellation stays distinct as <see cref="OperationCanceledException"/>.
    /// </summary>
    public sealed class TimeoutPolicy : IResiliencePolicy
    {
        private readonly TimeSpan timeout;
        private readonly TimeProvider timeProvider;

        /// <summary>
        /// Creates a timeout policy.
        /// </summary>
        /// <param name="timeout">The deadline. Greater than zero.</param>
        /// <param name="timeProvider">Supplies time for the deadline. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is zero or less.</exception>
        public TimeoutPolicy(TimeSpan timeout, TimeProvider timeProvider)
        {
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeout),
                    "The timeout must be greater than zero, but it is " + timeout + ".");
            }

            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider), "The time provider must not be null.");
            }

            this.timeout = timeout;
            this.timeProvider = timeProvider;
        }

        /// <summary>
        /// Runs the operation with a token linked to the caller's token and to the deadline, and returns at the deadline
        /// even when the operation ignores the token.
        /// </summary>
        /// <typeparam name="T">The result type of the operation.</typeparam>
        /// <param name="operation">The work to run. Receives the linked cancellation token.</param>
        /// <param name="cancellationToken">The caller's cancellation token.</param>
        /// <returns>The result of the operation.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="operation"/> is null.</exception>
        /// <exception cref="ResilienceTimeoutException">The deadline was reached before the operation finished.</exception>
        /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
        public async Task<T> ExecuteAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken)
        {
            if (operation == null)
            {
                throw new ArgumentNullException(nameof(operation), "The operation must not be null.");
            }

            using CancellationTokenSource timeoutSource = new CancellationTokenSource(this.timeout, this.timeProvider);
            using CancellationTokenSource linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                timeoutSource.Token);

            try
            {
                return await operation(linkedSource.Token)
                    .WaitAsync(this.timeout, this.timeProvider, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(
                    "The operation was canceled by the caller.",
                    exception,
                    cancellationToken);
            }
            catch (OperationCanceledException exception) when (timeoutSource.IsCancellationRequested)
            {
                LogMessage.Warning(
                    "Operation timed out",
                    exception,
                    ("timeoutMs", this.timeout.TotalMilliseconds));
                throw new ResilienceTimeoutException(this.timeout, exception);
            }
            catch (TimeoutException exception)
            {
                LogMessage.Warning(
                    "Operation timed out",
                    exception,
                    ("timeoutMs", this.timeout.TotalMilliseconds));
                throw new ResilienceTimeoutException(this.timeout, exception);
            }
        }
    }
}
