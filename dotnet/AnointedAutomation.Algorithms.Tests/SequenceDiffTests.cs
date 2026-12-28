// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms.Sequences;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the Myers sequence diff: it finds the fewest inserts and deletes, stays within the edit bound,
    /// and refuses inputs that cannot be answered.
    /// </summary>
    public class SequenceDiffTests
    {
        /// <summary>
        /// Proves that deleting the middle element is the minimal edit script: equal, delete, equal.
        /// </summary>
        [Fact]
        public void Myers_DeleteMiddle_MinimalEdits()
        {
            IReadOnlyList<string> before = new List<string> { "a", "b", "c" };
            IReadOnlyList<string> after = new List<string> { "a", "c" };

            IReadOnlyList<SequenceEdit> edits = SequenceDiff.Myers(before, after, StringComparer.Ordinal, 10);

            Assert.Equal(3, edits.Count);
            Assert.Equal(SequenceEditKind.Equal, edits[0].Kind);
            Assert.Equal(0, edits[0].BeforeIndex);
            Assert.Equal(0, edits[0].AfterIndex);
            Assert.Equal(1, edits[0].Length);
            Assert.Equal(SequenceEditKind.Delete, edits[1].Kind);
            Assert.Equal(1, edits[1].BeforeIndex);
            Assert.Equal(1, edits[1].AfterIndex);
            Assert.Equal(1, edits[1].Length);
            Assert.Equal(SequenceEditKind.Equal, edits[2].Kind);
            Assert.Equal(2, edits[2].BeforeIndex);
            Assert.Equal(1, edits[2].AfterIndex);
            Assert.Equal(1, edits[2].Length);
        }

        /// <summary>
        /// Proves that an edit distance larger than maxEdits is refused instead of being answered with a partial result.
        /// </summary>
        [Fact]
        public void Myers_ExceedsMaxEdits_Throws()
        {
            IReadOnlyList<string> before = new List<string> { "a", "b", "c" };
            IReadOnlyList<string> after = new List<string> { "x", "y", "z" };

            Assert.Throws<ArgumentException>(() => SequenceDiff.Myers(before, after, StringComparer.Ordinal, 2));
        }

        /// <summary>
        /// Proves that identical lists produce a single equal run with no edits.
        /// </summary>
        [Fact]
        public void Myers_Identical_SingleEqualRun()
        {
            IReadOnlyList<string> before = new List<string> { "a", "b", "c" };
            IReadOnlyList<string> after = new List<string> { "a", "b", "c" };

            IReadOnlyList<SequenceEdit> edits = SequenceDiff.Myers(before, after, StringComparer.Ordinal, 10);

            Assert.Single(edits);
            Assert.Equal(SequenceEditKind.Equal, edits[0].Kind);
            Assert.Equal(0, edits[0].BeforeIndex);
            Assert.Equal(0, edits[0].AfterIndex);
            Assert.Equal(3, edits[0].Length);
        }

        /// <summary>
        /// Proves that a negative maxEdits is refused where it is typed.
        /// </summary>
        [Fact]
        public void Myers_NegativeMaxEdits_Throws()
        {
            Assert.Throws<ArgumentException>(() => SequenceDiff.Myers(new List<string>(), new List<string>(), StringComparer.Ordinal, -1));
        }

        /// <summary>
        /// Proves that null lists and a null comparer are refused where they are typed.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Myers_NullArgument_Throws(bool nullBefore)
        {
            IReadOnlyList<string>? before = nullBefore ? null! : new List<string> { "a" };
            IReadOnlyList<string>? after = nullBefore ? new List<string> { "a" } : null!;

            Assert.Throws<ArgumentNullException>(() => SequenceDiff.Myers(before, after, StringComparer.Ordinal, 10));
        }

        /// <summary>
        /// Proves that a null comparer is refused where it is typed.
        /// </summary>
        [Fact]
        public void Myers_NullComparer_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SequenceDiff.Myers(new List<string>(), new List<string>(), null!, 10));
        }

        /// <summary>
        /// Proves that a zero maxEdits bound accepts identical lists and refuses any edit.
        /// </summary>
        [Fact]
        public void Myers_ZeroMaxEdits_IdenticalSucceedsAndChangeThrows()
        {
            IReadOnlyList<string> same = new List<string> { "a", "b" };
            IReadOnlyList<string> sameAgain = new List<string> { "a", "b" };
            IReadOnlyList<string> different = new List<string> { "a", "c" };

            IReadOnlyList<SequenceEdit> edits = SequenceDiff.Myers(same, sameAgain, StringComparer.Ordinal, 0);
            Assert.Single(edits);
            Assert.Equal(SequenceEditKind.Equal, edits[0].Kind);
            Assert.Equal(2, edits[0].Length);
            Assert.Throws<ArgumentException>(() => SequenceDiff.Myers(same, different, StringComparer.Ordinal, 0));
        }
    }
}
