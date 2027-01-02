// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Statistics;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for precision, recall and F1: each score divides the right calls by the calls that matter, returns
    /// one for a perfect detector, and refuses a count below zero or a denominator of zero instead of returning NaN.
    /// </summary>
    public class ConfusionMetricsTests
    {
        private const string FalseNegatives = "falseNegatives";
        private const string FalsePositives = "falsePositives";
        private const string TruePositives = "truePositives";
        /// <summary>
        /// Proves that the largest possible counts still give the right ratio, because the denominator is summed in a
        /// long and cannot overflow the int parameters.
        /// </summary>
        [Fact]
        public void AllMetrics_LargestCounts_NoOverflow()
        {
            AssertClose(0.5, ConfusionMetrics.Precision(int.MaxValue, int.MaxValue));
            AssertClose(0.5, ConfusionMetrics.Recall(int.MaxValue, int.MaxValue));
            AssertClose(0.5, ConfusionMetrics.F1(int.MaxValue, int.MaxValue, int.MaxValue));
        }

        /// <summary>
        /// Proves that a detector that found nothing scores zero rather than throwing when there are still real
        /// positives (the zero numerator boundary), while a nonzero denominator keeps the ratio defined.
        /// </summary>
        [Fact]
        public void AllMetrics_NoTruePositives_ReturnZero()
        {
            AssertClose(0.0, ConfusionMetrics.Precision(0, 5));
            AssertClose(0.0, ConfusionMetrics.Recall(0, 5));
            AssertClose(0.0, ConfusionMetrics.F1(0, 5, 5));
        }

        /// <summary>
        /// Proves that a perfect detector with no errors scores one on every metric, the upper bound of their range.
        /// </summary>
        [Fact]
        public void AllMetrics_PerfectDetector_ReturnOne()
        {
            AssertClose(1.0, ConfusionMetrics.Precision(10, 0));
            AssertClose(1.0, ConfusionMetrics.Recall(10, 0));
            AssertClose(1.0, ConfusionMetrics.F1(10, 0, 0));
        }

        /// <summary>
        /// Proves that F1 with all counts zero throws ArgumentException, because zero over zero is undefined and no
        /// default value may stand in for it.
        /// </summary>
        [Fact]
        public void F1_AllCountsZero_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ConfusionMetrics.F1(0, 0, 0));

            Assert.Equal(FalseNegatives, error.ParamName);
        }

        /// <summary>
        /// Proves that a negative confusion count is refused by F1 with the offending parameter name, because a count
        /// of cases cannot be negative.
        /// </summary>
        [Fact]
        public void F1_NegativeCount_ThrowsArgumentOutOfRange()
        {
            ArgumentOutOfRangeException truePositives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.F1(-1, 0, 0));
            ArgumentOutOfRangeException falsePositives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.F1(0, -1, 0));
            ArgumentOutOfRangeException falseNegatives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.F1(0, 0, -1));

            Assert.Equal(TruePositives, truePositives.ParamName);
            Assert.Equal(FalsePositives, falsePositives.ParamName);
            Assert.Equal(FalseNegatives, falseNegatives.ParamName);
        }

        /// <summary>
        /// Proves that F1 is twice the true positives over all predicted and real positives, the harmonic mean of
        /// precision and recall for the worked case (8, 2, 8).
        /// </summary>
        [Fact]
        public void F1_WorkedCase_ReturnsBalancedHarmonicMean()
        {
            AssertClose(0.6153846154, ConfusionMetrics.F1(8, 2, 8));
        }

        /// <summary>
        /// Proves that precision is true positives over all positive calls and recall is true positives over all real
        /// positives, the definitions of the two ratios for the worked case (8, 2, 8).
        /// </summary>
        [Fact]
        public void PrecisionAndRecall_WorkedCase_ReturnDefinedRatios()
        {
            AssertClose(0.8, ConfusionMetrics.Precision(8, 2));
            AssertClose(0.5, ConfusionMetrics.Recall(8, 8));
        }

        /// <summary>
        /// Proves that a negative confusion count is refused by precision with the offending parameter name, because
        /// a count of cases cannot be negative.
        /// </summary>
        [Fact]
        public void Precision_NegativeCount_ThrowsArgumentOutOfRange()
        {
            ArgumentOutOfRangeException truePositives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.Precision(-1, 0));
            ArgumentOutOfRangeException falsePositives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.Precision(0, -1));

            Assert.Equal(TruePositives, truePositives.ParamName);
            Assert.Equal(FalsePositives, falsePositives.ParamName);
        }

        /// <summary>
        /// Proves that precision with no positive calls throws ArgumentException, because zero over zero is undefined
        /// and no default value may stand in for it.
        /// </summary>
        [Fact]
        public void Precision_ZeroPositiveCalls_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ConfusionMetrics.Precision(0, 0));

            Assert.Equal(FalsePositives, error.ParamName);
        }

        /// <summary>
        /// Proves that a negative confusion count is refused by recall with the offending parameter name, because a
        /// count of cases cannot be negative.
        /// </summary>
        [Fact]
        public void Recall_NegativeCount_ThrowsArgumentOutOfRange()
        {
            ArgumentOutOfRangeException truePositives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.Recall(-1, 0));
            ArgumentOutOfRangeException falseNegatives = Assert.Throws<ArgumentOutOfRangeException>(
                () => ConfusionMetrics.Recall(0, -1));

            Assert.Equal(TruePositives, truePositives.ParamName);
            Assert.Equal(FalseNegatives, falseNegatives.ParamName);
        }

        /// <summary>
        /// Proves that recall with no real positives throws ArgumentException, because zero over zero is undefined and
        /// no default value may stand in for it.
        /// </summary>
        [Fact]
        public void Recall_ZeroRealPositives_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ConfusionMetrics.Recall(0, 0));

            Assert.Equal(FalseNegatives, error.ParamName);
        }

        private static void AssertClose(double expected, double actual)
        {
            Assert.True(
                Math.Abs(expected - actual) <= 1e-9,
                "Expected " + expected + " but got " + actual + ".");
        }
    }
}
