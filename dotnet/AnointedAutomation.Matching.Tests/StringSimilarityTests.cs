// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Matching;
using Xunit;

namespace AnointedAutomation.Matching.Tests
{
    /// <summary>
    /// Proves the edit distance and normalized similarity handle empty strings, case, Unicode normalization and
    /// surrogate pairs, and refuse null input.
    /// </summary>
    public sealed class StringSimilarityTests
    {
        /// <summary>
        /// The classic kitten to sitting edit distance is three substitutions, under exact comparison.
        /// </summary>
        [Fact]
        public void Distance_KittenSitting_IsThree()
        {
            int distance = StringSimilarity.LevenshteinDistance("kitten", "sitting", false);

            Assert.Equal(3, distance);
        }

        /// <summary>
        /// Two identical strings have similarity 1.0, the maximum.
        /// </summary>
        [Fact]
        public void Similarity_Identical_IsOne()
        {
            double similarity = StringSimilarity.NormalizedSimilarity("abc", "abc", false);

            Assert.Equal(1.0, similarity);
        }

        /// <summary>
        /// Two strings of equal length with no shared characters have similarity 0.0, the minimum.
        /// </summary>
        [Fact]
        public void Similarity_Disjoint_IsZero()
        {
            double similarity = StringSimilarity.NormalizedSimilarity("abc", "xyz", false);

            Assert.Equal(0.0, similarity);
        }

        /// <summary>
        /// Two empty strings are similar at 1.0, as documented.
        /// </summary>
        [Fact]
        public void Similarity_BothEmpty_IsOne()
        {
            double similarity = StringSimilarity.NormalizedSimilarity(string.Empty, string.Empty, false);

            Assert.Equal(1.0, similarity);
        }

        /// <summary>
        /// One empty and one non-empty string are similar at 0.0, as documented.
        /// </summary>
        [Fact]
        public void Similarity_OneEmpty_IsZero()
        {
            double similarity = StringSimilarity.NormalizedSimilarity("abc", string.Empty, false);

            Assert.Equal(0.0, similarity);
        }

        /// <summary>
        /// Case-insensitive comparison treats ABC and abc as equal, while exact comparison sees three different runes.
        /// </summary>
        [Fact]
        public void Similarity_IgnoreCase_MatchesDifferentCase()
        {
            double ignoringCase = StringSimilarity.NormalizedSimilarity("ABC", "abc", true);
            double exact = StringSimilarity.NormalizedSimilarity("ABC", "abc", false);

            Assert.Equal(1.0, ignoringCase);
            Assert.Equal(0.0, exact);
        }

        /// <summary>
        /// A composed and a decomposed spelling of the same character normalize to the same form, so the distance is zero.
        /// </summary>
        [Fact]
        public void Distance_ComposedAndDecomposed_IsZero()
        {
            int distance = StringSimilarity.LevenshteinDistance("\u00E9", "e\u0301", false);

            Assert.Equal(0, distance);
        }

        /// <summary>
        /// A surrogate pair counts as one rune, so removing it from a two-rune string costs one edit.
        /// </summary>
        [Fact]
        public void Distance_SurrogatePair_CountsOneRune()
        {
            int distance = StringSimilarity.LevenshteinDistance("\U0001F600a", "a", false);

            Assert.Equal(1, distance);
        }

        /// <summary>
        /// A null input to the edit distance throws ArgumentNullException with the parameter name.
        /// </summary>
        [Fact]
        public void Distance_Null_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => StringSimilarity.LevenshteinDistance(null!, "a", false));

            Assert.Equal("a", exception.ParamName);
        }
    }
}
