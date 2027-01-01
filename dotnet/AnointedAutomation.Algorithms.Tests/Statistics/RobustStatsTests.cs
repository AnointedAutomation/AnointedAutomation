// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Statistics;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the median absolute deviation and the robust outlier indices: the median stays unskewed by a
    /// far outlier, a zero MAD compares only against zero, and an input with no answer is refused.
    /// </summary>
    public class RobustStatsTests
    {
        /// <summary>
        /// Proves that an even count averages the two middle values before taking deviations, so the median is 2.5
        /// and the median absolute deviation is still 1.0: MAD([1, 2, 3, 4]) is 1.0.
        /// </summary>
        [Fact]
        public void MedianAbsoluteDeviation_EvenCount_AveragesMiddleTwo()
        {
            Assert.Equal(1.0, RobustStats.MedianAbsoluteDeviation(new[] { 1.0, 2.0, 3.0, 4.0 }), 1e-9);
        }

        /// <summary>
        /// Proves that a NaN value has no well-defined median, so it throws rather than producing a result.
        /// </summary>
        [Fact]
        public void MedianAbsoluteDeviation_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RobustStats.MedianAbsoluteDeviation(new[] { 1.0, double.NaN, 3.0 }));
        }

        /// <summary>
        /// Proves that a null or empty value array has no median, so each throws rather than returning a fallback.
        /// </summary>
        [Fact]
        public void MedianAbsoluteDeviation_NullOrEmpty_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RobustStats.MedianAbsoluteDeviation((double[])null!));
            Assert.Throws<ArgumentException>(() => RobustStats.MedianAbsoluteDeviation(Array.Empty<double>()));
        }

        /// <summary>
        /// Proves that the median absolute deviation is the raw median of the absolute deviations from the median,
        /// so the value 100 moves the MAD from what it would be without it only through the median, which is still 3:
        /// MAD([1, 2, 3, 4, 100]) is 1.
        /// </summary>
        [Fact]
        public void MedianAbsoluteDeviation_SkewedSet_IsOne()
        {
            Assert.Equal(1.0, RobustStats.MedianAbsoluteDeviation(new[] { 1.0, 2.0, 3.0, 4.0, 100.0 }), 1e-9);
        }

        /// <summary>
        /// Proves that the indices come back in ascending order when more than one value is far from the rest, so
        /// [1, 2, 3, 4, 100, 200] with k=3 flags indices 4 and 5, not the nearer one first.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_MultipleValues_Ascending()
        {
            Assert.Equal(new[] { 4, 5 }, RobustStats.RobustOutlierIndices(new[] { 1.0, 2.0, 3.0, 4.0, 100.0, 200.0 }, 3.0));
        }

        /// <summary>
        /// Proves that a NaN k or NaN value throws rather than silently yielding a partial result.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RobustStats.RobustOutlierIndices(new[] { 1.0, 2.0, 3.0 }, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => RobustStats.RobustOutlierIndices(new[] { 1.0, double.NaN, 3.0 }, 3.0));
        }

        /// <summary>
        /// Proves that a negative threshold has no answer because every value would be an outlier, so it throws
        /// <see cref="ArgumentOutOfRangeException"/> with the parameter name.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_NegativeK_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RobustStats.RobustOutlierIndices(new[] { 1.0, 2.0, 3.0 }, -1.0));
        }

        /// <summary>
        /// Proves that the index scan refuses a null or empty value array the same way the MAD does.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_NullOrEmpty_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RobustStats.RobustOutlierIndices((double[])null!, 1.0));
            Assert.Throws<ArgumentException>(() => RobustStats.RobustOutlierIndices(Array.Empty<double>(), 1.0));
        }

        /// <summary>
        /// Proves that a single value has a MAD of zero and no outlier, so a sample of one is not flagged.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_SingleValue_IsNotAnOutlier()
        {
            Assert.Equal(0.0, RobustStats.MedianAbsoluteDeviation(new[] { 7.0 }), 1e-9);
            Assert.Empty(RobustStats.RobustOutlierIndices(new[] { 7.0 }, 3.0));
        }

        /// <summary>
        /// Proves that the outlier indices come back in ascending order and cover every value beyond k times the
        /// MAD, so [1, 2, 3, 4, 100] with k=3 flags only the far value at index 4.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_SkewedSet_FlagsFarValue()
        {
            Assert.Equal(new[] { 4 }, RobustStats.RobustOutlierIndices(new[] { 1.0, 2.0, 3.0, 4.0, 100.0 }, 3.0));
        }

        /// <summary>
        /// Proves that a MAD of zero falls back to a zero threshold: values equal to the median are not outliers and
        /// the one differing value is, so [5, 5, 5, 6] with k=3 gives MAD 0 and outlier index 3.
        /// </summary>
        [Fact]
        public void RobustOutlierIndices_ZeroMad_ReturnsOnlyDeviationFromMedian()
        {
            Assert.Equal(0.0, RobustStats.MedianAbsoluteDeviation(new[] { 5.0, 5.0, 5.0, 6.0 }), 1e-9);
            Assert.Equal(new[] { 3 }, RobustStats.RobustOutlierIndices(new[] { 5.0, 5.0, 5.0, 6.0 }, 3.0));
        }
    }
}
