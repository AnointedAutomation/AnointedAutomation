// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Graphs;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the disjoint-set component labels: transitive links share the smallest id, pair order and
    /// self-links do not change the result, and invalid input throws instead of inventing a label.
    /// </summary>
    public class DisjointSetTests
    {

        /// <summary>
        /// Proves the assumption that transitive "same as" links form one component per cluster and that the label
        /// is the smallest id, so the pairs (0,1),(1,2),(3,4) give the clusters {0,1,2} and {3,4}.
        /// </summary>
        [Fact]
        public void ComponentLabels_ConnectedClusters_ReturnsMinimumLabelPerCluster()
        {
            int[] labels = DisjointSet.ComponentLabels(
                5,
                new int[] { 0, 1, 3 },
                new int[] { 1, 2, 4 });

            Assert.Equal(new int[] { 0, 0, 0, 3, 3 }, labels);
        }

        /// <summary>
        /// Proves the assumption that an id outside the items has no component, so the call refuses it instead of
        /// writing a label for a nonexistent item; both the first and the second id are checked.
        /// </summary>
        [Fact]
        public void ComponentLabels_IdOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DisjointSet.ComponentLabels(2, new int[] { 0 }, new int[] { 2 }));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => DisjointSet.ComponentLabels(2, new int[] { 1 }, new int[] { 2 }));
        }

        /// <summary>
        /// Proves the assumption that mismatched pair arrays would leave each pair ambiguous, so the call refuses
        /// the evidence rather than guessing which id belongs to which pair.
        /// </summary>
        [Fact]
        public void ComponentLabels_LengthMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => DisjointSet.ComponentLabels(3, new int[] { 0 }, new int[] { 0, 1 }));
        }

        /// <summary>
        /// Proves the assumption that a negative item count cannot describe a valid collection of components, so
        /// the call fails before reading any evidence.
        /// </summary>
        [Fact]
        public void ComponentLabels_NegativeItemCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DisjointSet.ComponentLabels(-1, Array.Empty<int>(), Array.Empty<int>()));
        }

        /// <summary>
        /// Proves the assumption that with no links every item is its own singleton component, so each label is
        /// the item's own id.
        /// </summary>
        [Fact]
        public void ComponentLabels_NoPairs_ReturnsIdentityLabels()
        {
            int[] labels = DisjointSet.ComponentLabels(
                5,
                Array.Empty<int>(),
                Array.Empty<int>());

            Assert.Equal(new int[] { 0, 1, 2, 3, 4 }, labels);
        }

        /// <summary>
        /// Proves the assumption that a null pair array carries no evidence at all, so the call refuses it with
        /// the parameter name instead of treating it as empty.
        /// </summary>
        [Fact]
        public void ComponentLabels_NullPairArray_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => DisjointSet.ComponentLabels(3, null!, new int[] { 0, 1, 2 }));

            Assert.Throws<ArgumentNullException>(
                () => DisjointSet.ComponentLabels(3, new int[] { 0, 1, 2 }, null!));
        }

        /// <summary>
        /// Proves the assumption that a self-link is already true for the item, so joining it with itself is a
        /// no-op and leaves its label as its own id.
        /// </summary>
        [Fact]
        public void ComponentLabels_SelfPair_LeavesItemUnchanged()
        {
            int[] labels = DisjointSet.ComponentLabels(
                3,
                new int[] { 0 },
                new int[] { 0 });

            Assert.Equal(new int[] { 0, 1, 2 }, labels);
        }

        /// <summary>
        /// Proves the assumption that the union-find result depends on the connected components and not on the
        /// order of the evidence, so the pairs (4,3),(3,0) give the same labels as (0,3),(3,4).
        /// </summary>
        [Fact]
        public void ComponentLabels_UnsortedPairs_ReturnsSameComponents()
        {
            int[] labels = DisjointSet.ComponentLabels(
                5,
                new int[] { 4, 3 },
                new int[] { 3, 0 });

            Assert.Equal(new int[] { 0, 1, 2, 0, 0 }, labels);
        }

        /// <summary>
        /// Proves the assumption that zero items form the empty collection of components, so the result is empty
        /// rather than a throw or a placeholder label.
        /// </summary>
        [Fact]
        public void ComponentLabels_ZeroItems_ReturnsEmpty()
        {
            int[] labels = DisjointSet.ComponentLabels(
                0,
                Array.Empty<int>(),
                Array.Empty<int>());

            Assert.Empty(labels);
        }
    }
}