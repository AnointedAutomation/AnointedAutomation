// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Statistics
{
    /// <summary>
    /// Measures a detector or gate against ground truth: precision, recall and F1 from the confusion counts.
    /// </summary>
    public static class ConfusionMetrics
    {
        /// <summary>
        /// Returns the harmonic mean of precision and recall: twice the true positives over all predicted and real
        /// positives.
        /// </summary>
        /// <param name="truePositives">The positive cases the detector flagged. Must not be negative.</param>
        /// <param name="falsePositives">The negative cases the detector flagged. Must not be negative.</param>
        /// <param name="falseNegatives">The positive cases the detector missed. Must not be negative.</param>
        /// <returns>The F1 score in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException">Any count is negative.</exception>
        /// <exception cref="ArgumentException">All three counts are zero, so precision and recall are undefined.</exception>
        /// <example>Eight true, two false and eight missed positives: <c>F1(8, 2, 8)</c> returns 0.6153846154.</example>
        [Algorithm(
            "f1",
            "Measure a detector or gate against ground truth: the balance of precision and recall in one score.",
            "truePositives (int >= 0), falsePositives (int >= 0), falseNegatives (int >= 0)",
            "double in [0, 1]",
            "f1 8 2 8 => 0.6153846154")]
        public static double F1(int truePositives, int falsePositives, int falseNegatives)
        {
            RequireNonNegative(truePositives, nameof(truePositives));
            RequireNonNegative(falsePositives, nameof(falsePositives));
            RequireNonNegative(falseNegatives, nameof(falseNegatives));

            long denominator = (2L * truePositives) + falsePositives + falseNegatives;
            if (denominator == 0)
            {
                throw new ArgumentException(
                    "F1 is undefined when there are no true, false or missed positives.",
                    nameof(falseNegatives));
            }

            return (2.0 * truePositives) / denominator;
        }

        /// <summary>
        /// Returns the share of positive calls that were right: true positives divided by all positive calls.
        /// </summary>
        /// <param name="truePositives">The cases the detector flagged that were positive. Must not be negative.</param>
        /// <param name="falsePositives">The cases the detector flagged that were negative. Must not be negative.</param>
        /// <returns>The precision in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="truePositives"/> or
        /// <paramref name="falsePositives"/> is negative.</exception>
        /// <exception cref="ArgumentException">There were no positive calls, so the precision is undefined.</exception>
        /// <example>Eight right and two wrong positive calls: <c>Precision(8, 2)</c> returns 0.8.</example>
        [Algorithm(
            "precision",
            "Measure a detector or gate against ground truth: the share of positive calls that were right.",
            "truePositives (int >= 0), falsePositives (int >= 0)",
            "double in [0, 1]",
            "precision 8 2 => 0.8")]
        public static double Precision(int truePositives, int falsePositives)
        {
            RequireNonNegative(truePositives, nameof(truePositives));
            RequireNonNegative(falsePositives, nameof(falsePositives));

            long calls = (long)truePositives + falsePositives;
            if (calls == 0)
            {
                throw new ArgumentException(
                    "Precision is undefined when there are no positive calls.",
                    nameof(falsePositives));
            }

            return (double)truePositives / calls;
        }

        /// <summary>
        /// Returns the share of real positives that were found: true positives divided by all real positives.
        /// </summary>
        /// <param name="truePositives">The positive cases the detector flagged. Must not be negative.</param>
        /// <param name="falseNegatives">The positive cases the detector missed. Must not be negative.</param>
        /// <returns>The recall in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="truePositives"/> or
        /// <paramref name="falseNegatives"/> is negative.</exception>
        /// <exception cref="ArgumentException">There were no real positives, so the recall is undefined.</exception>
        /// <example>Eight found and eight missed positive cases: <c>Recall(8, 8)</c> returns 0.5.</example>
        [Algorithm(
            "recall",
            "Measure a detector or gate against ground truth: the share of real positives that were found.",
            "truePositives (int >= 0), falseNegatives (int >= 0)",
            "double in [0, 1]",
            "recall 8 8 => 0.5")]
        public static double Recall(int truePositives, int falseNegatives)
        {
            RequireNonNegative(truePositives, nameof(truePositives));
            RequireNonNegative(falseNegatives, nameof(falseNegatives));

            long positives = (long)truePositives + falseNegatives;
            if (positives == 0)
            {
                throw new ArgumentException(
                    "Recall is undefined when there are no real positives.",
                    nameof(falseNegatives));
            }

            return (double)truePositives / positives;
        }

        /// <summary>
        /// Refuses a confusion count below zero, because a count of cases cannot be negative.
        /// </summary>
        /// <param name="value">The count to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
        private static void RequireNonNegative(int value, string parameterName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "The count must be zero or greater, but it is " + value + ".");
            }
        }
    }
}
