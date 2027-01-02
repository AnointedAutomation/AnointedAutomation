// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The determinism rules of the gate: the suite runs in random order 3 to 10 times, and every run must be
    /// green.
    /// </summary>
    internal static class Determinism
    {
        /// <summary>
        /// The largest number of runs the gate accepts.
        /// </summary>
        public const int MaxRunCount = 10;

        /// <summary>
        /// The smallest number of runs the gate accepts.
        /// </summary>
        public const int MinRunCount = 3;

        /// <summary>
        /// Proves a run count is inside the 3 to 10 window.
        /// </summary>
        /// <param name="count">The number of runs.</param>
        /// <returns>True when the count is between 3 and 10.</returns>
        public static bool IsValidRunCount(int count)
        {
            return count >= MinRunCount && count <= MaxRunCount;
        }

        /// <summary>
        /// Shuffles a list with a seeded random, so the same seed gives the same order and a different seed can
        /// give another.
        /// </summary>
        /// <param name="items">The items to shuffle.</param>
        /// <param name="seed">The seed.</param>
        /// <returns>The shuffled items.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="seed"/> is below 0.</exception>
        public static T[] Shuffle<T>(IReadOnlyList<T> items, int seed)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (seed < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seed), "The seed must not be below 0.");
            }

            List<T> copy = new List<T>(items);
            ulong state = (ulong)seed + 0x9E3779B97F4A7C15UL;
            for (int index = copy.Count - 1; index > 0; index--)
            {
                state ^= state << 13;
                state ^= state >> 7;
                state ^= state << 17;
                int swap = (int)(state % (ulong)(index + 1));
                T temp = copy[index];
                copy[index] = copy[swap];
                copy[swap] = temp;
            }

            return copy.ToArray();
        }
    }
}
