// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms.Sequences;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// Compares two plain-text documents and reports the added and removed lines with their positions.
    /// </summary>
    public static class TextDiffer
    {
        /// <summary>
        /// Computes the line changes from <paramref name="before"/> to <paramref name="after"/> using a bounded Myers diff.
        /// </summary>
        /// <param name="before">The starting text.</param>
        /// <param name="after">The target text.</param>
        /// <param name="mode">How line breaks are normalized before comparison.</param>
        /// <param name="maxEdits">The maximum number of added or removed lines allowed. Must be zero or greater.</param>
        /// <returns>The added and removed lines in order. Unchanged lines are not reported.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="before"/> or <paramref name="after"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="mode"/> is <see cref="NewlineMode.None"/>, <paramref name="maxEdits"/> is negative, or the line edit distance exceeds <paramref name="maxEdits"/>.</exception>
        public static IReadOnlyList<LineChange> Diff(string before, string after, NewlineMode mode, int maxEdits)
        {
            if (before == null)
            {
                throw new ArgumentNullException(nameof(before));
            }

            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            if (mode != NewlineMode.Normalize && mode != NewlineMode.Exact)
            {
                throw new ArgumentException("The newline mode must be Normalize or Exact, but it is " + mode + ".", nameof(mode));
            }

            if (maxEdits < 0)
            {
                throw new ArgumentException("The maximum edit count must be zero or greater, but it is " + maxEdits + ".", nameof(maxEdits));
            }

            IReadOnlyList<string> beforeLines = SplitLines(before, mode);
            IReadOnlyList<string> afterLines = SplitLines(after, mode);

            IReadOnlyList<SequenceEdit> edits = SequenceDiff.Myers(beforeLines, afterLines, StringComparer.Ordinal, maxEdits);

            List<LineChange> changes = new List<LineChange>();
            foreach (SequenceEdit edit in edits)
            {
                if (edit.Kind == SequenceEditKind.Equal)
                {
                    continue;
                }

                if (edit.Kind == SequenceEditKind.Insert)
                {
                    changes.Add(new LineChange(ChangeKind.Added, null, edit.AfterIndex + 1, afterLines[edit.AfterIndex]));
                }
                else
                {
                    changes.Add(new LineChange(ChangeKind.Removed, edit.BeforeIndex + 1, null, beforeLines[edit.BeforeIndex]));
                }
            }

            return changes;
        }

        /// <summary>
        /// Splits text into lines without their terminators, applying the selected newline mode.
        /// </summary>
        /// <param name="text">The text to split.</param>
        /// <param name="mode">How line breaks are normalized.</param>
        /// <returns>The lines, in order.</returns>
        private static IReadOnlyList<string> SplitLines(string text, NewlineMode mode)
        {
            string normalized = mode == NewlineMode.Normalize
                ? text.Replace("\r\n", "\n").Replace("\r", "\n")
                : text;

            return normalized.Split('\n');
        }
    }
}
