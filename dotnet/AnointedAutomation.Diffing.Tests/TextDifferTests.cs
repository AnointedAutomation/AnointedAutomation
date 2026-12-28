// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Diffing;
using Xunit;

namespace AnointedAutomation.Diffing.Tests
{
    /// <summary>
    /// Unit tests for the text differ: line positions are exact, newline modes behave as documented, and identical
    /// text reports nothing.
    /// </summary>
    public class TextDifferTests
    {
        /// <summary>
        /// Proves that Normalize treats <c>\r\n</c> and <c>\n</c> as the same, while Exact keeps <c>\r</c> in line
        /// text and reports every line as changed.
        /// </summary>
        [Fact]
        public void Diff_CrLfVsLf_NormalizeNoChanges_ExactAllChanged()
        {
            string before = "a\r\nb";
            string after = "a\nb";

            IReadOnlyList<LineChange> normalized = TextDiffer.Diff(before, after, NewlineMode.Normalize, 10);
            Assert.Empty(normalized);

            IReadOnlyList<LineChange> exact = TextDiffer.Diff(before, after, NewlineMode.Exact, 10);
            Assert.Equal(2, exact.Count);
            Assert.Equal(ChangeKind.Removed, exact[0].Kind);
            Assert.Equal(1, exact[0].BeforeLine);
            Assert.Equal("a\r", exact[0].Text);
            Assert.Equal(ChangeKind.Added, exact[1].Kind);
            Assert.Equal(1, exact[1].AfterLine);
            Assert.Equal("a", exact[1].Text);
        }

        /// <summary>
        /// Proves that exceeding the edit bound is refused instead of answering with a partial diff.
        /// </summary>
        [Fact]
        public void Diff_ExceedsMaxEdits_Throws()
        {
            Assert.Throws<ArgumentException>(() => TextDiffer.Diff("a\nb\nc", "x\ny\nz", NewlineMode.Normalize, 1));
        }

        /// <summary>
        /// Proves that identical text, including empty text, reports no changes.
        /// </summary>
        [Fact]
        public void Diff_Identical_Empty()
        {
            IReadOnlyList<LineChange> changes = TextDiffer.Diff(string.Empty, string.Empty, NewlineMode.Normalize, 10);
            Assert.Empty(changes);
        }

        /// <summary>
        /// Proves that a negative maxEdits is refused.
        /// </summary>
        [Fact]
        public void Diff_NegativeMaxEdits_Throws()
        {
            Assert.Throws<ArgumentException>(() => TextDiffer.Diff("a", "b", NewlineMode.Normalize, -1));
        }

        /// <summary>
        /// Proves that an unset newline mode is refused instead of being treated as Exact.
        /// </summary>
        [Fact]
        public void Diff_NoneNewlineMode_Throws()
        {
            Assert.Throws<ArgumentException>(() => TextDiffer.Diff("a", "b", NewlineMode.None, 10));
        }

        /// <summary>
        /// Proves that null text is refused where it is typed.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Diff_NullText_Throws(bool nullBefore)
        {
            string? before = nullBefore ? null : "a";
            string? after = nullBefore ? "a" : null;

            Assert.Throws<ArgumentNullException>(() => TextDiffer.Diff(before!, after!, NewlineMode.Normalize, 10));
        }

        /// <summary>
        /// Proves that repeated lines keep their correct positions: only the differing line is reported, once.
        /// </summary>
        [Fact]
        public void Diff_RepeatedLines_CorrectPositions()
        {
            string before = "a\nb\na\nb\na";
            string after = "a\nb\na\nc\na";

            IReadOnlyList<LineChange> changes = TextDiffer.Diff(before, after, NewlineMode.Normalize, 10);

            Assert.Equal(2, changes.Count);
            Assert.Equal(ChangeKind.Removed, changes[0].Kind);
            Assert.Equal(4, changes[0].BeforeLine);
            Assert.Null(changes[0].AfterLine);
            Assert.Equal("b", changes[0].Text);
            Assert.Equal(ChangeKind.Added, changes[1].Kind);
            Assert.Null(changes[1].BeforeLine);
            Assert.Equal(4, changes[1].AfterLine);
            Assert.Equal("c", changes[1].Text);
        }
    }
}
