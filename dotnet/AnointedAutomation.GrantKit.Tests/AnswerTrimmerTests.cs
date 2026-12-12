// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #874: a trim cuts at sentence boundaries first and clause boundaries second, and reports what
    /// it removed instead of cutting mid-sentence.</summary>
    public class AnswerTrimmerTests
    {
        /// <summary>Proves text that fits comes back unchanged and untrimmed.</summary>
        [Fact]
        public void Trim_Fits_ReturnsUnchanged()
        {
            TrimResult result = AnswerTrimmer.Trim(
                "We help young people find work.",
                Options(50, LimitUnit.Words));

            Assert.Equal("We help young people find work.", result.Text);
            Assert.True(result.fits);
            Assert.False(result.trimmed);
            Assert.Equal(6, result.finalCount);
        }

        /// <summary>Proves 80 words over a 50-word limit are cut at a sentence boundary and the removed sentences are
        /// listed in order.</summary>
        [Fact]
        public void Trim_EightyWords_ToFifty_EndsOnSentenceBoundary()
        {
            TrimResult result = AnswerTrimmer.Trim(EightyWords(), Options(50, LimitUnit.Words));

            Assert.True(result.fits);
            Assert.True(result.trimmed);
            Assert.True(result.finalCount <= 50);
            Assert.EndsWith(".", result.Text);
            Assert.Equal(3, result.RemovedSegments.Count);
            Assert.Equal("Neighbours learn skills and find good work this year now.", result.RemovedSegments[0]);
        }

        /// <summary>Proves a single sentence longer than the limit is not cut: fits is false, the text is the original
        /// and the finding is a trim-impossible error.</summary>
        [Fact]
        [Trait("finding", FindingCodes.TrimImpossible)]
        public void Trim_SingleLongSentence_FitsFalseWithFinding()
        {
            string text = SixtyWords();
            TrimResult result = AnswerTrimmer.Trim(text, Options(50, LimitUnit.Words));

            Assert.False(result.fits);
            Assert.Equal(text, result.Text);
            Assert.NotNull(result.Finding);
            Assert.Equal(FindingCodes.TrimImpossible, result.Finding!.code);
            Assert.Equal(FindingSeverity.Error, result.Finding.severity);
        }

        /// <summary>Proves the clause fallback cuts at a comma and closes the kept text with a period.</summary>
        [Fact]
        public void Trim_ClauseFallback_CutsAtComma()
        {
            TrimResult result = AnswerTrimmer.Trim(
                "We help young people, their families and their neighbours find work, every week of the year. We also train volunteers.",
                Options(8, LimitUnit.Words));

            Assert.True(result.fits);
            Assert.True(result.trimmed);
            Assert.Equal("We help young people.", result.Text);
            Assert.True(result.finalCount <= 8);
        }

        /// <summary>Proves a character limit counts Unicode text elements, so an accent is one character.</summary>
        [Fact]
        public void Trim_CharacterLimit_CountsGraphemes()
        {
            TrimResult result = AnswerTrimmer.Trim("Café ok.", Options(8, LimitUnit.Characters));

            Assert.Equal(8, result.originalCount);
            Assert.False(result.trimmed);
        }

        /// <summary>Proves the removed segments are exact substrings of the input, in original order.</summary>
        [Fact]
        public void Trim_RemovedSegments_AreExactSubstringsInOrder()
        {
            string text = EightyWords();

            TrimResult result = AnswerTrimmer.Trim(text, Options(50, LimitUnit.Words));

            int position = 0;
            for (int i = 0; i < result.RemovedSegments.Count; i++)
            {
                string segment = result.RemovedSegments[i];
                int found = text.IndexOf(segment, position, StringComparison.Ordinal);
                Assert.True(found >= position);
                position = found;
            }
        }

        /// <summary>Proves an abbreviation does not end a sentence.</summary>
        [Fact]
        public void Trim_Abbreviation_NotSentenceEnd()
        {
            IReadOnlyList<TextSpan> sentences = AnswerTrimmer.SplitSentences("Dr. Smith leads it. Next.");

            Assert.Equal(2, sentences.Count);
        }

        /// <summary>Proves blank text is refused, because there is nothing to trim.</summary>
        [Fact]
        public void Trim_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(() => AnswerTrimmer.Trim("  ", Options(10, LimitUnit.Words)));
        }

        /// <summary>Proves trim options without a word-counting rule are refused.</summary>
        [Fact]
        public void TrimOptions_NoneCounting_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TrimOptions(new Limit(10, LimitUnit.Words), WordCounting.None));
        }

        private static TrimOptions Options(int count, LimitUnit unit)
        {
            return new TrimOptions(new Limit(count, unit), WordCounting.Whitespace);
        }

        private static string EightyWords()
        {
            string[] beginnings = { "Youth", "Teens", "Adults", "Seniors", "Families", "Neighbours", "Partners", "Volunteers" };
            List<string> sentences = new List<string>();
            for (int i = 0; i < beginnings.Length; i++)
            {
                sentences.Add(beginnings[i] + " learn skills and find good work this year now.");
            }
            return string.Join(" ", sentences);
        }

        private static string SixtyWords()
        {
            List<string> words = new List<string>();
            for (int i = 0; i < 59; i++)
            {
                words.Add("word" + (i + 1).ToString());
            }
            words.Add("point.");
            return string.Join(" ", words);
        }
    }
}
