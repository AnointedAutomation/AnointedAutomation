// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Graphs;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the shared stable topological sort: a diamond orders stably, a cycle is reported, and bad arrays
    /// throw.
    /// </summary>
    public class TopologicalSortTests
    {

        /// <summary>
        /// Proves that branches that feed a dead-end chain downstream of a cycle still report the cycle instead of
        /// failing or looping.
        /// </summary>
        [Fact]
        public void TryStableOrder_CycleWithDeadEndChain_ReturnsCycle()
        {
            int[] order;
            int[] cycle;
            bool acyclic = TopologicalSort.TryStableOrder(
                7,
                new int[] { 4, 5, 4, 4, 4, 0, 1, 2, 3 },
                new int[] { 5, 4, 0, 1, 2, 3, 3, 3, 6 },
                out order,
                out cycle);

            Assert.False(acyclic);
            Assert.Empty(order);
            Assert.Equal(new int[] { 4, 5 }, cycle);
        }

        /// <summary>
        /// Proves that a loop reports its nodes in edge order without repeating the first, and leaves the order empty.
        /// </summary>
        [Fact]
        public void TryStableOrder_Cycle_ReturnsCycle()
        {
            int[] order;
            int[] cycle;
            bool acyclic = TopologicalSort.TryStableOrder(
                3,
                new int[] { 0, 1, 2 },
                new int[] { 1, 2, 1 },
                out order,
                out cycle);

            Assert.False(acyclic);
            Assert.Empty(order);
            Assert.Equal(new int[] { 1, 2 }, cycle);
        }
        /// <summary>
        /// Proves that a four-node diamond orders with every prerequisite first and the lowest ready node first.
        /// </summary>
        [Fact]
        public void TryStableOrder_Diamond_ReturnsStableOrder()
        {
            int[] order;
            int[] cycle;
            bool acyclic = TopologicalSort.TryStableOrder(
                4,
                new int[] { 0, 0, 1, 2 },
                new int[] { 1, 2, 3, 3 },
                out order,
                out cycle);

            Assert.True(acyclic);
            Assert.Equal(new int[] { 0, 1, 2, 3 }, order);
            Assert.Empty(cycle);
        }

        /// <summary>
        /// Proves that zero nodes return true with an empty order and an empty cycle.
        /// </summary>
        [Fact]
        public void TryStableOrder_Empty_ReturnsTrueEmpty()
        {
            int[] order;
            int[] cycle;
            bool acyclic = TopologicalSort.TryStableOrder(
                0,
                Array.Empty<int>(),
                Array.Empty<int>(),
                out order,
                out cycle);

            Assert.True(acyclic);
            Assert.Empty(order);
            Assert.Empty(cycle);
        }

        /// <summary>
        /// Proves that an edge index outside the nodes is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void TryStableOrder_IndexOutOfRange_Throws()
        {
            int[] order;
            int[] cycle;
            Assert.Throws<ArgumentOutOfRangeException>(
                () => TopologicalSort.TryStableOrder(2, new int[] { 0 }, new int[] { 2 }, out order, out cycle));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => TopologicalSort.TryStableOrder(2, new int[] { -1 }, new int[] { 0 }, out order, out cycle));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => TopologicalSort.TryStableOrder(-1, Array.Empty<int>(), Array.Empty<int>(), out order, out cycle));
        }

        /// <summary>
        /// Proves that arrays of different lengths are refused with ArgumentException.
        /// </summary>
        [Fact]
        public void TryStableOrder_LengthMismatch_Throws()
        {
            int[] order;
            int[] cycle;
            Assert.Throws<ArgumentException>(
                () => TopologicalSort.TryStableOrder(2, new int[] { 0 }, new int[] { 1, 0 }, out order, out cycle));
        }

        /// <summary>
        /// Proves that null arrays are refused with ArgumentNullException.
        /// </summary>
        [Fact]
        public void TryStableOrder_NullArray_Throws()
        {
            int[] order;
            int[] cycle;
            Assert.Throws<ArgumentNullException>(
                () => TopologicalSort.TryStableOrder(0, null!, Array.Empty<int>(), out order, out cycle));
            Assert.Throws<ArgumentNullException>(
                () => TopologicalSort.TryStableOrder(0, Array.Empty<int>(), null!, out order, out cycle));
        }

        /// <summary>
        /// Proves that a self-loop is reported as a cycle of one node.
        /// </summary>
        [Fact]
        public void TryStableOrder_SelfLoop_CycleOfOne()
        {
            int[] order;
            int[] cycle;
            bool acyclic = TopologicalSort.TryStableOrder(
                1,
                new int[] { 0 },
                new int[] { 0 },
                out order,
                out cycle);

            Assert.False(acyclic);
            Assert.Empty(order);
            Assert.Equal(new int[] { 0 }, cycle);
        }
    }
}
