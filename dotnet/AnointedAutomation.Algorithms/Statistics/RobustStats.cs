// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms;

namespace AnointedAutomation.Algorithms.Statistics
{
    /// <summary>
    /// Robust statistics.
    /// </summary>
    public static class RobustStats
    {
        /// <summary>MAD.</summary>
        [Algorithm(
            "median-absolute-deviation",
            "Find values far from the rest without letting the outliers skew the measure.",
            "values (IReadOnlyList<double>)",
            "double",
            "median-absolute-deviation [1,2,3,4,100] => 1")]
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
            int i;
            for (i = 0; i < values.Count; i++)
            {
                InputGuard.NotNaN(values[i], nameof(values));
            }

            double[] deviations = DeviationsFromMedian(values);
            return Median(deviations);
        }

        /// <summary>MAD.</summary>
        [Algorithm(
            "robust-outlier-indices",
            "Find values far from the rest without letting the outliers skew the measure.",
            "values (IReadOnlyList<double>), k (double >= 0)",
            "int[]",
            "robust-outlier-indices [1,2,3,4,100] 3 => 4")]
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
            InputGuard.NotNaN(k, nameof(k));
            int i;
            for (i = 0; i < values.Count; i++)
            {
                InputGuard.NotNaN(values[i], nameof(values));
            }
            if (k < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(k), "k must not be negative.");
            }

            double[] deviations = DeviationsFromMedian(values);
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

        private static double[] DeviationsFromMedian(IReadOnlyList<double> values)
        {
            double median = Median(values);
            double[] deviations = new double[values.Count];
            int i;
            for (i = 0; i < values.Count; i++)
            {
                deviations[i] = Math.Abs(values[i] - median);
            }
            return deviations;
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
