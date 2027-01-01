// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Statistics
{
    /// <summary>
    /// The normal (Gaussian) distribution with a finite mean and a finite positive standard deviation. The cumulative
    /// function uses the complementary error function from Cody's approximation, so the tails keep about 1e-16
    /// relative accuracy.
    /// </summary>
    public sealed class NormalDistribution
    {
        private const double SquareRootOfTwoPi = 2.506628274631000502415765284811;

        private readonly double mean;
        private readonly double standardDeviation;

        /// <summary>
        /// Creates a normal distribution and checks its parameters.
        /// </summary>
        /// <param name="mean">The mean, finite.</param>
        /// <param name="standardDeviation">The standard deviation, finite and greater than 0.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The mean is NaN or infinite, or the standard deviation is NaN, infinite, zero or negative.
        /// </exception>
        public NormalDistribution(double mean, double standardDeviation)
        {
            if (double.IsNaN(mean) || double.IsInfinity(mean))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(mean),
                    mean,
                    "The mean must be finite, but it is " + mean + ".");
            }

            if (double.IsNaN(standardDeviation) || double.IsInfinity(standardDeviation) || standardDeviation <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(standardDeviation),
                    standardDeviation,
                    "The standard deviation must be finite and greater than 0, but it is " + standardDeviation + ".");
            }

            this.mean = mean;
            this.standardDeviation = standardDeviation;
        }

        /// <summary>
        /// Calculates the cumulative distribution function at a value: the probability of an outcome at or below x.
        /// </summary>
        /// <param name="x">A finite value.</param>
        /// <returns>The cumulative probability at x.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN or infinite.</exception>
        public double Cdf(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x),
                    x,
                    "The value must be finite, but it is " + x + ".");
            }

            double z = (x - mean) / standardDeviation;
            return 0.5 * SpecialFunctions.Erfc(-z / Math.Sqrt(2.0));
        }

        /// <summary>
        /// Calculates the probability density function at a value.
        /// </summary>
        /// <param name="x">A finite value.</param>
        /// <returns>The probability density at x.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN or infinite.</exception>
        public double Pdf(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x),
                    x,
                    "The value must be finite, but it is " + x + ".");
            }

            double z = (x - mean) / standardDeviation;
            return Math.Exp(-0.5 * z * z) / (standardDeviation * SquareRootOfTwoPi);
        }
    }
}
