// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// One scored candidate: the record, its id, its score in [0, 1] or null when every field was missing, and each
    /// field's contribution in field order.
    /// </summary>
    /// <typeparam name="T">The candidate record type.</typeparam>
    public sealed class MatchCandidate<T>
    {
        /// <summary>
        /// Creates a scored candidate and keeps a read-only copy of its contributions.
        /// </summary>
        /// <param name="record">The candidate record.</param>
        /// <param name="id">The unique non-empty candidate id.</param>
        /// <param name="score">The score in [0, 1], or null when every field was missing.</param>
        /// <param name="contributions">The field contributions in field order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="contributions"/> is null, or the list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="score"/> is not finite or is outside [0, 1].</exception>
        public MatchCandidate(T record, string id, double? score, IReadOnlyList<FieldContribution> contributions)
        {
            if (object.ReferenceEquals(id, null))
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The candidate id must not be empty or white space, but it is '" + id + "'.", nameof(id));
            }

            if (object.ReferenceEquals(contributions, null))
            {
                throw new ArgumentNullException(nameof(contributions));
            }

            if (score.HasValue && (!double.IsFinite(score.Value) || score.Value < 0.0 || score.Value > 1.0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(score),
                    score.Value,
                    "The candidate score must be finite and in [0, 1], but it is " + score.Value + ".");
            }

            List<FieldContribution> copy = new List<FieldContribution>(contributions.Count);
            foreach (FieldContribution contribution in contributions)
            {
                if (object.ReferenceEquals(contribution, null))
                {
                    throw new ArgumentNullException(nameof(contributions), "The contribution list holds a null entry.");
                }

                copy.Add(contribution);
            }

            Record = record;
            Id = id;
            Score = score;
            Contributions = copy.AsReadOnly();
        }

        /// <summary>Gets the candidate record.</summary>
        public T Record { get; }

        /// <summary>Gets the candidate id.</summary>
        public string Id { get; }

        /// <summary>Gets the candidate score in [0, 1], or null when every field was missing.</summary>
        public double? Score { get; }

        /// <summary>Gets each field's contribution in field order.</summary>
        public IReadOnlyList<FieldContribution> Contributions { get; }
    }
}
