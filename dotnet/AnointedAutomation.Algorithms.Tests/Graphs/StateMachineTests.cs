// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Graphs;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests.Graphs
{
    /// <summary>
    /// Unit tests for reachable states in a state machine graph.
    /// </summary>
    public class StateMachineTests
    {
        /// <summary>
        /// Proves that from start 0 with edges 0->1, 1->2, the reachable states are [0,1,2].
        /// </summary>
        [Fact]
        public void ReachableStates_BasicChain_ReturnsChain()
        {
            int[] result = StateMachine.ReachableStates(
                4,
                new int[] { 0, 1 },
                new int[] { 1, 2 },
                0);

            Assert.Equal(new int[] { 0, 1, 2 }, result);
        }

        /// <summary>
        /// Proves that from start 1 with edges 0->1, 1->0, the reachable states are [0,1].
        /// </summary>
        [Fact]
        public void ReachableStates_CyclicGraph_ReturnsCycle()
        {
            int[] result = StateMachine.ReachableStates(
                2,
                new int[] { 0, 1 },
                new int[] { 1, 0 },
                1);

            Assert.Equal(new int[] { 0, 1 }, result);
        }

        /// <summary>
        /// Proves that an edge with a target outside [0, stateCount) throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void ReachableStates_EdgeTargetOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StateMachine.ReachableStates(
                    3,
                    new int[] { 0 },
                    new int[] { 5 },
                    0));
        }

        /// <summary>
        /// Proves that stateCount < 1 throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void ReachableStates_InvalidStateCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StateMachine.ReachableStates(
                    0,
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    0));
        }

        /// <summary>
        /// Proves that mismatched transition array lengths throw ArgumentException.
        /// </summary>
        [Fact]
        public void ReachableStates_LengthMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => StateMachine.ReachableStates(
                    3,
                    new int[] { 0 },
                    new int[] { 1, 0 },
                    0));
        }

        /// <summary>
        /// Proves that from start 2 with no edges, only the start state is reachable.
        /// </summary>
        [Fact]
        public void ReachableStates_NoEdges_ReturnsStartOnly()
        {
            int[] result = StateMachine.ReachableStates(
                3,
                Array.Empty<int>(),
                Array.Empty<int>(),
                2);

            Assert.Equal(new int[] { 2 }, result);
        }

        /// <summary>
        /// Proves that null transitionFrom throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void ReachableStates_NullTransitionFrom_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => StateMachine.ReachableStates(
                    3,
                    null!,
                    Array.Empty<int>(),
                    0));
        }

        /// <summary>
        /// Proves that null transitionTo throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void ReachableStates_NullTransitionTo_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => StateMachine.ReachableStates(
                    3,
                    Array.Empty<int>(),
                    null!,
                    0));
        }

        /// <summary>
        /// Proves that start state outside [0, stateCount) throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void ReachableStates_StartOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => StateMachine.ReachableStates(
                    3,
                    Array.Empty<int>(),
                    Array.Empty<int>(),
                    5));
        }

        /// <summary>
        /// Proves that from start 2 with edges 2->3, 3->4, the reachable states are [2,3,4].
        /// </summary>
        [Fact]
        public void ReachableStates_StartWithDownstream_ReturnsDownstream()
        {
            int[] result = StateMachine.ReachableStates(
                5,
                new int[] { 0, 2, 3 },
                new int[] { 1, 3, 4 },
                2);

            Assert.Equal(new int[] { 2, 3, 4 }, result);
        }
    }
}