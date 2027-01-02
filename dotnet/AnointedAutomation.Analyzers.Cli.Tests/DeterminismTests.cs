// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the determinism rules: the run count must be in the 3 to 10 window, and a seeded shuffle keeps
    /// every item in the same multiset.
    /// </summary>
    public class DeterminismTests
    {
        /// <summary>
        /// Proves a run count of 11 fails the window, so the gate needs at most 10 runs.
        /// </summary>
        [Fact]
        public void IsValidRunCount_AboveTheMaximum_Fails()
        {
            Assert.False(Determinism.IsValidRunCount(11));
        }

        /// <summary>
        /// Proves a run count at either edge of the window passes.
        /// </summary>
        [Theory]
        [InlineData(3)]
        [InlineData(10)]
        public void IsValidRunCount_AtTheEdges(int count)
        {
            Assert.True(Determinism.IsValidRunCount(count));
        }

        /// <summary>
        /// Proves a run count of 2 fails the window, so the gate needs at least 3 runs.
        /// </summary>
        [Fact]
        public void IsValidRunCount_BelowTheMinimum_Fails()
        {
            Assert.False(Determinism.IsValidRunCount(2));
        }

        /// <summary>
        /// Proves a shuffle keeps every item, so no test is lost or duplicated.
        /// </summary>
        [Fact]
        public void Shuffle_KeepsEveryItem()
        {
            List<string> items = new List<string> { "a", "b", "c", "d", "e" };
            string[] shuffled = Determinism.Shuffle(items, 7);

            Assert.Equal(new[] { "a", "b", "c", "d", "e" }.OrderBy(x => x), shuffled.OrderBy(x => x));
        }

        /// <summary>
        /// Proves a negative seed fails with a clear error.
        /// </summary>
        [Fact]
        public void Shuffle_NegativeSeed_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Determinism.Shuffle<string>(new string[] { "a" }, -1));
        }

        /// <summary>
        /// Proves a null item list fails with a clear error instead of a sweep of the whole repository.
        /// </summary>
        [Fact]
        public void Shuffle_NullItems_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Determinism.Shuffle<string>(null!, 1));
        }

        /// <summary>
        /// Proves the same seed gives the same order, so a run is reproducible.
        /// </summary>
        [Fact]
        public void Shuffle_SameSeed_GivesTheSameOrder()
        {
            List<string> items = new List<string> { "a", "b", "c", "d", "e" };
            string[] first = Determinism.Shuffle(items, 7);
            string[] second = Determinism.Shuffle(items, 7);

            for (int index = 0; index < first.Length; index++)
            {
                Assert.Equal(first[index], second[index]);
            }
        }
    }
}