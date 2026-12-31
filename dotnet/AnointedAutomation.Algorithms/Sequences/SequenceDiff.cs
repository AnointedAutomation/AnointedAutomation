// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Sequences
{
    /// <summary>
    /// Finds the fewest inserts and deletes between two lists: text lines, playlists, version lists.
    /// </summary>
    public static class SequenceDiff
    {
        /// <summary>
        /// Computes the minimal edit script from <paramref name="before"/> to <paramref name="after"/> using the Myers
        /// O((N+M)D) algorithm, bounded by <paramref name="maxEdits"/>.
        /// </summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="before">The starting list.</param>
        /// <param name="after">The target list.</param>
        /// <param name="comparer">The equality comparer for elements.</param>
        /// <param name="maxEdits">The maximum number of inserts and deletes allowed. Must be zero or greater.</param>
        /// <returns>The edit runs in order, from the first element to the last.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="before"/>, <paramref name="after"/> or <paramref name="comparer"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxEdits"/> is negative, or the edit distance exceeds <paramref name="maxEdits"/>.</exception>
        /// <example>Myers([a, b, c], [a, c], ordinal, 10) returns equal 1, delete 1, equal 1.</example>
        [Algorithm(
            "myers-diff",
            "Find the fewest inserts and deletes between two lists: text lines, playlists, version lists.",
            "before (IReadOnlyList<T>), after (IReadOnlyList<T>), comparer, maxEdits (int >= 0)",
            "edit runs in order",
            "myers-diff [a,b,c] [a,c] ordinal 10 => equal 1, delete 1, equal 1")]
        public static IReadOnlyList<SequenceEdit> Myers<T>(
            IReadOnlyList<T> before,
            IReadOnlyList<T> after,
            IEqualityComparer<T> comparer,
            int maxEdits)
        {
            ValidateArguments(before, after, comparer, maxEdits);

            int offset = maxEdits;
            int[] furthest = new int[2 * maxEdits + 1];
            List<int[]> levels = new List<int[]>();
            int solution = FindLevels(before, after, comparer, maxEdits, offset, furthest, levels);
            if (solution == -1)
            {
                throw new ArgumentException("The edit distance exceeds the maxEdits bound of " + maxEdits + ".", nameof(maxEdits));
            }

            List<SequenceEdit> ops = Backtrack(levels, solution, before.Count, after.Count, offset);
            ops.Reverse();
            return MergeEqualRuns(ops);
        }

        /// <summary>Appends one insert or delete and the equal run that follows it, in reverse order.</summary>
        /// <param name="ops">The runs collected from the end of the lists.</param>
        /// <param name="insert">True for an insert, false for a delete.</param>
        /// <param name="px">The before index where the previous step ended.</param>
        /// <param name="py">The after index where the previous step ended.</param>
        /// <param name="x">The before index reached at this step.</param>
        private static void AddEdit(List<SequenceEdit> ops, bool insert, int px, int py, int x)
        {
            if (insert)
            {
                int snake = x - px;
                if (snake > 0)
                {
                    ops.Add(new SequenceEdit(SequenceEditKind.Equal, px, py + 1, snake));
                }

                ops.Add(new SequenceEdit(SequenceEditKind.Insert, px, py, 1));
                return;
            }

            int deleteSnake = x - px - 1;
            if (deleteSnake > 0)
            {
                ops.Add(new SequenceEdit(SequenceEditKind.Equal, px + 1, py, deleteSnake));
            }

            ops.Add(new SequenceEdit(SequenceEditKind.Delete, px, py, 1));
        }

        /// <summary>Appends the equal run at the start of both lists, if any.</summary>
        /// <param name="ops">The runs collected so far.</param>
        /// <param name="length">The length of the common prefix.</param>
        private static void AddInitialEqual(List<SequenceEdit> ops, int length)
        {
            if (length > 0)
            {
                ops.Add(new SequenceEdit(SequenceEditKind.Equal, 0, 0, length));
            }
        }

        /// <summary>Walks the saved search levels from the end back to the start and collects the edit runs.</summary>
        /// <param name="levels">The furthest positions saved after each edit count.</param>
        /// <param name="solution">The edit distance found.</param>
        /// <param name="n">The length of the before list.</param>
        /// <param name="m">The length of the after list.</param>
        /// <param name="offset">The array index of diagonal zero.</param>
        /// <returns>The runs from last to first.</returns>
        private static List<SequenceEdit> Backtrack(List<int[]> levels, int solution, int n, int m, int offset)
        {
            List<SequenceEdit> ops = new List<SequenceEdit>();
            int d = solution;
            int k = n - m;

            while (d >= 0)
            {
                int x = levels[d][offset + k];
                if (d == 0)
                {
                    AddInitialEqual(ops, x);
                    break;
                }

                int[] previous = levels[d - 1];
                int previousK = ChoosePreviousDiagonal(k, d, previous, offset, out bool insert);
                int px = previous[offset + previousK];
                int py = px - previousK;
                AddEdit(ops, insert, px, py, x);
                k = previousK;
                d--;
            }

            return ops;
        }

        /// <summary>Finds which neighbouring diagonal the path came from.</summary>
        /// <param name="k">The current diagonal.</param>
        /// <param name="d">The current edit count.</param>
        /// <param name="previous">The positions of the level before.</param>
        /// <param name="offset">The array index of diagonal zero.</param>
        /// <param name="insert">Receives true when the step was an insert.</param>
        /// <returns>The previous diagonal.</returns>
        private static int ChoosePreviousDiagonal(int k, int d, int[] previous, int offset, out bool insert)
        {
            insert = k == -d || (k != d && previous[offset + k - 1] < previous[offset + k + 1]);
            return insert ? k + 1 : k - 1;
        }

        /// <summary>Picks where a diagonal starts at this edit count, from the better of its neighbours.</summary>
        /// <param name="d">The edit count.</param>
        /// <param name="diagonal">The diagonal, x minus y.</param>
        /// <param name="furthest">The furthest x per diagonal.</param>
        /// <param name="offset">The array index of diagonal zero.</param>
        /// <returns>The starting x.</returns>
        private static int ChooseStartX(int d, int diagonal, int[] furthest, int offset)
        {
            if (d == 0)
            {
                return 0;
            }

            if (diagonal == -d || (diagonal != d && furthest[offset + diagonal - 1] < furthest[offset + diagonal + 1]))
            {
                return furthest[offset + diagonal + 1];
            }

            return furthest[offset + diagonal - 1] + 1;
        }

        /// <summary>Follows equal elements along a diagonal.</summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="before">The starting list.</param>
        /// <param name="after">The target list.</param>
        /// <param name="comparer">The equality comparer.</param>
        /// <param name="x">The before index to start at.</param>
        /// <param name="diagonal">The diagonal, x minus y.</param>
        /// <returns>The before index where the equal elements end.</returns>
        private static int ExtendSnake<T>(IReadOnlyList<T> before, IReadOnlyList<T> after, IEqualityComparer<T> comparer, int x, int diagonal)
        {
            int y = x - diagonal;
            while (x < before.Count && y < after.Count && comparer.Equals(before[x], after[y]))
            {
                x++;
                y++;
            }

            return x;
        }

        /// <summary>The forward Myers search: tries edit counts in turn and saves the furthest positions of each.</summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="before">The starting list.</param>
        /// <param name="after">The target list.</param>
        /// <param name="comparer">The equality comparer.</param>
        /// <param name="maxEdits">The largest edit count to try.</param>
        /// <param name="offset">The array index of diagonal zero.</param>
        /// <param name="furthest">Work array of the furthest x per diagonal.</param>
        /// <param name="levels">Receives a copy of the work array per edit count.</param>
        /// <returns>The edit distance, or -1 when it exceeds the bound.</returns>
        private static int FindLevels<T>(
            IReadOnlyList<T> before,
            IReadOnlyList<T> after,
            IEqualityComparer<T> comparer,
            int maxEdits,
            int offset,
            int[] furthest,
            List<int[]> levels)
        {
            int solution = -1;
            for (int d = 0; d <= maxEdits; d++)
            {
                for (int diagonal = -d; diagonal <= d; diagonal += 2)
                {
                    int x = ExtendSnake(before, after, comparer, ChooseStartX(d, diagonal, furthest, offset), diagonal);
                    furthest[offset + diagonal] = x;
                    if (x >= before.Count && x - diagonal >= after.Count)
                    {
                        solution = d;
                        break;
                    }
                }

                levels.Add((int[])furthest.Clone());
                if (solution != -1 || d == maxEdits)
                {
                    break;
                }
            }

            return solution;
        }

        /// <summary>Says whether a run can be merged into the last one.</summary>
        /// <param name="op">The next run.</param>
        /// <param name="result">The merged runs so far.</param>
        /// <returns>True when both are equal runs.</returns>
        private static bool IsEqualAfterEqual(SequenceEdit op, List<SequenceEdit> result)
        {
            return op.Kind == SequenceEditKind.Equal
                && result.Count > 0
                && result[result.Count - 1].Kind == SequenceEditKind.Equal;
        }

        /// <summary>Joins neighbouring equal runs into one.</summary>
        /// <param name="ops">The runs in order.</param>
        /// <returns>The merged runs.</returns>
        private static List<SequenceEdit> MergeEqualRuns(List<SequenceEdit> ops)
        {
            List<SequenceEdit> result = new List<SequenceEdit>();
            foreach (SequenceEdit op in ops)
            {
                if (IsEqualAfterEqual(op, result))
                {
                    SequenceEdit last = result[result.Count - 1];
                    result[result.Count - 1] = new SequenceEdit(SequenceEditKind.Equal, last.BeforeIndex, last.AfterIndex, last.Length + op.Length);
                }
                else
                {
                    result.Add(op);
                }
            }

            return result;
        }

        /// <summary>Rejects null lists or comparer and a negative edit bound.</summary>
        /// <typeparam name="T">The element type.</typeparam>
        /// <param name="before">The starting list.</param>
        /// <param name="after">The target list.</param>
        /// <param name="comparer">The equality comparer.</param>
        /// <param name="maxEdits">The edit bound.</param>
        private static void ValidateArguments<T>(
            IReadOnlyList<T> before,
            IReadOnlyList<T> after,
            IEqualityComparer<T> comparer,
            int maxEdits)
        {
            if (before == null)
            {
                throw new ArgumentNullException(nameof(before));
            }

            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            if (comparer == null)
            {
                throw new ArgumentNullException(nameof(comparer));
            }

            if (maxEdits < 0)
            {
                throw new ArgumentException("The maximum edit count must be zero or greater, but it is " + maxEdits + ".", nameof(maxEdits));
            }
        }
    }

    /// <summary>
    /// One edit run in a Myers diff: an equal stretch, an inserted element, or a deleted element.
    /// </summary>
    public sealed class SequenceEdit
    {
        /// <summary>
        /// Creates one edit run.
        /// </summary>
        /// <param name="kind">Whether the run is equal, inserted or deleted.</param>
        /// <param name="beforeIndex">The index in the before list the run starts at.</param>
        /// <param name="afterIndex">The index in the after list the run starts at.</param>
        /// <param name="length">How many elements the run covers.</param>
        public SequenceEdit(SequenceEditKind kind, int beforeIndex, int afterIndex, int length)
        {
            Kind = kind;
            BeforeIndex = beforeIndex;
            AfterIndex = afterIndex;
            Length = length;
        }

        /// <summary>The index in the after list the run starts at.</summary>
        public int AfterIndex { get; }

        /// <summary>The index in the before list the run starts at.</summary>
        public int BeforeIndex { get; }

        /// <summary>Whether the run is equal, inserted or deleted.</summary>
        public SequenceEditKind Kind { get; }

        /// <summary>How many elements the run covers.</summary>
        public int Length { get; }
    }

    /// <summary>
    /// The kind of one edit run in a sequence diff.
    /// </summary>
    public enum SequenceEditKind
    {
        /// <summary>No edit kind is set.</summary>
        None = 0,

        /// <summary>The elements are unchanged.</summary>
        Equal,

        /// <summary>The element is present only in the after list.</summary>
        Insert,

        /// <summary>The element is present only in the before list.</summary>
        Delete,
    }
}
