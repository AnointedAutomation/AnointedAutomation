// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// One field's part of a candidate's score: its weight, whether it was missing, its similarity and its weighted
    /// contribution to the final score.
    /// </summary>
    public sealed class FieldContribution
    {
        /// <summary>
        /// Creates a field contribution and checks that missing fields carry no similarity or weighted contribution.
        /// </summary>
        /// <param name="fieldName">The field name.</param>
        /// <param name="weight">The finite weight greater than 0 of the field.</param>
        /// <param name="missing">True when the field value was null on either side.</param>
        /// <param name="similarity">The similarity in [0, 1], or null when <paramref name="missing"/> is true.</param>
        /// <param name="weightedContribution">The weighted part of the score, or null when <paramref name="missing"/> is true.</param>
        /// <exception cref="ArgumentNullException"><paramref name="fieldName"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="fieldName"/> is empty or white space, or the missing flag disagrees with the values.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="weight"/>, <paramref name="similarity"/> or <paramref name="weightedContribution"/> is out of range.</exception>
        public FieldContribution(
            string fieldName,
            double weight,
            bool missing,
            double? similarity,
            double? weightedContribution)
        {
            ValidateFieldName(fieldName);
            ValidateWeight(weight);
            ValidateValues(fieldName, missing, similarity, weightedContribution);

            FieldName = fieldName;
            Weight = weight;
            Missing = missing;
            Similarity = similarity;
            WeightedContribution = weightedContribution;
        }

        /// <summary>Gets the field name.</summary>
        public string FieldName { get; }

        /// <summary>Gets whether the field was missing because a selector returned null on either side.</summary>
        public bool Missing { get; }

        /// <summary>Gets the field similarity in [0, 1], or null when the field is missing.</summary>
        public double? Similarity { get; }

        /// <summary>Gets the weight of the field.</summary>
        public double Weight { get; }

        /// <summary>
        /// Gets the weighted part of the score: similarity times weight divided by the sum of the non-missing weights,
        /// or null when the field is missing.
        /// </summary>
        public double? WeightedContribution { get; }

        /// <summary>Rejects a weighted contribution that is negative or not finite.</summary>
        /// <param name="weightedContribution">The value to check.</param>
        private static void ValidateContribution(double weightedContribution)
        {
            if (!double.IsFinite(weightedContribution) || weightedContribution < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weightedContribution),
                    weightedContribution,
                    "The weighted contribution must be finite and not negative, but it is " + weightedContribution + ".");
            }
        }

        /// <summary>Rejects a null field name.</summary>
        /// <param name="fieldName">The field name to check.</param>
        private static void ValidateFieldName(string fieldName)
        {
            if (object.ReferenceEquals(fieldName, null))
            {
                throw new ArgumentNullException(nameof(fieldName));
            }

            if (string.IsNullOrWhiteSpace(fieldName))
            {
                throw new ArgumentException("The field name must not be empty or white space, but it is '" + fieldName + "'.", nameof(fieldName));
            }
        }

        /// <summary>Rejects a present field that lacks a similarity or a weighted contribution.</summary>
        /// <param name="fieldName">The field name used in the error.</param>
        /// <param name="similarity">The similarity to check.</param>
        /// <param name="weightedContribution">The weighted contribution to check.</param>
        private static void ValidatePresentValues(string fieldName, double? similarity, double? weightedContribution)
        {
            if (!similarity.HasValue)
            {
                throw new ArgumentException(
                    "A present field needs a similarity for field '" + fieldName + "'.",
                    nameof(similarity));
            }

            if (!weightedContribution.HasValue)
            {
                throw new ArgumentException(
                    "A present field needs a weighted contribution for field '" + fieldName + "'.",
                    nameof(weightedContribution));
            }

            ValidateSimilarity(similarity.Value);
            ValidateContribution(weightedContribution.Value);
        }

        /// <summary>Rejects a similarity outside the range 0 to 1.</summary>
        /// <param name="similarity">The similarity to check.</param>
        private static void ValidateSimilarity(double similarity)
        {
            if (!double.IsFinite(similarity) || similarity < 0.0 || similarity > 1.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(similarity),
                    similarity,
                    "The field similarity must be finite and in [0, 1], but it is " + similarity + ".");
            }
        }

        /// <summary>Checks that the similarity and contribution agree with whether the field is missing.</summary>
        /// <param name="fieldName">The field name used in errors.</param>
        /// <param name="missing">Whether the field is missing.</param>
        /// <param name="similarity">The similarity, expected only when the field is present.</param>
        /// <param name="weightedContribution">The weighted contribution, expected only when the field is present.</param>
        private static void ValidateValues(string fieldName, bool missing, double? similarity, double? weightedContribution)
        {
            if (missing)
            {
                if (similarity.HasValue || weightedContribution.HasValue)
                {
                    throw new ArgumentException(
                        "A missing field must have a null similarity and a null weighted contribution for field '" + fieldName + "'.",
                        nameof(missing));
                }

                return;
            }

            ValidatePresentValues(fieldName, similarity, weightedContribution);
        }

        /// <summary>Rejects a weight that is not finite and positive.</summary>
        /// <param name="weight">The weight to check.</param>
        private static void ValidateWeight(double weight)
        {
            if (!double.IsFinite(weight) || weight <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weight),
                    weight,
                    "The field weight must be finite and greater than 0, but it is " + weight + ".");
            }
        }
    }
}
