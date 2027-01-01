// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataMigration
{
    /// <summary>One accepted probable-duplicate pair scored inside a normalized blocking block.</summary>
    public sealed class ProbableDuplicatePair
    {
        /// <summary>Creates a probable duplicate pair.</summary>
        /// <param name="firstId">The stable source id of the first record.</param>
        /// <param name="secondId">The stable source id of the second record.</param>
        /// <param name="score">The weighted match score in [0, 1].</param>
        /// <exception cref="ArgumentNullException"><paramref name="firstId"/> or <paramref name="secondId"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="firstId"/> or <paramref name="secondId"/> is empty or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="score"/> is not finite or is outside [0, 1].</exception>
        public ProbableDuplicatePair(string firstId, string secondId, double score)
        {
            if (object.ReferenceEquals(firstId, null))
            {
                throw new ArgumentNullException(nameof(firstId));
            }

            if (string.IsNullOrWhiteSpace(firstId))
            {
                throw new ArgumentException("The first id must not be empty or white space, but it is '" + firstId + "'.", nameof(firstId));
            }

            if (object.ReferenceEquals(secondId, null))
            {
                throw new ArgumentNullException(nameof(secondId));
            }

            if (string.IsNullOrWhiteSpace(secondId))
            {
                throw new ArgumentException("The second id must not be empty or white space, but it is '" + secondId + "'.", nameof(secondId));
            }

            if (!double.IsFinite(score) || score < 0.0 || score > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(score), score, "The score must be finite and in [0, 1], but it is " + score + ".");
            }

            FirstId = firstId;
            SecondId = secondId;
            Score = score;
        }

        /// <summary>Gets the stable source id of the first record.</summary>
        public string FirstId { get; }

        /// <summary>Gets the weighted match score in [0, 1].</summary>
        public double Score { get; }

        /// <summary>Gets the stable source id of the second record.</summary>
        public string SecondId { get; }
    }
}