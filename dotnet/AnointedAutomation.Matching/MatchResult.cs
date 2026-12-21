// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// The ranked outcome of one query: the accepted candidates in rank order, every candidate in input order,
    /// whether the top two are too close to call, and the single best candidate when the result is not ambiguous.
    /// </summary>
    /// <typeparam name="T">The candidate record type.</typeparam>
    public sealed class MatchResult<T>
    {
        /// <summary>
        /// Creates a match result and keeps read-only copies of its lists.
        /// </summary>
        /// <param name="accepted">The accepted candidates, ordered by score descending and then id ascending.</param>
        /// <param name="all">Every scored candidate in input order.</param>
        /// <param name="isAmbiguous">True when at least two candidates were accepted and the top two are within the ambiguity margin.</param>
        /// <param name="best">The highest-ranked accepted candidate, or null when the result is ambiguous or nothing was accepted.</param>
        /// <exception cref="ArgumentNullException"><paramref name="accepted"/> or <paramref name="all"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="isAmbiguous"/> is true but <paramref name="best"/> is not null.</exception>
        public MatchResult(
            IReadOnlyList<MatchCandidate<T>> accepted,
            IReadOnlyList<MatchCandidate<T>> all,
            bool isAmbiguous,
            MatchCandidate<T>? best)
        {
            if (object.ReferenceEquals(accepted, null))
            {
                throw new ArgumentNullException(nameof(accepted));
            }

            if (object.ReferenceEquals(all, null))
            {
                throw new ArgumentNullException(nameof(all));
            }

            if (isAmbiguous && !object.ReferenceEquals(best, null))
            {
                throw new ArgumentException(
                    "An ambiguous result must not name a best candidate, but best is '" + best!.Id + "'.",
                    nameof(best));
            }

            List<MatchCandidate<T>> acceptedCopy = Copy(accepted, nameof(accepted));
            List<MatchCandidate<T>> allCopy = Copy(all, nameof(all));

            Accepted = acceptedCopy.AsReadOnly();
            All = allCopy.AsReadOnly();
            IsAmbiguous = isAmbiguous;
            Best = best;
        }

        /// <summary>Gets the accepted candidates in rank order: score descending, then id ascending ordinally.</summary>
        public IReadOnlyList<MatchCandidate<T>> Accepted { get; }

        /// <summary>Gets every scored candidate in input order.</summary>
        public IReadOnlyList<MatchCandidate<T>> All { get; }

        /// <summary>Gets the best accepted candidate, or null when the result is ambiguous or nothing was accepted.</summary>
        public MatchCandidate<T>? Best { get; }

        /// <summary>
        /// Gets whether the result is ambiguous: at least two candidates were accepted and the top two scores differ
        /// by no more than the ambiguity margin.
        /// </summary>
        public bool IsAmbiguous { get; }

        /// <summary>
        /// Copies a candidate list, refusing a null entry.
        /// </summary>
        /// <param name="candidates">The candidate list to copy.</param>
        /// <param name="parameterName">The public parameter name, used in the error message.</param>
        /// <returns>The copied list.</returns>
        /// <exception cref="ArgumentNullException">The list holds a null entry.</exception>
        private static List<MatchCandidate<T>> Copy(IReadOnlyList<MatchCandidate<T>> candidates, string parameterName)
        {
            List<MatchCandidate<T>> copy = new List<MatchCandidate<T>>(candidates.Count);
            foreach (MatchCandidate<T> candidate in candidates)
            {
                if (object.ReferenceEquals(candidate, null))
                {
                    throw new ArgumentNullException(parameterName, "The candidate list holds a null entry.");
                }

                copy.Add(candidate);
            }

            return copy;
        }
    }
}
