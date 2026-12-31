// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// The operation did not finish before the policy's timeout. This is different from caller cancellation, which
    /// surfaces as <see cref="OperationCanceledException"/>.
    /// </summary>
    public sealed class ResilienceTimeoutException : Exception
    {
        private readonly TimeSpan timeout;

        /// <summary>
        /// Creates a timeout exception for the given timeout.
        /// </summary>
        /// <param name="timeout">The timeout that elapsed. Must be greater than zero.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is zero or less.</exception>
        public ResilienceTimeoutException(TimeSpan timeout)
            : this(timeout, "The operation did not complete within the timeout of " + timeout + ".")
        {
        }

        /// <summary>
        /// Creates a timeout exception for the given timeout with its cause.
        /// </summary>
        /// <param name="timeout">The timeout that elapsed. Must be greater than zero.</param>
        /// <param name="innerException">The exception that caused this one.</param>
        /// <exception cref="ArgumentNullException"><paramref name="innerException"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is zero or less.</exception>
        public ResilienceTimeoutException(TimeSpan timeout, Exception innerException)
            : this(timeout, "The operation did not complete within the timeout of " + timeout + ".", innerException)
        {
        }

        /// <summary>
        /// Creates a timeout exception for the given timeout with a message.
        /// </summary>
        /// <param name="timeout">The timeout that elapsed. Must be greater than zero.</param>
        /// <param name="message">The message that describes the error.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="message"/> is null or blank.</exception>
        public ResilienceTimeoutException(TimeSpan timeout, string message)
            : base(ValidateMessage(message))
        {
            ValidateTimeout(timeout);
            this.timeout = timeout;
        }

        /// <summary>
        /// Creates a timeout exception for the given timeout with a message and its cause.
        /// </summary>
        /// <param name="timeout">The timeout that elapsed. Must be greater than zero.</param>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="innerException">The exception that caused this one.</param>
        /// <exception cref="ArgumentNullException"><paramref name="innerException"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="message"/> is null or blank.</exception>
        public ResilienceTimeoutException(TimeSpan timeout, string message, Exception innerException)
            : base(ValidateMessage(message), ValidateInnerException(innerException))
        {
            ValidateTimeout(timeout);
            this.timeout = timeout;
        }

        /// <summary>
        /// Gets the timeout that elapsed.
        /// </summary>
        public TimeSpan Timeout
        {
            get
            {
                return this.timeout;
            }
        }

        private static Exception ValidateInnerException(Exception innerException)
        {
            if (innerException == null)
            {
                throw new ArgumentNullException(
                    nameof(innerException),
                    "The inner exception must not be null.");
            }

            return innerException;
        }

        private static string ValidateMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be null or blank.", nameof(message));
            }

            return message;
        }

        private static void ValidateTimeout(TimeSpan timeout)
        {
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeout),
                    "The timeout must be greater than zero, but it is " + timeout + ".");
            }
        }
    }
}
