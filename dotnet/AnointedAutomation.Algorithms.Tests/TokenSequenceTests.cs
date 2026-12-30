// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms;
using AnointedAutomation.Algorithms.Sequences;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for alpha normalization: two token sequences match up to a consistent renaming of the renamable
    /// tokens, and all other tokens stay unchanged.
    /// </summary>
    public class TokenSequenceTests
    {
        private static bool IsName(string token)
        {
            return token.Length > 0 && char.IsLetter(token[0]);
        }

        /// <summary>
        /// Proves an empty sequence stays empty: there is nothing to rename.
        /// </summary>
        [Fact]
        public void AlphaNormalize_Empty_ReturnsEmpty()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string>(), IsName);

            Assert.Empty(result);
        }

        /// <summary>
        /// Proves a single renamable token gets the first placeholder.
        /// </summary>
        [Fact]
        public void AlphaNormalize_OneRenamableToken_IsPlaceholderZero()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string> { "x" }, IsName);

            Assert.Equal(new[] { "$0" }, result);
        }

        /// <summary>
        /// Proves a single non-renamable token is kept unchanged.
        /// </summary>
        [Fact]
        public void AlphaNormalize_OneKeptToken_IsUnchanged()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string> { "+" }, IsName);

            Assert.Equal(new[] { "+" }, result);
        }

        /// <summary>
        /// Proves a repeated variable maps to the same placeholder every time it appears.
        /// </summary>
        [Fact]
        public void AlphaNormalize_RepeatedVariable_UsesSamePlaceholder()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string> { "x", "+", "x" }, IsName);

            Assert.Equal(new[] { "$0", "+", "$0" }, result);
        }

        /// <summary>
        /// Proves two distinct variables map to consecutive placeholders in first-use order.
        /// </summary>
        [Fact]
        public void AlphaNormalize_TwoVariables_UsePlaceholderZeroAndOne()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string> { "y", "-", "x" }, IsName);

            Assert.Equal(new[] { "$0", "-", "$1" }, result);
        }

        /// <summary>
        /// Proves the same two names used in a swapped order do not normalize to the same sequence, so the mapping is a
        /// bijection that keeps each name tied to its own placeholder.
        /// </summary>
        [Fact]
        public void AlphaNormalize_SwappedOrder_Differs()
        {
            IReadOnlyList<string> first = TokenSequence.AlphaNormalize(new List<string> { "a", "b", "b" }, IsName);
            IReadOnlyList<string> second = TokenSequence.AlphaNormalize(new List<string> { "b", "a", "b" }, IsName);

            Assert.Equal(new[] { "$0", "$1", "$1" }, first);
            Assert.Equal(new[] { "$0", "$1", "$0" }, second);
            Assert.NotEqual(first, second);
        }

        /// <summary>
        /// Proves a renamed sequence matches its original when names are renamed consistently: both normalize to the
        /// same placeholders.
        /// </summary>
        [Fact]
        public void AlphaNormalize_RenamedConsistently_MatchesOriginal()
        {
            IReadOnlyList<string> original = TokenSequence.AlphaNormalize(new List<string> { "x", "=", "y", "+", "x" }, IsName);
            IReadOnlyList<string> renamed = TokenSequence.AlphaNormalize(new List<string> { "left", "=", "right", "+", "left" }, IsName);

            Assert.Equal(original, renamed);
        }

        /// <summary>
        /// Proves non-renamable tokens such as operators and punctuation are kept exactly as given.
        /// </summary>
        [Fact]
        public void AlphaNormalize_NonRenamableTokens_AreKept()
        {
            IReadOnlyList<string> result = TokenSequence.AlphaNormalize(new List<string> { "if", "(", "x", ")", "{", "call", "(", "x", ")", ";", "}" }, IsName);

            Assert.Equal(new[] { "if", "(", "$0", ")", "{", "call", "(", "$0", ")", ";", "}" }, result);
        }

        /// <summary>
        /// Proves a null token list is refused where it is typed.
        /// </summary>
        [Fact]
        public void AlphaNormalize_NullTokens_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TokenSequence.AlphaNormalize(null!, IsName));
        }

        /// <summary>
        /// Proves a null renamable callback is refused where it is typed.
        /// </summary>
        [Fact]
        public void AlphaNormalize_NullPredicate_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TokenSequence.AlphaNormalize(new List<string>(), null!));
        }

        /// <summary>
        /// Proves a null token inside the sequence is refused instead of being treated as an ordinary name.
        /// </summary>
        [Fact]
        public void AlphaNormalize_NullToken_Throws()
        {
            List<string> tokens = new List<string> { "x", null! };

            Assert.Throws<ArgumentException>(() => TokenSequence.AlphaNormalize(tokens, IsName));
        }

        /// <summary>
        /// Proves the algorithm is in the catalog under its kebab-case name and marked in-process only, because the
        /// callback cannot cross a command line.
        /// </summary>
        [Fact]
        public void AlphaNormalize_IsInCatalogAsInProcessOnly()
        {
            Assert.True(AlgorithmCatalog.TryFind("alpha-normalize", out AlgorithmInfo? info));
            Assert.NotNull(info);
            Assert.True(info!.inProcessOnly);
        }
    }
}
