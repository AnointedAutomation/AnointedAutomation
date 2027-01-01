// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Ranking
{
    /// <summary>
    /// Ranking quality: grade a ranked list against relevance judgments.
    /// </summary>
    public static class RankingQuality
    {
        /// <summary>
        /// Grades a ranked list of relevance judgments with normalised discounted cumulative gain at k: each gain is
        /// divided by log2(rank + 1), and the sum is divided by the same sum of the judgments sorted descending.
        /// </summary>
        /// <param name="relevancesInRankedOrder">The relevance of each item in the order the ranking put it. May not be null.</param>
        /// <param name="k">How many of the first items to grade. Must be one or greater.</param>
        /// <param name="exponentialGain">True to use gain 2^relevance - 1, false to use the relevance itself.</param>
        /// <returns>The normalised discounted cumulative gain in [0, 1], 1 when the ranking is already the ideal order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="relevancesInRankedOrder"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is less than one, or a relevance is negative, NaN or infinite.</exception>
        /// <exception cref="ArgumentException">Every relevance is zero, so the ideal gain is zero and the ratio is undefined.</exception>
        /// <example>[3, 2, 1], k = 3, linear: <c>RankingQuality.Ndcg</c> returns 1.</example>
        [Algorithm(
            "ndcg",
            "Grade a ranked list against relevance judgments: normalised discounted cumulative gain at k.",
            "relevancesInRankedOrder (double[]), k (int >= 1), exponentialGain (bool)",
            "double in [0, 1], 1 when the ranking is the ideal order",
            "ndcg [3,2,1] 3 false => 1",
            inProcessOnly = true)]
        public static double Ndcg(double[] relevancesInRankedOrder, int k, bool exponentialGain)
        {
            if (relevancesInRankedOrder == null)
            {
                throw new ArgumentNullException(nameof(relevancesInRankedOrder));
            }

            if (k < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(k),
                    "The k must be one or greater, but it is " + k + ".");
            }

            for (int i = 0; i < relevancesInRankedOrder.Length; i++)
            {
                double relevance = relevancesInRankedOrder[i];
                if (double.IsNaN(relevance) || double.IsInfinity(relevance) || relevance < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(relevancesInRankedOrder),
                        "Every relevance must be a finite number of zero or greater, but index " + i + " is " + relevance + ".");
                }
            }

            double[] ideal = (double[])relevancesInRankedOrder.Clone();
            Array.Sort(ideal);
            Array.Reverse(ideal);
            double idealGain = DiscountedCumulativeGain(ideal, k, exponentialGain);
            if (idealGain == 0)
            {
                throw new ArgumentException(
                    "The ideal gain is zero, so the normalised ratio is undefined.",
                    nameof(relevancesInRankedOrder));
            }

            double actualGain = DiscountedCumulativeGain(relevancesInRankedOrder, k, exponentialGain);
            return actualGain / idealGain;
        }

        /// <summary>
        /// Sums the discounted gain of the first <paramref name="k"/> relevances, dividing each gain by log2(rank + 1).
        /// </summary>
        /// <param name="relevances">The relevances in rank order.</param>
        /// <param name="k">How many of the first relevances to sum. Must be one or greater.</param>
        /// <param name="exponentialGain">True to use gain 2^relevance - 1, false to use the relevance itself.</param>
        /// <returns>The discounted cumulative gain at k.</returns>
        private static double DiscountedCumulativeGain(double[] relevances, int k, bool exponentialGain)
        {
            int limit = Math.Min(k, relevances.Length);
            double total = 0;
            for (int i = 0; i < limit; i++)
            {
                total += Gain(relevances[i], exponentialGain) / Math.Log2(i + 2);
            }

            return total;
        }

        /// <summary>
        /// Converts one relevance into its gain, either 2^relevance - 1 or the relevance itself.
        /// </summary>
        /// <param name="relevance">The relevance of one item, zero or greater.</param>
        /// <param name="exponentialGain">True to use 2^relevance - 1, false to use the relevance itself.</param>
        /// <returns>The gain of the relevance.</returns>
        private static double Gain(double relevance, bool exponentialGain)
        {
            if (exponentialGain)
            {
                return Math.Pow(2, relevance) - 1;
            }

            return relevance;
        }
    }
}
