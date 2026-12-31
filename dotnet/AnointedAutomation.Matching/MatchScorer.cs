// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// Scores candidate records against a query with weighted string fields and ranks them by score, flagging an
    /// ambiguous top pair without choosing or merging anything.
    /// </summary>
    /// <typeparam name="T">The candidate record type.</typeparam>
    public sealed class MatchScorer<T>
    {
        /// <summary>The non-negative margin in [0, 1] within which the top two accepted scores are ambiguous.</summary>
        private readonly double ambiguityMargin;

        /// <summary>True when field text is compared case-insensitively.</summary>
        private readonly bool ignoreCase;

        /// <summary>The minimum score in [0, 1] a candidate needs to be accepted.</summary>
        private readonly double threshold;

        /// <summary>The fields in field order; never empty.</summary>
        private readonly IReadOnlyList<MatchField<T>> fields;

        /// <summary>Reads the unique id of a candidate.</summary>
        private readonly Func<T, string> idSelector;

        /// <summary>
        /// Creates a scorer and checks the fields, id selector, threshold and ambiguity margin up front.
        /// </summary>
        /// <param name="fields">The fields to score, in field order; at least one, with unique ordinal names.</param>
        /// <param name="idSelector">Reads the unique non-empty id of a candidate.</param>
        /// <param name="threshold">The minimum score in [0, 1] for acceptance.</param>
        /// <param name="ambiguityMargin">The margin in [0, 1] at or below which the top two accepted scores are ambiguous.</param>
        /// <param name="ignoreCase">True to compare field text case-insensitively.</param>
        /// <exception cref="ArgumentNullException"><paramref name="fields"/> or <paramref name="idSelector"/> is null, or the field list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="fields"/> is empty, or two fields share a name.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="threshold"/> or <paramref name="ambiguityMargin"/> is not finite or is outside [0, 1].</exception>
        public MatchScorer(
            IReadOnlyList<MatchField<T>> fields,
            Func<T, string> idSelector,
            double threshold,
            double ambiguityMargin,
            bool ignoreCase)
        {
            if (object.ReferenceEquals(fields, null))
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (fields.Count == 0)
            {
                throw new ArgumentException("At least one match field is required, but fields has 0 entries.", nameof(fields));
            }

            if (object.ReferenceEquals(idSelector, null))
            {
                throw new ArgumentNullException(nameof(idSelector));
            }

            if (!double.IsFinite(threshold) || threshold < 0.0 || threshold > 1.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(threshold),
                    threshold,
                    "The threshold must be finite and in [0, 1], but it is " + threshold + ".");
            }

            if (!double.IsFinite(ambiguityMargin) || ambiguityMargin < 0.0 || ambiguityMargin > 1.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ambiguityMargin),
                    ambiguityMargin,
                    "The ambiguity margin must be finite and in [0, 1], but it is " + ambiguityMargin + ".");
            }

            this.fields = CopyFields(fields);
            this.idSelector = idSelector;
            this.threshold = threshold;
            this.ambiguityMargin = ambiguityMargin;
            this.ignoreCase = ignoreCase;
        }

        /// <summary>
        /// Scores every candidate once, keeps those at or above the threshold, orders the accepted candidates by
        /// score descending and then id ascending ordinally, and flags the result ambiguous when at least two are
        /// accepted and the top two scores differ by no more than the ambiguity margin. Nothing is merged.
        /// </summary>
        /// <param name="query">The query record.</param>
        /// <param name="candidates">The candidate records; their ids must be unique ordinally.</param>
        /// <returns>The accepted candidates, all candidates in input order, the ambiguity flag and the best candidate.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="query"/> or <paramref name="candidates"/> is null, or the sequence holds a null entry.</exception>
        /// <exception cref="ArgumentException">A candidate id repeats, or the id selector returned a null, empty or white-space id.</exception>
        public MatchResult<T> Rank(T query, IEnumerable<T> candidates)
        {
            if (object.ReferenceEquals(query, null))
            {
                throw new ArgumentNullException(nameof(query));
            }

            if (object.ReferenceEquals(candidates, null))
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            List<MatchCandidate<T>> all = AllScored(query, candidates);
            List<MatchCandidate<T>> accepted = Accepted(all);
            accepted.Sort(CompareAccepted);

            bool isAmbiguous = IsAmbiguous(accepted);
            MatchCandidate<T>? best = Best(accepted, isAmbiguous);

            return new MatchResult<T>(accepted.AsReadOnly(), all.AsReadOnly(), isAmbiguous, best);
        }

        /// <summary>
        /// Scores one candidate against a query. A field is missing when its selector returns null on either side;
        /// it leaves both the numerator and the denominator. When every field is missing the score is null.
        /// </summary>
        /// <param name="query">The query record.</param>
        /// <param name="candidate">The candidate record; its id must be non-empty and unique across a ranking.</param>
        /// <returns>The candidate with its score and per-field contributions in field order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="query"/> or <paramref name="candidate"/> is null.</exception>
        /// <exception cref="ArgumentException">The id selector returned a null, empty or white-space id for the candidate.</exception>
        public MatchCandidate<T> Score(T query, T candidate)
        {
            if (object.ReferenceEquals(query, null))
            {
                throw new ArgumentNullException(nameof(query));
            }

            if (object.ReferenceEquals(candidate, null))
            {
                throw new ArgumentNullException(nameof(candidate));
            }

            string id = IdOf(candidate);
            List<double?> similarities = new List<double?>(fields.Count);
            double totalWeight = 0.0;
            foreach (MatchField<T> field in fields)
            {
                string? queryValue = field.Selector(query);
                string? candidateValue = field.Selector(candidate);
                if (object.ReferenceEquals(queryValue, null) || object.ReferenceEquals(candidateValue, null))
                {
                    similarities.Add(null);
                }
                else
                {
                    similarities.Add(StringSimilarity.NormalizedSimilarity(queryValue, candidateValue, ignoreCase));
                    totalWeight += field.Weight;
                }
            }

            List<FieldContribution> contributions = new List<FieldContribution>(fields.Count);
            double weightedSum = 0.0;
            for (int i = 0; i < fields.Count; i++)
            {
                MatchField<T> field = fields[i];
                double? similarity = similarities[i];
                if (!similarity.HasValue)
                {
                    contributions.Add(new FieldContribution(field.Name, field.Weight, true, null, null));
                }
                else
                {
                    double weightedContribution = similarity.Value * field.Weight / totalWeight;
                    weightedSum += similarity.Value * field.Weight;
                    contributions.Add(new FieldContribution(field.Name, field.Weight, false, similarity.Value, weightedContribution));
                }
            }

            double? score;
            if (totalWeight > 0.0)
            {
                score = weightedSum / totalWeight;
            }
            else
            {
                score = null;
            }

            return new MatchCandidate<T>(candidate, id, score, contributions.AsReadOnly());
        }

        /// <summary>Keeps the candidates whose score reaches the threshold.</summary>
        /// <param name="all">The scored candidates.</param>
        /// <returns>The candidates at or above the threshold.</returns>
        private List<MatchCandidate<T>> Accepted(List<MatchCandidate<T>> all)
        {
            List<MatchCandidate<T>> accepted = new List<MatchCandidate<T>>();
            foreach (MatchCandidate<T> candidate in all)
            {
                if (candidate.Score.HasValue && candidate.Score.Value >= threshold)
                {
                    accepted.Add(candidate);
                }
            }

            return accepted;
        }

        /// <summary>Scores every candidate against the query, rejecting null entries and duplicate ids.</summary>
        /// <param name="query">The record being matched.</param>
        /// <param name="candidates">The records to score.</param>
        /// <returns>The scored candidates in input order.</returns>
        private List<MatchCandidate<T>> AllScored(T query, IEnumerable<T> candidates)
        {
            List<MatchCandidate<T>> all = new List<MatchCandidate<T>>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (T candidate in candidates)
            {
                if (object.ReferenceEquals(candidate, null))
                {
                    throw new ArgumentNullException(nameof(candidates), "The candidate sequence holds a null entry.");
                }

                MatchCandidate<T> scored = Score(query, candidate);
                if (!ids.Add(scored.Id))
                {
                    throw new ArgumentException(
                        "The candidate id '" + scored.Id + "' appears more than once; candidate ids must be unique.",
                        nameof(candidates));
                }

                all.Add(scored);
            }

            return all;
        }

        /// <summary>Picks the best accepted candidate unless the result is ambiguous.</summary>
        /// <param name="accepted">The accepted candidates, best first.</param>
        /// <param name="isAmbiguous">Whether the leading candidates cannot be told apart.</param>
        /// <returns>The first accepted candidate, or null when there is none or the result is ambiguous.</returns>
        private static MatchCandidate<T>? Best(List<MatchCandidate<T>> accepted, bool isAmbiguous)
        {
            if (!isAmbiguous && accepted.Count > 0)
            {
                return accepted[0];
            }

            return null;
        }

        /// <summary>
        /// Orders accepted candidates by score descending, then by id ascending ordinally.
        /// </summary>
        /// <param name="first">The first candidate to compare.</param>
        /// <param name="second">The second candidate to compare.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareAccepted(MatchCandidate<T> first, MatchCandidate<T> second)
        {
            int byScore = Nullable.Compare(second.Score, first.Score);
            if (byScore != 0)
            {
                return byScore;
            }

            return StringComparer.Ordinal.Compare(first.Id, second.Id);
        }

        /// <summary>
        /// Copies the field list, refusing a null entry and duplicate field names.
        /// </summary>
        /// <param name="fields">The field list to copy.</param>
        /// <returns>The read-only field copy.</returns>
        /// <exception cref="ArgumentNullException">The list holds a null entry.</exception>
        /// <exception cref="ArgumentException">Two fields share a name.</exception>
        private static IReadOnlyList<MatchField<T>> CopyFields(IReadOnlyList<MatchField<T>> fields)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            List<MatchField<T>> copy = new List<MatchField<T>>(fields.Count);
            foreach (MatchField<T> field in fields)
            {
                if (object.ReferenceEquals(field, null))
                {
                    throw new ArgumentNullException(nameof(fields), "The field list holds a null entry.");
                }

                if (!names.Add(field.Name))
                {
                    throw new ArgumentException(
                        "The field name '" + field.Name + "' appears more than once; field names must be unique.",
                        nameof(fields));
                }

                copy.Add(field);
            }

            return copy.AsReadOnly();
        }

        /// <summary>
        /// Reads the candidate id and refuses a null, empty or white-space id.
        /// </summary>
        /// <param name="candidate">The candidate to read the id of.</param>
        /// <returns>The non-empty candidate id.</returns>
        /// <exception cref="ArgumentException">The id selector returned a null, empty or white-space id.</exception>
        private string IdOf(T candidate)
        {
            string id = idSelector(candidate);
            if (object.ReferenceEquals(id, null))
            {
                throw new ArgumentException("The id selector returned null for a candidate.", nameof(candidate));
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The id selector returned an empty or white-space id.", nameof(candidate));
            }

            return id;
        }

        /// <summary>Decides whether the two leading accepted candidates are too close to choose between.</summary>
        /// <param name="accepted">The accepted candidates, best first.</param>
        /// <returns>True when the match is ambiguous.</returns>
        private bool IsAmbiguous(List<MatchCandidate<T>> accepted)
        {
            if (accepted.Count < 2)
            {
                return false;
            }

            double? difference = accepted[0].Score - accepted[1].Score;
            return difference.HasValue && difference.Value <= ambiguityMargin;
        }
    }
}
