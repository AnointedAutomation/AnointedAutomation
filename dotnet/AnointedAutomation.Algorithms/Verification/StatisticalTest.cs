// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;

namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// The hypothesis test a data-based finding rests on (Neyman and Pearson): the null hypothesis, the significance
    /// level and the observed p-value.
    /// </summary>
    public sealed class StatisticalTest
    {
        /// <summary>
        /// Creates the test and checks it.
        /// </summary>
        /// <param name="nullHypothesis">The null hypothesis in plain words. Required.</param>
        /// <param name="alpha">The significance level, in (0, 1). Also the false discovery rate when several
        /// statistical findings are tested in one run.</param>
        /// <param name="pValue">The observed p-value, in [0, 1].</param>
        /// <exception cref="ArgumentException"><paramref name="nullHypothesis"/> is null or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="alpha"/> or <paramref name="pValue"/> is out of
        /// range.</exception>
        public StatisticalTest(string nullHypothesis, double alpha, double pValue)
        {
            if (string.IsNullOrWhiteSpace(nullHypothesis))
            {
                throw new ArgumentException("A statistical finding must state its null hypothesis.", nameof(nullHypothesis));
            }

            if (!(alpha > 0.0 && alpha < 1.0))
            {
                throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha must be in (0, 1), but it is " + alpha + ".");
            }

            if (!(pValue >= 0.0 && pValue <= 1.0))
            {
                throw new ArgumentOutOfRangeException(nameof(pValue), "The p-value must be in [0, 1], but it is " + pValue + ".");
            }

            NullHypothesis = nullHypothesis;
            this.alpha = alpha;
            this.pValue = pValue;
        }

        /// <summary>Gets the significance level.</summary>
        public double alpha { get; }

        /// <summary>Gets the null hypothesis.</summary>
        public string NullHypothesis { get; }

        /// <summary>Gets the observed p-value.</summary>
        public double pValue { get; }
    }
}
