// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Text;

/// <summary>
/// Computes the Levenshtein edit distance between two strings, bounded by a maximum edit count.
/// Returns the actual distance if it is ≤ maxDistance, otherwise returns maxDistance + 1.
/// </summary>
public static class EditDistance
{
    /// <summary>
    /// Computes the Levenshtein edit distance between two strings, bounded by maxDistance.
    /// </summary>
    /// <param name="left">The first string.</param>
    /// <param name="right">The second string.</param>
    /// <param name="maxDistance">The maximum number of edits allowed. Must be non-negative.</param>
    /// <returns>The Levenshtein distance, or maxDistance + 1 if the distance exceeds maxDistance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="left"/> or <paramref name="right"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="maxDistance"/> is negative.</exception>
    [Algorithm(
        "levenshtein-bounded",
        "Compute the Levenshtein edit distance between two strings, with a bound on the number of edits.",
        "left (string), right (string), maxDistance (int >= 0)",
        "int in [0, maxDistance] or maxDistance + 1 if unbounded",
        "levenshtein-bounded \"kitten\" \"sitting\" 10 => 3")]
    public static int LevenshteinBounded(string left, string right, int maxDistance)
    {
        if (left == null)
            throw new ArgumentNullException(nameof(left));
        if (right == null)
            throw new ArgumentNullException(nameof(right));
        if (maxDistance < 0)
            throw new ArgumentException("maxDistance must be non-negative.", nameof(maxDistance));

        if (left.Length == 0) return RightLengthBounded(right.Length, maxDistance);
        if (right.Length == 0) return LeftLengthBounded(left.Length, maxDistance);

        int n = left.Length;
        int m = right.Length;
        int[] prev = new int[n + 1];
        int[] curr = new int[n + 1];

        for (int i = 0; i <= n; i++) prev[i] = i;

        for (int j = 1; j <= m; j++)
        {
            curr[0] = j;
            for (int i = 1; i <= n; i++)
            {
                int cost = Cost(left, right, i - 1, j - 1);
                int delete = prev[i] + 1;
                int insert = curr[i - 1] + 1;
                int substitute = prev[i - 1] + cost;
                curr[i] = Min(Min(delete, insert), substitute);
            }

            // Early termination: if the minimum value in the current row exceeds maxDistance,
            // the true distance must exceed maxDistance.
            if (MinRow(curr) > maxDistance) return maxDistance + 1;

            (prev, curr) = (curr, prev);
        }

        return prev[n];
    }

    private static int Cost(string left, string right, int i, int j)
    {
        // Use string.Equals for ordinal comparison to satisfy AA0002.
        return string.Equals(left[i].ToString(), right[j].ToString(), StringComparison.Ordinal) ? 0 : 1;
    }

    private static int LeftLengthBounded(int length, int maxDistance) => length > maxDistance ? maxDistance + 1 : length;

    private static int Min(int a, int b) => a < b ? a : b;

    private static int MinRow(int[] row)
    {
        int min = row[0];
        for (int i = 1; i < row.Length; i++)
        {
            if (row[i] < min) min = row[i];
        }
        return min;
    }

    private static int RightLengthBounded(int length, int maxDistance) => length > maxDistance ? maxDistance + 1 : length;
}