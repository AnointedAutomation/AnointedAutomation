// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Caching;
using Xunit;

namespace AnointedAutomation.Caching.Tests
{
    /// <summary>
    /// Unit tests for <see cref="LruEvictionPolicy{TKey}"/>: selecting a victim from an empty policy is refused.
    /// </summary>
    public class LruEvictionPolicyTests
    {
        /// <summary>
        /// Proves that SelectVictim on an empty policy throws InvalidOperationException instead of returning a default.
        /// </summary>
        [Fact]
        public void SelectVictim_Empty_Throws()
        {
            LruEvictionPolicy<string> policy = new LruEvictionPolicy<string>();
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => policy.SelectVictim());
            Assert.Contains("empty", ex.Message, StringComparison.Ordinal);
        }
    }
}
