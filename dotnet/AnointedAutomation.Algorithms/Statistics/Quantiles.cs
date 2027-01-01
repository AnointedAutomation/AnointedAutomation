// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Statistics
{
    /// <summary>
    /// Percentiles and quantiles over a sample: the value below which a given fraction of the samples fall, such as p95 latency.
    /// </summary>
    public static class Quantiles
    {
        /// <summary>
        /// Returns the value below which fraction <paramref name="p"/> of the samples fall, using linear interpolation
        /// between the two closest ranks (Hyndman-Fan type 7, the same as Excel PERCENTILE.INC). The input array is not
        /// modified.
        /// </summary>
        /// <param name="values">The samples. Must not be null or empty, and no value may be NaN.</param>
        /// <param name="p">The fraction in [0, 1], where 0 gives the minimum and 1 gives the maximum.</param>
        /// <returns>The percentile value.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="values"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="p"/> is outside [0, 1] or is NaN, or a sample is NaN.</exception>
        /// <example>The 95th percentile of 1,2,3,4: <c>Percentile(new double[] { 1, 2, 3, 4 }, 0.95)</c> returns 3.85.</example>
        [Algorithm(
            "percentile",
            "The value below which a fraction of samples fall: p95 latency, P93 move size.",
            "values (double[]), p (double in [0, 1])",
            "double",
            "percentile [1,2,3,4] 0.95 => 3.85")]
        public static double Percentile(double[] values, double p)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (values.Length == 0)
            {
                throw new ArgumentException("The values must not be empty.", nameof(values));
            }

            if (double.IsNaN(p) || p < 0 || p > 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(p),
                    "The fraction must be between 0 and 1, but it is " + p + ".");
            }

            double[] sorted = new double[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                double value = values[i];
                if (double.IsNaN(value))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(values),
                        "The value at index " + i + " must be a number, but it is NaN.");
                }

                sorted[i] = value;
            }

            Array.Sort(sorted);
            if (sorted.Length == 1)
            {
                return sorted[0];
            }

            double position = (sorted.Length - 1) * p;
            int lowerIndex = (int)Math.Floor(position);
            int upperIndex = (int)Math.Ceiling(position);
            if (lowerIndex == upperIndex)
            {
                return sorted[lowerIndex];
            }

            double fraction = position - lowerIndex;
            return sorted[lowerIndex] + (fraction * (sorted[upperIndex] - sorted[lowerIndex]));
        }
    }
}
