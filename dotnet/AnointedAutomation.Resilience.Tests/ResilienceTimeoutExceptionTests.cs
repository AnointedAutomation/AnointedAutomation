// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Resilience.Tests
{
    /// <summary>
    /// Tests for ResilienceTimeoutException: it carries its timeout and refuses invalid arguments.
    /// </summary>
    public class ResilienceTimeoutExceptionTests
    {
        /// <summary>
        /// Proves that a zero or negative timeout is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NonPositiveTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ResilienceTimeoutException(TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ResilienceTimeoutException(TimeSpan.FromMilliseconds(-1), "Timed out."));
        }

        /// <summary>
        /// Proves that a null inner exception is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NullInnerException_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ResilienceTimeoutException(TimeSpan.FromSeconds(1), (Exception)null!));
        }

        /// <summary>
        /// Proves that the exception carries the timeout it was created with and keeps its inner exception.
        /// </summary>
        [Fact]
        public void Ctor_ValidTimeout_CarriesTimeoutAndInnerException()
        {
            InvalidOperationException inner = new InvalidOperationException("Inner failure.");
            ResilienceTimeoutException error = new ResilienceTimeoutException(TimeSpan.FromSeconds(3), inner);

            Assert.Equal(TimeSpan.FromSeconds(3), error.Timeout);
            Assert.Same(inner, error.InnerException);
        }
    }
}
