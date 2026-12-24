// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Caching;
using Xunit;

namespace AnointedAutomation.Caching.Tests
{
    /// <summary>
    /// Unit tests for <see cref="CacheEntryOptions"/>: invalid expiration values are refused at construction.
    /// </summary>
    public class CacheEntryOptionsTests
    {
        /// <summary>
        /// Proves that a negative sliding expiration is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_NegativeSliding_Throws()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => new CacheEntryOptions(null, TimeSpan.FromSeconds(-1)));
            Assert.Equal("slidingExpiration", ex.ParamName);
        }

        /// <summary>
        /// Proves that a zero absolute expiration is refused at construction.
        /// </summary>
        [Fact]
        public void Ctor_ZeroAbsolute_Throws()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => new CacheEntryOptions(TimeSpan.Zero, null));
            Assert.Equal("absoluteExpirationRelativeToNow", ex.ParamName);
        }
    }
}
