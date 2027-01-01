// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Graphs
{
    /// <summary>
    /// Labels the connected components of an undirected graph whose edges are pairwise "same as" evidence, using
    /// union-find with path compression and union by rank.
    /// </summary>
    public static class DisjointSet
    {
        /// <summary>
        /// Labels every item with the smallest item id in its component, so equal items share a label and separate
        /// components never do.
        /// </summary>
        /// <param name="itemCount">The number of items, from 0 to <see cref="int.MaxValue"/>.</param>
        /// <param name="pairA">The first id of each "same as" pair, in declaration order.</param>
        /// <param name="pairB">The second id of each "same as" pair, the same length as <paramref name="pairA"/>; ids between 0 and <paramref name="itemCount"/> - 1.</param>
        /// <returns>An <c>int[]</c> of length <paramref name="itemCount"/> whose entry at each item is the smallest id in that item's component.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="itemCount"/> is negative, or an id is outside the items.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="pairA"/> or <paramref name="pairB"/> is null.</exception>
        /// <exception cref="ArgumentException">The pair arrays have different lengths.</exception>
        [Algorithm(
            "disjoint-set-component-labels",
            "Cluster items linked by pairwise same-as evidence: duplicates, merges and union-find groups.",
            "itemCount (int >= 0), pairA (int[]), pairB (int[] same length; ids between 0 and itemCount - 1)",
            "int[] label of length itemCount; each entry is the smallest item id in that item's component",
            "disjoint-set-component-labels 5 [0,1,3] [1,2,4] => [0,0,0,3,3]")]
        public static int[] ComponentLabels(int itemCount, int[] pairA, int[] pairB)
        {
            ValidateInput(itemCount, pairA, pairB);

            int[] parent = new int[itemCount];
            int[] rank = new int[itemCount];
            int[] minimum = new int[itemCount];
            for (int i = 0; i < itemCount; i++)
            {
                parent[i] = i;
                rank[i] = 0;
                minimum[i] = i;
            }

            for (int e = 0; e < pairA.Length; e++)
            {
                Union(parent, rank, minimum, pairA[e], pairB[e]);
            }

            int[] labels = new int[itemCount];
            for (int i = 0; i < itemCount; i++)
            {
                labels[i] = minimum[Find(parent, i)];
            }

            return labels;
        }

        /// <summary>
        /// Finds the root of an item and compresses the path by pointing every item on the walk at the root, so
        /// later finds stay short.
        /// </summary>
        /// <param name="parent">The parent of each item, pointing at the root of its component.</param>
        /// <param name="item">The id to find the root of.</param>
        /// <returns>The root of the item's component.</returns>
        private static int Find(int[] parent, int item)
        {
            if (parent[item] == item)
            {
                return item;
            }

            parent[item] = Find(parent, parent[item]);
            return parent[item];
        }

        /// <summary>
        /// Joins the components of two ids and keeps the smallest id of the merged component.
        /// </summary>
        /// <param name="parent">The parent of each item, pointing at the root of its component.</param>
        /// <param name="rank">The approximate rank of each root.</param>
        /// <param name="minimum">The smallest id of each root's component.</param>
        /// <param name="first">The first id.</param>
        /// <param name="second">The second id.</param>
        private static void Union(int[] parent, int[] rank, int[] minimum, int first, int second)
        {
            int firstRoot = Find(parent, first);
            int secondRoot = Find(parent, second);
            if (firstRoot == secondRoot)
            {
                return;
            }

            if (rank[firstRoot] < rank[secondRoot])
            {
                int temporary = firstRoot;
                firstRoot = secondRoot;
                secondRoot = temporary;
            }

            parent[secondRoot] = firstRoot;
            if (rank[firstRoot] == rank[secondRoot])
            {
                rank[firstRoot]++;
            }

            minimum[firstRoot] = Math.Min(minimum[firstRoot], minimum[secondRoot]);
        }

        /// <summary>
        /// Refuses a negative count, a null pair array, a length mismatch and an id outside the items.
        /// </summary>
        /// <param name="itemCount">The number of items.</param>
        /// <param name="pairA">The first id of each pair.</param>
        /// <param name="pairB">The second id of each pair.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="itemCount"/> is negative, or an id is outside the items.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="pairA"/> or <paramref name="pairB"/> is null.</exception>
        /// <exception cref="ArgumentException">The pair arrays have different lengths.</exception>
        private static void ValidateInput(int itemCount, int[] pairA, int[] pairB)
        {
            if (itemCount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(itemCount),
                    "The item count must be zero or more, but it is " + itemCount + ".");
            }

            if (pairA == null)
            {
                throw new ArgumentNullException(nameof(pairA));
            }

            if (pairB == null)
            {
                throw new ArgumentNullException(nameof(pairB));
            }

            if (pairA.Length != pairB.Length)
            {
                throw new ArgumentException(
                    "The pair arrays must be the same length, but pairA has " + pairA.Length
                    + " values and pairB has " + pairB.Length + " values.",
                    nameof(pairB));
            }

            for (int e = 0; e < pairA.Length; e++)
            {
                if (pairA[e] < 0 || pairA[e] >= itemCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(pairA),
                        "The first id at pair " + e + " must be between 0 and " + (itemCount - 1)
                        + ", but it is " + pairA[e] + ".");
                }

                if (pairB[e] < 0 || pairB[e] >= itemCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(pairB),
                        "The second id at pair " + e + " must be between 0 and " + (itemCount - 1)
                        + ", but it is " + pairB[e] + ".");
                }
            }
        }
    }
}