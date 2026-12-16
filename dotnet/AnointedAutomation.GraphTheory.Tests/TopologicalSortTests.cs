// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.GraphTheory.Tests
{
    /// <summary>
    /// Unit tests for the graph topological sort: a DAG orders every edge forward, disconnected vertices keep insertion
    /// order, and cycles and self-loops are reported.
    /// </summary>
    public class TopologicalSortTests
    {
        /// <summary>
        /// Proves that every edge u->v has u before v and that A->B, A->C orders as A, B, C.
        /// </summary>
        [Fact]
        public void Dag_ValidOrder()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddVertex("C");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("A", "C", 1);

            TopologicalSortResult<string> result = TopologicalSort.Sort(graph);

            Assert.True(result.IsAcyclic);
            Assert.Equal(new string[] { "A", "B", "C" }, result.Order);
            Assert.Empty(result.Cycle);
            Dictionary<string, int> positions = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < result.Order.Count; i++)
            {
                positions.Add(result.Order[i], i);
            }

            Assert.True(positions["A"] < positions["B"]);
            Assert.True(positions["A"] < positions["C"]);
        }

        /// <summary>
        /// Proves that disconnected vertices are all included and keep insertion order.
        /// </summary>
        [Fact]
        public void Disconnected_AllIncludedInInsertionOrder()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("B");
            graph.AddVertex("A");
            graph.AddVertex("C");
            graph.AddEdge("A", "C", 1);

            TopologicalSortResult<string> result = TopologicalSort.Sort(graph);

            Assert.True(result.IsAcyclic);
            Assert.Equal(new string[] { "B", "A", "C" }, result.Order);
        }

        /// <summary>
        /// Proves that A->B->C->A plus D reports a cycle and keeps D out of it.
        /// </summary>
        [Fact]
        public void Cycle_ReturnsCycleVertices()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddVertex("C");
            graph.AddVertex("D");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "C", 1);
            graph.AddEdge("C", "A", 1);

            TopologicalSortResult<string> result = TopologicalSort.Sort(graph);

            Assert.False(result.IsAcyclic);
            Assert.Empty(result.Order);
            Assert.Equal(3, result.Cycle.Count);
            Assert.Contains("A", result.Cycle);
            Assert.Contains("B", result.Cycle);
            Assert.Contains("C", result.Cycle);
            for (int i = 0; i < result.Cycle.Count; i++)
            {
                string current = result.Cycle[i];
                string next = result.Cycle[(i + 1) % result.Cycle.Count];
                bool follows = (string.Equals(current, "A", StringComparison.Ordinal)
                    && string.Equals(next, "B", StringComparison.Ordinal))
                    || (string.Equals(current, "B", StringComparison.Ordinal)
                    && string.Equals(next, "C", StringComparison.Ordinal))
                    || (string.Equals(current, "C", StringComparison.Ordinal)
                    && string.Equals(next, "A", StringComparison.Ordinal));
                Assert.True(follows);
            }
        }

        /// <summary>
        /// Proves that a self-loop is reported as a cycle of one vertex.
        /// </summary>
        [Fact]
        public void SelfLoop_CycleOfOne()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddEdge("A", "A", 1);

            TopologicalSortResult<string> result = TopologicalSort.Sort(graph);

            Assert.False(result.IsAcyclic);
            Assert.Empty(result.Order);
            Assert.Equal(new string[] { "A" }, result.Cycle);
        }
    }
}
