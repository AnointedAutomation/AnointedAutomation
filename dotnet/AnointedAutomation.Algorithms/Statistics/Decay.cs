// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Statistics
{
    /// <summary>
    /// Half-life decay over event lists: each value counts by how much of its half-life has passed, so recent events
    /// count more and older events fade.
    /// </summary>
    public static class Decay
    {
        /// <summary>
        /// Sums the values scaled by their half-life fraction: the sum of
        /// <c>values[i] * 0.5^(ages[i] / halfLife)</c> over all i, where an event with age zero counts fully.
        /// </summary>
        /// <param name="values">The value of each event, in order. Must not be null.</param>
        /// <param name="ages">The age of each event, in order; an age below zero is refused.</param>
        /// <param name="halfLife">The half-life of the decay. Must be greater than zero and finite.</param>
        /// <returns>The weighted sum, or 0 for two empty arrays.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="ages"/> is null.</exception>
        /// <exception cref="ArgumentException">The value and age arrays have different lengths.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="halfLife"/> is not greater than zero and
        /// finite, an age is NaN or below zero, or a value is NaN.</exception>
        [Algorithm(
            "half-life-weighted-sum",
            "Recent events count more; the weight of each event is its half-life fraction, so older events fade.",
            "values (double[]), ages (double[] same length; age >= 0), halfLife (double > 0 and finite)",
            "double, the sum of values[i] * 0.5^(ages[i] / halfLife)",
            "HalfLifeWeightedSum([10], [0], 7) => 10",
            inProcessOnly = true)]
        public static double HalfLifeWeightedSum(double[] values, double[] ages, double halfLife)
        {
            ValidateInput(values, ages, halfLife);

            double sum = 0;
            for (int i = 0; i < values.Length; i++)
            {
                double weight = Math.Pow(0.5, ages[i] / halfLife);
                sum += values[i] * weight;
            }

            return sum;
        }

        /// <summary>
        /// Refuses the inputs that have no answer: a null array, arrays of different lengths, a half-life that is
        /// not greater than zero and finite, an age that is NaN or below zero, or a value that is NaN.
        /// </summary>
        /// <param name="values">The values to check.</param>
        /// <param name="ages">The ages to check.</param>
        /// <param name="halfLife">The half-life to check.</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="ages"/> is null.</exception>
        /// <exception cref="ArgumentException">The value and age arrays have different lengths.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="halfLife"/> is not greater than zero and
        /// finite, an age is NaN or below zero, or a value is NaN.</exception>
        private static void ValidateInput(double[] values, double[] ages, double halfLife)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (ages == null)
            {
                throw new ArgumentNullException(nameof(ages));
            }

            if (values.Length != ages.Length)
            {
                throw new ArgumentException(
                    "The value and age arrays must be the same length, but values has " + values.Length
                    + " values and ages has " + ages.Length + " values.",
                    nameof(ages));
            }

            if (!(halfLife > 0) || double.IsInfinity(halfLife))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(halfLife),
                    "The half-life must be greater than zero and finite, but it is " + halfLife + ".");
            }

for (int i = 0; i < ages.Length; i++)
    {
        // Check for NaN in ages using InputGuard
        InputGuard.NotNaN(ages[i], nameof(ages));
        // Check for negative ages
        if (ages[i] < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ages),
                "The age at index " + i + " must not be NaN or below zero, but it is " + ages[i] + ".");
        }
        // Check for infinite ages
        if (double.IsInfinity(ages[i]))
        {
            throw new ArgumentOutOfRangeException(
                nameof(ages),
                "The age at index " + i + " must be finite, but it is infinite.");
        }

        // Check for NaN in values using InputGuard
        InputGuard.NotNaN(values[i], nameof(values));
        // Check for infinite values
        if (double.IsInfinity(values[i]))
        {
            throw new ArgumentOutOfRangeException(
                nameof(values),
                "The value at index " + i + " must be finite, but it is infinite.");
        }
    }
        }
    }
}
