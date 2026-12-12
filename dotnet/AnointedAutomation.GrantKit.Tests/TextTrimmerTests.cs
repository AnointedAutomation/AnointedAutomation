// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Text;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #874: the word and character limits, and the text each one removes.</summary>
    public class TextTrimmerTests
    {
        /// <summary>Proves a word limit keeps the first words and names the rest as removed text.</summary>
        [Fact]
        public void Trim_Words_KeepsFirstWords()
        {
            TrimResult result = TextTrimmer.Trim("We help young people in need of work.", 5, LimitUnit.Words);

            Assert.True(result.trimmed);
            Assert.Equal("We help young people in", result.Text);
            Assert.Equal("need of work.", result.RemovedText);
        }

        /// <summary>Proves text inside the limit comes back unchanged and reports no removal.</summary>
        [Fact]
        public void Trim_Words_UnderLimit_Unchanged()
        {
            TrimResult result = TextTrimmer.Trim("We help.", 5, LimitUnit.Words);

            Assert.False(result.trimmed);
            Assert.Equal("We help.", result.Text);
            Assert.Null(result.RemovedText);
        }

        /// <summary>Proves a character limit goes back to the last gap when the cut lands inside a word, so the field does not end in half a word.</summary>
        [Fact]
        public void Trim_Characters_CutsAtLimit()
        {
            TrimResult result = TextTrimmer.Trim("hello world", 7, LimitUnit.Characters);

            Assert.True(result.trimmed);
            Assert.Equal("hello", result.Text);
            Assert.Equal(" world", result.RemovedText);
        }

        /// <summary>Proves text of exactly the character limit is not trimmed.</summary>
        [Fact]
        public void Trim_Characters_Exact_Unchanged()
        {
            TrimResult result = TextTrimmer.Trim("hello", 5, LimitUnit.Characters);

            Assert.False(result.trimmed);
            Assert.Equal("hello", result.Text);
        }

        /// <summary>Proves words count by runs of non-whitespace, so extra spaces do not add a word.</summary>
        [Fact]
        public void CountWords_CountsRuns()
        {
            Assert.Equal(3, TextTrimmer.CountWords("  one   two\tthree \n"));
            Assert.Equal(0, TextTrimmer.CountWords("   "));
        }

        /// <summary>Proves a limit below one is refused, because a field with no limit does not ask for a trim.</summary>
        [Fact]
        public void Trim_LimitBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => TextTrimmer.Trim("text", 0, LimitUnit.Words));
        }

        /// <summary>Proves a unit of None is refused, so a limit always says what it counts.</summary>
        [Fact]
        public void Trim_NoUnit_Throws()
        {
            Assert.Throws<ArgumentException>(() => TextTrimmer.Trim("text", 5, LimitUnit.None));
        }

        /// <summary>Proves null text is refused.</summary>
        [Fact]
        public void Trim_NullText_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TextTrimmer.Trim(null!, 5, LimitUnit.Words));
        }
    }
}
