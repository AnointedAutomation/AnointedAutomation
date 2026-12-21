// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    public sealed class AnswerTrimmerTests
    {
        private static readonly DateTimeOffset Written =
            new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        /// <summary>The bank helper trims the current version of one answer against a limit.</summary>
        [Fact]
        public void AnswerBank_LatestWithLimit_ReturnsTrimmed()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "mission",
                "Mission",
                new List<string> { "mission" },
                new List<AnswerVersion> { new AnswerVersion(1, FixtureText(), "Alex", Written, null) },
                1,
                false));
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(Written));

            TrimResult result = bank.Latest("mission", Words(250));

            Assert.True(result.trimmed);
            Assert.True(result.finalCount <= 250);
            Assert.Equal(400, result.originalCount);
        }

        /// <summary>The word counting mode None is the undetermined value and is rejected by the options.</summary>
        [Fact]
        public void TrimOptions_NoneCounting_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TrimOptions(new Limit(250, LimitUnit.Words), WordCounting.None));
        }

        /// <summary>
        /// The invented 400-word fixture (20 sentences of 20 words) cut to 250 words keeps only whole sentences, stays
        /// under the limit and ends on the sentence's period, so no sentence is cut in half.
        /// </summary>
        [Fact]
        public void Trim_400Words_To250_EndsOnSentenceBoundary()
        {
            string text = FixtureText();

            TrimResult result = AnswerTrimmer.Trim(text, Words(250));

            Assert.True(result.finalCount <= 250);
            Assert.EndsWith(".", result.Text, StringComparison.Ordinal);
            Assert.True(result.fits);
            Assert.True(result.trimmed);
            Assert.Equal(400, result.originalCount);
        }

        /// <summary>A period after the abbreviation Dr is not a sentence end, so the text has two sentences.</summary>
        [Fact]
        public void Trim_Abbreviation_NotSentenceEnd()
        {
            string text = "Dr. Smith leads it. Next.";

            IReadOnlyList<TextSpan> sentences = AnswerTrimmer.SplitSentences(text);

            Assert.Equal(2, sentences.Count);
            Assert.Equal("Dr. Smith leads it.", text.Substring(sentences[0].start, sentences[0].length));
            Assert.Equal("Next.", text.Substring(sentences[1].start, sentences[1].length));
        }

        /// <summary>Blank text is an argument error, because there is nothing to trim.</summary>
        [Fact]
        public void Trim_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(() => AnswerTrimmer.Trim("  ", Words(250)));
        }

        /// <summary>
        /// A character limit counts grapheme clusters, so an accented letter is one character and an emoji with a skin
        /// tone is one character: 11 text elements in 14 UTF-16 code units.
        /// </summary>
        [Fact]
        public void Trim_CharacterLimit_CountsGraphemes()
        {
            string text = "Café  ok. \U0001F44D\U0001F3FD";

            TrimResult result = AnswerTrimmer.Trim(
                text,
                new TrimOptions(new Limit(250, LimitUnit.Characters), WordCounting.Whitespace));

            Assert.Equal(11, result.originalCount);
            Assert.True(text.Length > result.originalCount);
            Assert.False(result.trimmed);
        }

        /// <summary>
        /// When the next sentence does not fit whole, the cut falls at its first comma, which fits, and the kept
        /// clause ends with a period.
        /// </summary>
        [Fact]
        public void Trim_ClauseFallback_CutsAtComma()
        {
            string text = "First sentence here. Second part one, second part two, third part three.";

            TrimResult result = AnswerTrimmer.Trim(text, Words(6));

            Assert.Equal("First sentence here. Second part one.", result.Text);
            Assert.True(result.fits);
            Assert.True(result.trimmed);
        }

        /// <summary>
        /// The clause fallback never cuts inside a markdown link either: the comma in the link text and the colon in
        /// its target are no clause boundaries, so the cut falls at the comma before the link.
        /// </summary>
        [Fact]
        public void Trim_ClauseFallback_DoesNotCutInsideLink()
        {
            string text = "First sentence here. Second part one, see [report, 2026](https://example.org/a) now, third part ends.";

            TrimResult result = AnswerTrimmer.Trim(text, Words(8));

            Assert.Equal("First sentence here. Second part one.", result.Text);
            Assert.DoesNotContain("https", result.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("report", result.Text, StringComparison.Ordinal);
            Assert.EndsWith(".", result.Text, StringComparison.Ordinal);
        }

        /// <summary>
        /// Eighty words over a fifty-word limit are cut at a sentence boundary and every removed sentence is listed
        /// in original order, so nothing disappears without a record.
        /// </summary>
        [Fact]
        public void Trim_EightyWords_ToFifty_EndsOnSentenceBoundary()
        {
            TrimResult result = AnswerTrimmer.Trim(EightyWords(), Words(50));

            Assert.True(result.fits);
            Assert.True(result.trimmed);
            Assert.True(result.finalCount <= 50);
            Assert.EndsWith(".", result.Text, StringComparison.Ordinal);
            Assert.Equal(3, result.RemovedSegments.Count);
            Assert.Equal("Neighbours learn skills and find good work this year now.", result.RemovedSegments[0]);
        }

        /// <summary>A text already inside the limit comes back unchanged and is not marked as trimmed.</summary>
        [Fact]
        public void Trim_Fits_ReturnsUnchanged()
        {
            string text = "We serve our neighbors. We share what we have.";

            TrimResult result = AnswerTrimmer.Trim(text, Words(250));

            Assert.False(result.trimmed);
            Assert.Equal(text, result.Text, new OrdinalComparer());
            Assert.Equal(9, result.finalCount);
        }

        /// <summary>
        /// A markdown link whose text holds a period and a space is never split, so the whole link stays in the
        /// trimmed text.
        /// </summary>
        [Fact]
        public void Trim_MarkdownLinkKeptWhole()
        {
            string text = "We share [a plan. It works](https://example.test/p) today. Then we rest.";
            string link = "[a plan. It works](https://example.test/p)";

            TrimResult result = AnswerTrimmer.Trim(text, Words(7));
            IReadOnlyList<TextSpan> sentences = AnswerTrimmer.SplitSentences(text);

            Assert.Equal(2, sentences.Count);
            Assert.Contains(link, result.Text, StringComparison.Ordinal);
            Assert.Equal("We share " + link + " today.", result.Text);
        }

        /// <summary>Every word of the trimmed text is a word of the input, so a cut never lands mid-word.</summary>
        [Fact]
        public void Trim_NeverCutsMidWord()
        {
            string text = "We serve many neighbors. We share fresh food with care. We teach reading skills.";
            HashSet<string> original = new HashSet<string>(text.Split(' '), StringComparer.Ordinal);

            TrimResult result = AnswerTrimmer.Trim(text, Words(10));

            string[] kept = result.Text.Split(' ');
            Assert.True(result.trimmed);
            Assert.True(kept.Length > 0);
            for (int i = 0; i < kept.Length; i++)
            {
                Assert.Contains(kept[i], original);
            }
        }

        /// <summary>The removed segments are exact substrings of the input and come back in original order.</summary>
        [Fact]
        public void Trim_RemovedSegments_AreExactSubstringsInOrder()
        {
            string text = FixtureText();

            TrimResult result = AnswerTrimmer.Trim(text, Words(250));

            Assert.True(result.RemovedSegments.Count > 0);
            int cursor = 0;
            for (int i = 0; i < result.RemovedSegments.Count; i++)
            {
                string segment = result.RemovedSegments[i];
                int found = text.IndexOf(segment, cursor, StringComparison.Ordinal);
                Assert.True(found >= cursor);
                cursor = found + segment.Length;
            }
        }

        /// <summary>
        /// One 300-word sentence against a 250-word limit cannot be cut at a boundary, so it comes back unchanged, is
        /// not trimmed, does not fit and carries the trim-impossible finding.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.TrimImpossible)]
        public void Trim_Single300WordSentence_Limit250_FitsFalseWithFinding()
        {
            List<string> words = new List<string>();
            for (int i = 1; i <= 300; i++)
            {
                words.Add("word" + i.ToString(CultureInfo.InvariantCulture));
            }
            string text = string.Join(" ", words) + ".";

            TrimResult result = AnswerTrimmer.Trim(text, Words(250));

            Assert.False(result.fits);
            MappingFinding finding = Assert.IsType<MappingFinding>(result.Finding);
            Assert.Equal(FindingCodes.TrimImpossible, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal(text, result.Text, new OrdinalComparer());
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

        private static string FixtureText()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "trim-400-words.txt");
            return File.ReadAllText(path).TrimEnd('\n');
        }

        private static TrimOptions Words(int max)
        {
            return new TrimOptions(new Limit(max, LimitUnit.Words), WordCounting.Whitespace);
        }

        private sealed class OrdinalComparer : IEqualityComparer<string>
        {
            public bool Equals(string? x, string? y)
            {
                return string.Equals(x, y, StringComparison.Ordinal);
            }

            public int GetHashCode(string value)
            {
                return StringComparer.Ordinal.GetHashCode(value);
            }
        }
    }
}
