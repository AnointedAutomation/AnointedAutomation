// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// Rune-aware Levenshtein edit distance and its normalized similarity, computed after Unicode NFC normalization
    /// of both inputs.
    /// </summary>
    public static class StringSimilarity
    {
        /// <summary>
        /// Computes the Levenshtein distance between two strings over Unicode scalar values, after normalizing both
        /// strings to <see cref="NormalizationForm.FormC"/>. A surrogate pair counts as one rune.
        /// </summary>
        /// <param name="a">The first string.</param>
        /// <param name="b">The second string.</param>
        /// <param name="ignoreCase">True to compare the Unicode upper-case invariant form of each rune; false to compare exactly.</param>
        /// <returns>The minimum number of insertions, deletions and substitutions that turn one string into the other.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="a"/> or <paramref name="b"/> is null.</exception>
        public static int LevenshteinDistance(string a, string b, bool ignoreCase)
        {
            int[] first = ReadRunes(a, nameof(a), ignoreCase);
            int[] second = ReadRunes(b, nameof(b), ignoreCase);
            return ComputeDistance(first, second);
        }

        /// <summary>
        /// Computes the normalized similarity of two strings: <c>1.0 - distance / max(runeCountA, runeCountB)</c>.
        /// Two empty strings are similar at 1.0, one empty and one non-empty string at 0.0, and identical strings at
        /// 1.0. The result is always in [0, 1].
        /// </summary>
        /// <param name="a">The first string.</param>
        /// <param name="b">The second string.</param>
        /// <param name="ignoreCase">True to compare the Unicode upper-case invariant form of each rune; false to compare exactly.</param>
        /// <returns>The normalized similarity in [0, 1].</returns>
        /// <exception cref="ArgumentNullException"><paramref name="a"/> or <paramref name="b"/> is null.</exception>
        public static double NormalizedSimilarity(string a, string b, bool ignoreCase)
        {
            int[] first = ReadRunes(a, nameof(a), ignoreCase);
            int[] second = ReadRunes(b, nameof(b), ignoreCase);
            return ComputeSimilarity(first, second);
        }

        /// <summary>
        /// Computes the Levenshtein distance of two rune arrays with two rows of dynamic programming, using O(min(n, m))
        /// memory.
        /// </summary>
        /// <param name="first">The first rune array.</param>
        /// <param name="second">The second rune array.</param>
        /// <returns>The edit distance.</returns>
        private static int ComputeDistance(int[] first, int[] second)
        {
            if (first.Length == 0)
            {
                return second.Length;
            }

            if (second.Length == 0)
            {
                return first.Length;
            }

            int[] shorter = first;
            int[] longer = second;
            if (shorter.Length > longer.Length)
            {
                shorter = second;
                longer = first;
            }

            int[] previous = new int[shorter.Length + 1];
            int[] current = new int[shorter.Length + 1];
            for (int j = 0; j <= shorter.Length; j++)
            {
                previous[j] = j;
            }

            for (int i = 1; i <= longer.Length; i++)
            {
                current[0] = i;
                ComputeRow(shorter, previous, current, i, longer[i - 1]);

                int[] swap = previous;
                previous = current;
                current = swap;
            }

            return previous[shorter.Length];
        }

        /// <summary>Fills one row of the edit distance table.</summary>
        /// <param name="shorter">The code points of the shorter string.</param>
        /// <param name="previous">The row above.</param>
        /// <param name="current">Receives the computed row.</param>
        /// <param name="row">The row number.</param>
        /// <param name="rowValue">The code point of the longer string for this row.</param>
        private static void ComputeRow(int[] shorter, int[] previous, int[] current, int row, int rowValue)
        {
            current[0] = row;
            for (int j = 1; j <= shorter.Length; j++)
            {
                int cost = rowValue == shorter[j - 1] ? 0 : 1;
                int deletion = previous[j] + 1;
                int insertion = current[j - 1] + 1;
                int substitution = previous[j - 1] + cost;
                current[j] = Math.Min(Math.Min(deletion, insertion), substitution);
            }
        }

        /// <summary>Computes the normalized edit distance similarity of two code point sequences.</summary>
        /// <param name="first">The first sequence.</param>
        /// <param name="second">The second sequence.</param>
        /// <returns>A value from 0 to 1, where 1 means identical.</returns>
        private static double ComputeSimilarity(int[] first, int[] second)
        {
            int maximum = Math.Max(first.Length, second.Length);
            if (maximum == 0)
            {
                return 1.0;
            }

            if (first.Length == 0 || second.Length == 0)
            {
                return 0.0;
            }

            return 1.0 - ((double)ComputeDistance(first, second) / maximum);
        }

        /// <summary>
        /// Normalizes a string to NFC and reads its runes, upper-casing each rune invariantly when requested.
        /// </summary>
        /// <param name="text">The string to read.</param>
        /// <param name="parameterName">The public parameter name, used in the error message.</param>
        /// <param name="ignoreCase">True to upper-case each rune invariantly.</param>
        /// <returns>The rune values in order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        private static int[] ReadRunes(string text, string parameterName, bool ignoreCase)
        {
            if (object.ReferenceEquals(text, null))
            {
                throw new ArgumentNullException(parameterName);
            }

            string normalized = text.Normalize(NormalizationForm.FormC);
            List<int> values = new List<int>();
            foreach (Rune rune in normalized.EnumerateRunes())
            {
                if (ignoreCase)
                {
                    values.Add(Rune.ToUpperInvariant(rune).Value);
                }
                else
                {
                    values.Add(rune.Value);
                }
            }

            return values.ToArray();
        }
    }
}
