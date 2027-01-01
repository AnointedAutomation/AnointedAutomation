// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Statistics
{
    /// <summary>
    /// Descriptive statistics over a span of finite observations: mean, median, sample and population variance and
    /// standard deviation. Mean and variance use Welford's one-pass algorithm, so a large offset with a small
    /// variance does not lose precision.
    /// </summary>
    public static class Descriptive
    {
        /// <summary>
        /// Calculates the arithmetic mean of the observations.
        /// </summary>
        /// <param name="values">One or more finite observations.</param>
        /// <returns>The mean.</returns>
        /// <exception cref="ArgumentException">The span is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double Mean(ReadOnlySpan<double> values)
        {
            Validate(values);
            double mean = 0.0;
            for (int i = 0; i < values.Length; i++)
            {
                mean += (values[i] - mean) / (i + 1);
            }

            return mean;
        }

        /// <summary>
        /// Calculates the median of the observations. The input order does not matter; a copy is sorted, O(n log n).
        /// An even count averages the two middle values as <c>a + (b - a) / 2</c>.
        /// </summary>
        /// <param name="values">One or more finite observations.</param>
        /// <returns>The median.</returns>
        /// <exception cref="ArgumentException">The span is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double Median(ReadOnlySpan<double> values)
        {
            Validate(values);
            double[] sorted = values.ToArray();
            Array.Sort(sorted);
            int middle = sorted.Length / 2;
            if ((sorted.Length & 1) == 1)
            {
                return sorted[middle];
            }

            double lower = sorted[middle - 1];
            double upper = sorted[middle];
            return lower + ((upper - lower) / 2.0);
        }

        /// <summary>
        /// Calculates the population standard deviation (square root of the population variance). One observation has
        /// standard deviation 0.
        /// </summary>
        /// <param name="values">One or more finite observations.</param>
        /// <returns>The population standard deviation.</returns>
        /// <exception cref="ArgumentException">The span is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double PopulationStandardDeviation(ReadOnlySpan<double> values)
        {
            return Math.Sqrt(PopulationVariance(values));
        }

        /// <summary>
        /// Calculates the population variance (divisor n) of the observations. One observation has variance 0.
        /// </summary>
        /// <param name="values">One or more finite observations.</param>
        /// <returns>The population variance.</returns>
        /// <exception cref="ArgumentException">The span is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double PopulationVariance(ReadOnlySpan<double> values)
        {
            Validate(values);
            double mean = 0.0;
            double sumOfSquares = 0.0;
            for (int i = 0; i < values.Length; i++)
            {
                double delta = values[i] - mean;
                mean += delta / (i + 1);
                sumOfSquares += delta * (values[i] - mean);
            }

            return sumOfSquares / values.Length;
        }

        /// <summary>
        /// Calculates the sample standard deviation (square root of the sample variance).
        /// </summary>
        /// <param name="values">Two or more finite observations.</param>
        /// <returns>The sample standard deviation.</returns>
        /// <exception cref="ArgumentException">The span is empty or holds one value.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double SampleStandardDeviation(ReadOnlySpan<double> values)
        {
            return Math.Sqrt(SampleVariance(values));
        }

        /// <summary>
        /// Calculates the sample variance (divisor n - 1) of the observations.
        /// </summary>
        /// <param name="values">Two or more finite observations.</param>
        /// <returns>The sample variance.</returns>
        /// <exception cref="ArgumentException">The span is empty or holds one value.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        public static double SampleVariance(ReadOnlySpan<double> values)
        {
            Validate(values);
            if (values.Length < 2)
            {
                throw new ArgumentException(
                    "The sample variance needs at least two observations, but the count is " + values.Length + ".",
                    nameof(values));
            }

            double mean = 0.0;
            double sumOfSquares = 0.0;
            for (int i = 0; i < values.Length; i++)
            {
                double delta = values[i] - mean;
                mean += delta / (i + 1);
                sumOfSquares += delta * (values[i] - mean);
            }

            return sumOfSquares / (values.Length - 1);
        }

        /// <summary>
        /// Checks that the span holds at least one observation and that every observation is finite.
        /// </summary>
        /// <param name="values">The observations to check.</param>
        /// <exception cref="ArgumentException">The span is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An observation is NaN or infinite.</exception>
        private static void Validate(ReadOnlySpan<double> values)
        {
            if (values.Length == 0)
            {
                throw new ArgumentException("At least one observation is needed, but the count is 0.", nameof(values));
            }

            for (int i = 0; i < values.Length; i++)
            {
                if (double.IsNaN(values[i]) || double.IsInfinity(values[i]))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(values),
                        values[i],
                        "The observation at index " + i + " must be finite, but it is " + values[i] + ".");
                }
            }
        }
    }
}
