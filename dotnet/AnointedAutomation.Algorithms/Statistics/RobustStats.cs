// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Statistics
{
    /// <summary>
    /// Robust statistics that resist the pull of outliers: medians, absolute deviations, and outlier indices.
    /// </summary>
    public static class RobustStats
    {
        /// <summary>
        /// Computes the median absolute deviation of the values: the median of the absolute deviations from the median.
        /// No 1.4826 scaling is applied; callers scale <c>k</c> in <see cref="RobustOutlierIndices"/> to taste.
        /// </summary>
        /// <param name="values">The values to measure. Must not be null or empty.</param>
        /// <returns>The raw median absolute deviation.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="values"/> is empty.</exception>
        /// <example>MAD of [1, 2, 3, 4, 100] is 1: <c>MedianAbsoluteDeviation(new[] { 1.0, 2, 3, 4, 100 })</c> returns 1.</example>
        [Algorithm(
            "median-absolute-deviation",
            "Find values far from the rest without letting the outliers skew the measure.",
            "values (IReadOnlyList<double>)",
            "double",
            "median-absolute-deviation 1 2 3 4 100 => 1")]
        public static double MedianAbsoluteDeviation(IReadOnlyList<double> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            if (values.Count == 0)
            {
                throw new ArgumentException("The values must not be empty.", nameof(values));
            }

            double median = Median(values);
            double[] deviations = new double[values.Count];
            int i;
            for (i = 0; i < values.Count; i++)
            {
                deviations[i] = Math.Abs(values[i] - median);
            }

            return Median(deviations);
        }

        /// <summary>
        /// Returns the indices, in ascending order, of the values whose absolute deviation from the median exceeds
        /// <paramref name="k"/> times the median absolute deviation. When the MAD is zero, a value is an outlier iff its
        /// absolute deviation from the median is greater than zero.
        /// </summary>
        /// <param name="values">The values to scan. Must not be null or empty.</param>
        /// <param name="k">The multiplier. Must not be negative.</param>
        /// <returns>The ascending indices of the outliers.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="values"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is negative.</exception>
        /// <example>Outliers of [1, 2, 3, 4, 100] with k=3 are [4]: <c>RobustOutlierIndices(new[] { 1.0, 2, 3, 4, 100 }, 3)</c> returns [4].</example>
        [Algorithm(
            "robust-outlier-indices",
            "Find values far from the rest without letting the outliers skew the measure.",
            "values (IReadOnlyList<double>), k (double >= 0)",
            "int[]",
            "robust-outlier-indices 1 2 3 4 100 3 => 4")]
        public static int[] RobustOutlierIndices(IReadOnlyList<double> values, double k)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            if (values.Count == 0)
            {
                throw new ArgumentException("The values must not be empty.", nameof(values));
            }
            if (k < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(k), "k must not be negative.");
            }

            double median = Median(values);
            double[] deviations = new double[values.Count];
            int i;
            for (i = 0; i < values.Count; i++)
            {
                deviations[i] = Math.Abs(values[i] - median);
            }

            double mad = Median(deviations);
            int count = 0;
            for (i = 0; i < deviations.Length; i++)
            {
                if (IsOutlier(deviations[i], mad, k))
                {
                    count++;
                }
            }

            int[] result = new int[count];
            int index = 0;
            for (i = 0; i < deviations.Length; i++)
            {
                if (IsOutlier(deviations[i], mad, k))
                {
                    result[index] = i;
                    index++;
                }
            }

            return result;
        }

        private static bool IsOutlier(double deviation, double mad, double k)
        {
            if (mad == 0)
            {
                return deviation > 0;
            }

            return deviation > k * mad;
        }

        private static double Median(IReadOnlyList<double> values)
        {
            double[] copy = new double[values.Count];
            int i;
            for (i = 0; i < values.Count; i++)
            {
                copy[i] = values[i];
            }
            Array.Sort(copy);
            int n = copy.Length;
            if (n % 2 == 1)
            {
                return copy[n / 2];
            }
            return (copy[n / 2 - 1] + copy[n / 2]) / 2.0;
        }
    }
}
