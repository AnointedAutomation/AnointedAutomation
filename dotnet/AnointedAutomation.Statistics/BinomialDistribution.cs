// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Statistics
{
    /// <summary>
    /// The binomial distribution: the probability of a given number of successes in a fixed number of independent
    /// trials with the same success probability. Probabilities use the log-gamma form, so large trial counts do not
    /// overflow factorials.
    /// </summary>
    public sealed class BinomialDistribution
    {
        private readonly double probability;
        private readonly int trials;

        /// <summary>
        /// Creates a binomial distribution and checks its parameters.
        /// </summary>
        /// <param name="trials">The number of trials, 0 or more.</param>
        /// <param name="probability">The success probability, finite in [0, 1].</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The trial count is negative, or the probability is NaN, infinite, below 0 or above 1.
        /// </exception>
        public BinomialDistribution(int trials, double probability)
        {
            if (trials < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(trials),
                    trials,
                    "The trial count must be 0 or more, but it is " + trials + ".");
            }

            if (double.IsNaN(probability) || double.IsInfinity(probability) || probability < 0.0 || probability > 1.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(probability),
                    probability,
                    "The probability must be finite in [0, 1], but it is " + probability + ".");
            }

            this.trials = trials;
            this.probability = probability;
        }

        /// <summary>
        /// Calculates the cumulative distribution function: the probability of at most the given number of successes.
        /// It is 0 below 0 and 1 at or above the trial count.
        /// </summary>
        /// <param name="successes">The upper bound on the number of successes.</param>
        /// <returns>The probability of that many successes or fewer.</returns>
        public double Cdf(int successes)
        {
            if (successes < 0)
            {
                return 0.0;
            }

            if (successes >= trials)
            {
                return 1.0;
            }

            double total = 0.0;
            for (int i = 0; i <= successes; i++)
            {
                total += Pmf(i);
            }

            return total;
        }

        /// <summary>
        /// Calculates the probability mass function at a number of successes. It is 0 outside [0, trials].
        /// </summary>
        /// <param name="successes">The number of successes; any integer, in or out of range.</param>
        /// <returns>The probability of exactly that many successes.</returns>
        public double Pmf(int successes)
        {
            if (successes < 0 || successes > trials)
            {
                return 0.0;
            }

            if (probability <= 0.0)
            {
                if (successes == 0)
                {
                    return 1.0;
                }

                return 0.0;
            }

            if (probability >= 1.0)
            {
                if (successes == trials)
                {
                    return 1.0;
                }

                return 0.0;
            }

            double logChoose = SpecialFunctions.LogGamma(trials + 1.0)
                - SpecialFunctions.LogGamma(successes + 1.0)
                - SpecialFunctions.LogGamma((trials - successes) + 1.0);
            double exponent = logChoose
                + (successes * Math.Log(probability))
                + ((trials - successes) * Math.Log(1.0 - probability));
            return Math.Exp(exponent);
        }
    }
}
