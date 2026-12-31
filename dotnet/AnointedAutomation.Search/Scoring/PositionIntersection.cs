// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/query/phrase_query/phrase_scorer.rs (intersection_exists,
// intersection_count_with_slop) and Apache Lucene lucene/core/src/java/org/apache/lucene/search/SloppyPhraseMatcher.java
// (slop as allowed position distance). Translated from Rust and Java to C#.

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Search.Scoring
{
    /// <summary>Phrase and proximity checks over sorted position lists.</summary>
    public static class PositionIntersection
    {

        /// <summary>True when some position of <paramref name="second"/> follows one of <paramref name="first"/>
        /// by 1 to <paramref name="maxGap"/> positions.</summary>
        /// <param name="first">Sorted positions of the leading term.</param>
        /// <param name="second">Sorted positions of the following term.</param>
        /// <param name="maxGap">The largest allowed difference between the two positions.</param>
        /// <returns><c>true</c> if some position of <paramref name="second"/> follows one of <paramref name="first"/> within the gap.</returns>
        public static bool Follows(int[] first, int[] second, int maxGap)
        {
            for (int x = 0; x < first.Length; x++)
            {
                int next = FirstAtLeast(second, first[x] + 1);
                if (next >= 0 && next - first[x] <= maxGap)
                {
                    return true;
                }
            }
            return false;
        }
        /// <summary>True when the sorted arrays share a value (tantivy intersection_exists).</summary>
        /// <param name="left">The first sorted list.</param>
        /// <param name="right">The second sorted list.</param>
        /// <returns><c>true</c> if the two lists share a value.</returns>
        public static bool IntersectionExists(int[] left, int[] right)
        {
            int l = 0;
            int r = 0;
            while (l < left.Length && r < right.Length)
            {
                int c = left[l].CompareTo(right[r]);
                if (c < 0) { l++; }
                else if (c == 0) { return true; }
                else { r++; }
            }
            return false;
        }

        /// <summary>True when the terms occur in order, term i at position p + i (within <paramref name="slop"/>
        /// extra positions per gap). positions[i] are the sorted positions of the i-th phrase term.</summary>
        /// <param name="positions">The sorted positions of each phrase term, in phrase order.</param>
        /// <param name="slop">The number of other positions allowed between neighboring terms.</param>
        /// <returns><c>true</c> if the terms occur in order within the slop.</returns>
        public static bool PhraseMatches(IReadOnlyList<int[]> positions, int slop)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }
            if (slop < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slop));
            }
            if (positions.Count == 0)
            {
                return false;
            }
            return positions[0].Any(start => Extend(positions, 1, start, slop));
        }

        /// <summary>Backtracking extension: some position of term i lies 1 to slop + 1 after prev.</summary>
        /// <param name="positions">The sorted positions of each phrase term.</param>
        /// <param name="i">The index of the term to place next.</param>
        /// <param name="prev">The position of the previous term.</param>
        /// <param name="slop">The number of other positions allowed between neighboring terms.</param>
        /// <returns><c>true</c> if the remaining terms can all be placed.</returns>
        private static bool Extend(IReadOnlyList<int[]> positions, int i, int prev, int slop)
        {
            if (i == positions.Count)
            {
                return true;
            }
            int[] list = positions[i];
            int lo = FirstIndexAtLeast(list, prev + 1);
            for (int k = lo; k < list.Length && list[k] - prev - 1 <= slop; k++)
            {
                if (Extend(positions, i + 1, list[k], slop))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Finds the first value not smaller than a given one.</summary>
        /// <param name="sorted">The values in ascending order.</param>
        /// <param name="value">The lower bound.</param>
        /// <returns>That value, or -1 when all are smaller.</returns>
        private static int FirstAtLeast(int[] sorted, int value)
        {
            int index = FirstIndexAtLeast(sorted, value);
            return index < sorted.Length ? sorted[index] : -1;
        }

        /// <summary>Binary searches for the first value not smaller than a given one.</summary>
        /// <param name="sorted">The values in ascending order.</param>
        /// <param name="value">The lower bound.</param>
        /// <returns>Its index, or the length of the array when all are smaller.</returns>
        private static int FirstIndexAtLeast(int[] sorted, int value)
        {
            int lo = 0;
            int hi = sorted.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (sorted[mid] < value) { lo = mid + 1; } else { hi = mid; }
            }
            return lo;
        }
    }
}
