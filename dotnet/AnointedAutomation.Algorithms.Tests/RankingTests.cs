// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Ranking;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the ranking quality algorithms: normalised discounted cumulative gain grades a ranked list
    /// against relevance judgments, and an input with no defined ratio is refused.
    /// </summary>
    public class RankingTests
    {
        /// <summary>
        /// Proves that an all-zero list is refused as an undefined ratio, because the ideal gain is zero.
        /// </summary>
        [Fact]
        public void Ndcg_AllZeroRelevances_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => RankingQuality.Ndcg(new double[] { 0, 0 }, 2, false));
        }

        /// <summary>
        /// Proves that an ascending list [1, 2, 3] at k = 3 scores the hand-checked value 0.7899980042, below one
        /// because the ranking is not the ideal order.
        /// </summary>
        [Fact]
        public void Ndcg_AscendingList_ReturnsKnownValue()
        {
            double result = RankingQuality.Ndcg(new double[] { 1, 2, 3 }, 3, false);
            Assert.Equal(0.7899980042, result, 9);
        }

        /// <summary>
        /// Proves that an empty list is refused as an undefined ratio, the boundary just below the smallest non-empty
        /// list.
        /// </summary>
        [Fact]
        public void Ndcg_EmptyRelevances_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => RankingQuality.Ndcg(Array.Empty<double>(), 1, false));
        }

        /// <summary>
        /// Proves that the exponential gain 2^relevance - 1 discounts [3, 2, 3, 0, 1, 2] over all six ranks to the
        /// hand-checked value 0.9488107486.
        /// </summary>
        [Fact]
        public void Ndcg_ExponentialGainSixRanks_ReturnsKnownValue()
        {
            double result = RankingQuality.Ndcg(new double[] { 3, 2, 3, 0, 1, 2 }, 6, true);
            Assert.Equal(0.9488107486, result, 9);
        }

        /// <summary>
        /// Proves that the ideal order [3, 2, 1] at k = 3 scores exactly one, the upper bound of the ratio.
        /// </summary>
        [Fact]
        public void Ndcg_IdealOrder_ReturnsOne()
        {
            double result = RankingQuality.Ndcg(new double[] { 3, 2, 1 }, 3, false);
            Assert.Equal(1.0, result, 9);
        }

        /// <summary>
        /// Proves that k below one is refused, at k = 0 and below, because no rank exists before the first.
        /// </summary>
        [Fact]
        public void Ndcg_KBelowOne_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RankingQuality.Ndcg(new double[] { 3, 2, 1 }, 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => RankingQuality.Ndcg(new double[] { 3, 2, 1 }, -1, false));
        }

        /// <summary>
        /// Proves that the linear gain discounts [3, 2, 3, 0, 1, 2] over all six ranks to the hand-checked value
        /// 0.9608081943, the oracle sum(gain / log2(rank + 1)) divided by the descending order.
        /// </summary>
        [Fact]
        public void Ndcg_LinearGainSixRanks_ReturnsKnownValue()
        {
            double result = RankingQuality.Ndcg(new double[] { 3, 2, 3, 0, 1, 2 }, 6, false);
            Assert.Equal(0.9608081943, result, 9);
        }

        /// <summary>
        /// Proves that a NaN relevance is refused, because every sum with NaN in it is NaN and no caller can act on it.
        /// </summary>
        [Fact]
        public void Ndcg_NaNRelevance_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RankingQuality.Ndcg(new double[] { 3, double.NaN }, 2, false));
        }

        /// <summary>
        /// Proves that a negative relevance is refused, because a gain below zero is not a relevance judgment.
        /// </summary>
        [Fact]
        public void Ndcg_NegativeRelevance_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RankingQuality.Ndcg(new double[] { 3, -1, 1 }, 3, false));
        }

        /// <summary>
        /// Proves that a null relevance array is refused, because there are no judgments to grade.
        /// </summary>
        [Fact]
        public void Ndcg_NullRelevances_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => RankingQuality.Ndcg(null!, 3, false));
        }

        /// <summary>
        /// Proves that k cuts the list at the third rank: [3, 2, 3, 0, 1, 2] at k = 3 scores 0.9777813616, so the
        /// items after k do not affect the result.
        /// </summary>
        [Fact]
        public void Ndcg_TruncatedAtThreeRanks_ReturnsKnownValue()
        {
            double result = RankingQuality.Ndcg(new double[] { 3, 2, 3, 0, 1, 2 }, 3, false);
            Assert.Equal(0.9777813616, result, 9);
        }
    }
}
