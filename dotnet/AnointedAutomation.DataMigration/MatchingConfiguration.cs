// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.Matching;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// The matching configuration: exact identifier fields, normalized blocking keys, weighted fuzzy fields, a
    /// threshold, an ambiguity margin, a candidate bound and a survivor policy.
    /// </summary>
    public sealed class MatchingConfiguration
    {
        /// <summary>The default maximum number of candidates scored in one blocking block.</summary>
        public const int DefaultMaxCandidatesPerBlock = 1000;

        /// <summary>The default maximum number of pair comparisons scored in one blocking block.</summary>
        public const int DefaultMaxComparisonsPerBlock = 1000;

        private readonly ScoreBounds _scoreBounds;

        /// <summary>
        /// Creates a matching configuration and validates every value up front.
        /// </summary>
        /// <param name="exactIdFields">The fields whose equal non-blank values form an exact duplicate key; may be empty.</param>
        /// <param name="blockingFields">The fields whose normalized composite key blocks fuzzy comparisons; may be empty.</param>
        /// <param name="fuzzyFields">The weighted fields used to score fuzzy candidates.</param>
        /// <param name="scoreBounds">The score acceptance bounds: threshold and ambiguity margin.</param>
        /// <param name="ignoreCase">True to compare field text case-insensitively.</param>
        /// <param name="maxCandidatesPerBlock">The maximum candidates scored per blocking block, greater than 0.</param>
        /// <param name="survivorPolicy">How the surviving record of an accepted group is chosen; must not be Unknown.</param>
        /// <exception cref="ArgumentNullException"><paramref name="exactIdFields"/>, <paramref name="blockingFields"/> or <paramref name="fuzzyFields"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException">A field name is empty or white space, a field name repeats, or <paramref name="survivorPolicy"/> is Unknown.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="scoreBounds"/>.Threshold, <paramref name="scoreBounds"/>.AmbiguityMargin or <paramref name="maxCandidatesPerBlock"/> is out of range.</exception>
        public MatchingConfiguration(
            IReadOnlyList<string> exactIdFields,
            IReadOnlyList<string> blockingFields,
            IReadOnlyList<MatchField<MigrationRecord>> fuzzyFields,
            ScoreBounds scoreBounds,
            bool ignoreCase,
            int maxCandidatesPerBlock,
            SurvivorPolicy survivorPolicy)
            : this(
                exactIdFields,
                blockingFields,
                fuzzyFields,
                scoreBounds,
                ignoreCase,
                maxCandidatesPerBlock,
                DefaultMaxComparisonsPerBlock,
                survivorPolicy)
        {
        }

        /// <summary>
        /// Creates a matching configuration and validates every value up front.
        /// </summary>
        /// <param name="exactIdFields">The fields whose equal non-blank values form an exact duplicate key; may be empty.</param>
        /// <param name="blockingFields">The fields whose normalized composite key blocks fuzzy comparisons; may be empty.</param>
        /// <param name="fuzzyFields">The weighted fields used to score fuzzy candidates.</param>
        /// <param name="scoreBounds">The score acceptance bounds: threshold and ambiguity margin.</param>
        /// <param name="ignoreCase">True to compare field text case-insensitively.</param>
        /// <param name="maxCandidatesPerBlock">The maximum candidates in one blocking block, greater than 0; a larger block is routed to review.</param>
        /// <param name="maxComparisonsPerBlock">The maximum pair comparisons scored in one blocking block, greater than 0; reaching it marks the block incomplete.</param>
        /// <param name="survivorPolicy">How the surviving record of an accepted group is chosen; must not be Unknown.</param>
        /// <exception cref="ArgumentNullException"><paramref name="exactIdFields"/>, <paramref name="blockingFields"/> or <paramref name="fuzzyFields"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException">A field name is empty or white space, a field name repeats, or <paramref name="survivorPolicy"/> is Unknown.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="scoreBounds"/>.Threshold, <paramref name="scoreBounds"/>.AmbiguityMargin, <paramref name="maxCandidatesPerBlock"/> or <paramref name="maxComparisonsPerBlock"/> is out of range.</exception>
        public MatchingConfiguration(
            IReadOnlyList<string> exactIdFields,
            IReadOnlyList<string> blockingFields,
            IReadOnlyList<MatchField<MigrationRecord>> fuzzyFields,
            ScoreBounds scoreBounds,
            bool ignoreCase,
            int maxCandidatesPerBlock,
            int maxComparisonsPerBlock,
            SurvivorPolicy survivorPolicy)
        {
            ExactIdFields = CopyStringList(exactIdFields, nameof(exactIdFields));
            BlockingFields = CopyStringList(blockingFields, nameof(blockingFields));
            FuzzyFields = CopyMatchFields(fuzzyFields, nameof(fuzzyFields));
            _scoreBounds = new ScoreBounds(
                ValidateProbability(scoreBounds.Threshold, nameof(scoreBounds) + "." + nameof(ScoreBounds.Threshold)),
                ValidateProbability(scoreBounds.AmbiguityMargin, nameof(scoreBounds) + "." + nameof(ScoreBounds.AmbiguityMargin)));
            IgnoreCase = ignoreCase;
            MaxCandidatesPerBlock = ValidatePositive(maxCandidatesPerBlock, nameof(maxCandidatesPerBlock));
            MaxComparisonsPerBlock = ValidatePositive(maxComparisonsPerBlock, nameof(maxComparisonsPerBlock));
            SurvivorPolicy = ValidateSurvivorPolicy(survivorPolicy);
        }

        /// <summary>Gets the margin in [0, 1] at or below which the top two accepted scores are ambiguous.</summary>
        public double AmbiguityMargin => _scoreBounds.AmbiguityMargin;

        /// <summary>Gets the fields whose normalized composite key blocks fuzzy comparisons.</summary>
        public IReadOnlyList<string> BlockingFields { get; }

        /// <summary>Gets the fields whose equal non-blank values form an exact duplicate key.</summary>
        public IReadOnlyList<string> ExactIdFields { get; }

        /// <summary>Gets the weighted fields used to score fuzzy candidates.</summary>
        public IReadOnlyList<MatchField<MigrationRecord>> FuzzyFields { get; }

        /// <summary>Gets whether field text is compared case-insensitively.</summary>
        public bool IgnoreCase { get; }

        /// <summary>Gets the maximum candidates in one blocking block before the block is routed to review.</summary>
        public int MaxCandidatesPerBlock { get; }

        /// <summary>Gets the maximum pair comparisons scored in one blocking block before the block is marked incomplete.</summary>
        public int MaxComparisonsPerBlock { get; }

        /// <summary>Gets how the surviving record of an accepted group is chosen.</summary>
        public SurvivorPolicy SurvivorPolicy { get; }

        /// <summary>Gets the minimum score in [0, 1] a candidate needs to be accepted.</summary>
        public double Threshold => _scoreBounds.Threshold;

        private static IReadOnlyList<MatchField<MigrationRecord>> CopyMatchFields(IReadOnlyList<MatchField<MigrationRecord>> fields, string parameterName)
        {
            if (object.ReferenceEquals(fields, null))
            {
                throw new ArgumentNullException(parameterName);
            }

            List<MatchField<MigrationRecord>> copy = new List<MatchField<MigrationRecord>>(fields.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < fields.Count; index++)
            {
                MatchField<MigrationRecord> field = fields[index];
                if (object.ReferenceEquals(field, null))
                {
                    throw new ArgumentNullException(parameterName, "A fuzzy field must not be null.");
                }

                if (!names.Add(field.Name))
                {
                    throw new ArgumentException("The fuzzy field name '" + field.Name + "' appears more than once.", parameterName);
                }

                copy.Add(field);
            }

            return copy.AsReadOnly();
        }

        private static IReadOnlyList<string> CopyStringList(IReadOnlyList<string> values, string parameterName)
        {
            if (object.ReferenceEquals(values, null))
            {
                throw new ArgumentNullException(parameterName);
            }

            List<string> copy = new List<string>(values.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < values.Count; index++)
            {
                string? value = values[index];
                if (object.ReferenceEquals(value, null))
                {
                    throw new ArgumentNullException(parameterName, "A field name must not be null.");
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("A field name must not be empty or white space.", parameterName);
                }

                if (!names.Add(value))
                {
                    throw new ArgumentException("The field name '" + value + "' appears more than once.", parameterName);
                }

                copy.Add(value);
            }

            return copy.AsReadOnly();
        }

        private static int ValidatePositive(int value, string parameterName)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "The value must be greater than 0, but it is " + value + ".");
            }

            return value;
        }

        private static double ValidateProbability(double value, string parameterName)
        {
            if (!double.IsFinite(value) || value < 0.0 || value > 1.0)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "The value must be finite and in [0, 1], but it is " + value + ".");
            }

            return value;
        }

        private static SurvivorPolicy ValidateSurvivorPolicy(SurvivorPolicy survivorPolicy)
        {
            if (survivorPolicy == SurvivorPolicy.Unknown)
            {
                throw new ArgumentException("The survivor policy must be specified.", nameof(survivorPolicy));
            }

            return survivorPolicy;
        }

        /// <summary>
        /// Score acceptance bounds: the threshold and ambiguity margin.
        /// </summary>
        public struct ScoreBounds
        {
            /// <summary>Creates score bounds.</summary>
            public ScoreBounds(double threshold, double ambiguityMargin)
            {
                Threshold = threshold;
                AmbiguityMargin = ambiguityMargin;
            }

            /// <summary>Gets the margin in [0, 1] at or below which the top two accepted scores are ambiguous.</summary>
            public double AmbiguityMargin { get; }

            /// <summary>Gets the minimum score in [0, 1] a candidate needs to be accepted.</summary>
            public double Threshold { get; }
        }
    }
}
