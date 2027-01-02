// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Matching;
using Xunit;

namespace AnointedAutomation.Matching.Tests
{
    /// <summary>
    /// Proves the scorer explains weighted contributions, drops missing fields from the denominator, applies the
    /// threshold, orders ties by id, flags close top candidates and refuses invalid configuration and duplicate ids.
    /// </summary>
    public sealed class MatchScorerTests
    {
        private const string Alpha = "alpha";
        /// <summary>
        /// Two fields with the same ordinal name are rejected because contributions could not be told apart.
        /// </summary>
        [Fact]
        public void Ctor_DuplicateFieldName_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new MatchScorer<Record>(
                    new MatchField<Record>[]
                    {
                        new MatchField<Record>("name", 1.0, record => record.Name),
                        new MatchField<Record>("name", 2.0, record => record.Code),
                    },
                    record => record.Id,
                    0.5,
                    0.1,
                    false));
        }

        /// <summary>
        /// A NaN field weight is rejected instead of poisoning every score.
        /// </summary>
        [Fact]
        public void Ctor_NaNWeight_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MatchScorer<Record>(
                    new MatchField<Record>[]
                    {
                        new MatchField<Record>("name", double.NaN, record => record.Name),
                    },
                    record => record.Id,
                    0.5,
                    0.1,
                    false));
        }

        /// <summary>
        /// An empty field list is rejected because a scorer with no fields could never score anything.
        /// </summary>
        [Fact]
        public void Ctor_NoFields_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new MatchScorer<Record>(
                    new MatchField<Record>[0],
                    record => record.Id,
                    0.5,
                    0.1,
                    false));
        }

        /// <summary>
        /// A threshold above 1.0 is rejected because no similarity score can reach it.
        /// </summary>
        [Fact]
        public void Ctor_ThresholdAboveOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MatchScorer<Record>(
                    new MatchField<Record>[]
                    {
                        new MatchField<Record>("name", 1.0, record => record.Name),
                    },
                    record => record.Id,
                    1.1,
                    0.1,
                    false));
        }

        /// <summary>
        /// A field weight of zero is rejected instead of silently removing the field from the score.
        /// </summary>
        [Fact]
        public void Ctor_ZeroWeight_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MatchScorer<Record>(
                    new MatchField<Record>[]
                    {
                        new MatchField<Record>("name", 0.0, record => record.Name),
                    },
                    record => record.Id,
                    0.5,
                    0.1,
                    false));
        }

        /// <summary>
        /// A candidate whose score is below the threshold is reported in All but left out of Accepted.
        /// </summary>
        [Fact]
        public void Rank_BelowThreshold_Excluded()
        {
            MatchScorer<Record> scorer = Scorer(0.5, 0.1);
            Record query = new Record("q", Alpha, null);
            Record[] candidates = new Record[] { new Record("c", "zzzzz", null) };

            MatchResult<Record> result = scorer.Rank(query, candidates);

            Assert.Empty(result.Accepted);
            Assert.Single(result.All);
            Assert.Equal("c", result.All[0].Id);
            Assert.Null(result.Best);
        }

        /// <summary>
        /// When the top accepted score leads the second by more than the margin, the result is clear and names the
        /// top candidate as best.
        /// </summary>
        [Fact]
        public void Rank_ClearWinner_BestSet()
        {
            MatchScorer<Record> scorer = Scorer(0.5, 0.1);
            Record query = new Record("q", Alpha, null);
            Record[] candidates = new Record[]
            {
                new Record("a", Alpha, null),
                new Record("b", "alpxa", null),
            };

            MatchResult<Record> result = scorer.Rank(query, candidates);

            Assert.Equal(2, result.Accepted.Count);
            Assert.False(result.IsAmbiguous);
            Assert.NotNull(result.Best);
            Assert.Equal("a", result.Best.Id);
        }

        /// <summary>
        /// When the top two accepted scores are within the ambiguity margin the result is ambiguous and names no best
        /// candidate, leaving the choice to a person.
        /// </summary>
        [Fact]
        public void Rank_CloseTopTwo_IsAmbiguousAndBestNull()
        {
            MatchScorer<Record> scorer = Scorer(0.5, 0.1);
            Record query = new Record("q", "abcd", null);
            Record[] candidates = new Record[]
            {
                new Record("b", "abc", null),
                new Record("a", "abce", null),
            };

            MatchResult<Record> result = scorer.Rank(query, candidates);

            Assert.Equal(2, result.Accepted.Count);
            Assert.True(result.IsAmbiguous);
            Assert.Null(result.Best);
        }

        /// <summary>
        /// Two candidates with the same id are rejected because ties could not be ordered and results could not be
        /// matched to records.
        /// </summary>
        [Fact]
        public void Rank_DuplicateIds_Throws()
        {
            MatchScorer<Record> scorer = Scorer(0.5, 0.1);
            Record query = new Record("q", Alpha, null);
            Record[] candidates = new Record[]
            {
                new Record("x", Alpha, null),
                new Record("x", Alpha, null),
            };

            ArgumentException exception = Assert.Throws<ArgumentException>(() => scorer.Rank(query, candidates));

            Assert.Equal("candidates", exception.ParamName);
        }

        /// <summary>
        /// Two accepted candidates with equal scores are ordered by id ascending ordinally, whatever the input order.
        /// </summary>
        [Fact]
        public void Rank_TiedScores_OrderedById()
        {
            MatchScorer<Record> scorer = Scorer(0.5, 0.1);
            Record query = new Record("q", Alpha, null);
            Record[] candidates = new Record[]
            {
                new Record("b", Alpha, null),
                new Record("a", Alpha, null),
            };

            MatchResult<Record> result = scorer.Rank(query, candidates);

            Assert.Equal(2, result.Accepted.Count);
            Assert.Equal("a", result.Accepted[0].Id);
            Assert.Equal("b", result.Accepted[1].Id);
        }

        /// <summary>
        /// When every field is missing the score is null and the candidate is never accepted, even at threshold 0.
        /// </summary>
        [Fact]
        public void Score_AllMissing_IsNull()
        {
            MatchScorer<Record> scorer = new MatchScorer<Record>(
                new MatchField<Record>[]
                {
                    new MatchField<Record>("name", 1.0, record => record.Name),
                    new MatchField<Record>("code", 1.0, record => record.Code),
                },
                record => record.Id,
                0.0,
                0.1,
                false);

            Record query = new Record("q", Alpha, "abc");
            Record candidate = new Record("c", null, null);
            MatchCandidate<Record> scored = scorer.Score(query, candidate);
            MatchResult<Record> result = scorer.Rank(query, new Record[] { candidate });

            Assert.Null(scored.Score);
            Assert.All(scored.Contributions, contribution => Assert.True(contribution.Missing));
            Assert.Empty(result.Accepted);
            Assert.Single(result.All);
            Assert.Null(result.All[0].Score);
            Assert.Null(result.Best);
        }

        /// <summary>
        /// A field that is null on one side is missing, leaves the denominator, and the remaining field's similarity
        /// becomes the whole score.
        /// </summary>
        [Fact]
        public void Score_MissingField_LeavesDenominator()
        {
            MatchScorer<Record> scorer = new MatchScorer<Record>(
                new MatchField<Record>[]
                {
                    new MatchField<Record>("name", 1.0, record => record.Name),
                    new MatchField<Record>("code", 1.0, record => record.Code),
                },
                record => record.Id,
                0.5,
                0.1,
                false);

            Record query = new Record("q", Alpha, "abc");
            Record candidate = new Record("c", Alpha, null);

            MatchCandidate<Record> scored = scorer.Score(query, candidate);

            Assert.Equal(1.0, scored.Score);
            Assert.False(scored.Contributions[0].Missing);
            Assert.Equal(1.0, scored.Contributions[0].WeightedContribution);
            Assert.True(scored.Contributions[1].Missing);
            Assert.Null(scored.Contributions[1].Similarity);
            Assert.Null(scored.Contributions[1].WeightedContribution);
        }

        /// <summary>
        /// Weights of 3 and 1 with similarities 1.0 and 0.0 produce a score of 0.75, with contributions 0.75 and 0.0.
        /// </summary>
        [Fact]
        public void Score_WeightedFields_ExplainsContributions()
        {
            MatchScorer<Record> scorer = new MatchScorer<Record>(
                new MatchField<Record>[]
                {
                    new MatchField<Record>("name", 3.0, record => record.Name),
                    new MatchField<Record>("code", 1.0, record => record.Code),
                },
                record => record.Id,
                0.5,
                0.1,
                false);

            Record query = new Record("q", Alpha, "abc");
            Record candidate = new Record("c", Alpha, "xyz");

            MatchCandidate<Record> scored = scorer.Score(query, candidate);

            Assert.Equal(0.75, scored.Score);
            Assert.Equal(2, scored.Contributions.Count);
            Assert.Equal("name", scored.Contributions[0].FieldName);
            Assert.Equal(3.0, scored.Contributions[0].Weight);
            Assert.False(scored.Contributions[0].Missing);
            Assert.Equal(1.0, scored.Contributions[0].Similarity);
            Assert.Equal(0.75, scored.Contributions[0].WeightedContribution);
            Assert.Equal("code", scored.Contributions[1].FieldName);
            Assert.Equal(1.0, scored.Contributions[1].Weight);
            Assert.False(scored.Contributions[1].Missing);
            Assert.Equal(0.0, scored.Contributions[1].Similarity);
            Assert.Equal(0.0, scored.Contributions[1].WeightedContribution);
        }

        /// <summary>
        /// Builds a single-field scorer over the name field with the given threshold and margin.
        /// </summary>
        /// <param name="threshold">The acceptance threshold.</param>
        /// <param name="ambiguityMargin">The ambiguity margin.</param>
        /// <returns>The scorer.</returns>
        private static MatchScorer<Record> Scorer(double threshold, double ambiguityMargin)
        {
            return new MatchScorer<Record>(
                new MatchField<Record>[]
                {
                    new MatchField<Record>("name", 1.0, record => record.Name),
                },
                record => record.Id,
                threshold,
                ambiguityMargin,
                false);
        }

        /// <summary>
        /// The test record carrying an id and two optional text fields.
        /// </summary>
        private sealed class Record
        {
            /// <summary>
            /// Creates a record.
            /// </summary>
            /// <param name="id">The record id.</param>
            /// <param name="name">The name field, or null when missing.</param>
            /// <param name="code">The code field, or null when missing.</param>
            public Record(string id, string? name, string? code)
            {
                Id = id;
                Name = name;
                Code = code;
            }

            /// <summary>Gets the code field, or null when missing.</summary>
            public string? Code { get; }

            /// <summary>Gets the record id.</summary>
            public string Id { get; }

            /// <summary>Gets the name field, or null when missing.</summary>
            public string? Name { get; }
        }
    }
}
