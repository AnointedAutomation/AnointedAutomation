// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.GraphTheory.Tests
{
    /// <summary>
    /// Unit tests for graph traversal: neighbor insertion order sets the visit order, cycles visit each vertex once,
    /// and an unknown start is refused.
    /// </summary>
    public class GraphTraversalTests
    {
        /// <summary>
        /// Proves that breadth-first traversal follows insertion order: A->B, A->C, B->D gives A, B, C, D.
        /// </summary>
        [Fact]
        public void BreadthFirst_InsertionOrder()
        {
            DirectedGraph<string> graph = BuildSample();
            Assert.Equal(new string[] { "A", "B", "C", "D" }, GraphTraversal.BreadthFirst(graph, "A"));
        }

        /// <summary>
        /// Proves that both traversals visit every reachable vertex once even when the graph has a cycle.
        /// </summary>
        [Fact]
        public void Cycle_EachVertexOnce()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddVertex("C");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "C", 1);
            graph.AddEdge("C", "A", 1);

            Assert.Equal(new string[] { "A", "B", "C" }, GraphTraversal.BreadthFirst(graph, "A"));
            Assert.Equal(new string[] { "A", "B", "C" }, GraphTraversal.DepthFirst(graph, "A"));
        }

        /// <summary>
        /// Proves that depth-first traversal follows insertion order: A->B, A->C, B->D gives A, B, D, C.
        /// </summary>
        [Fact]
        public void DepthFirst_InsertionOrder()
        {
            DirectedGraph<string> graph = BuildSample();
            Assert.Equal(new string[] { "A", "B", "D", "C" }, GraphTraversal.DepthFirst(graph, "A"));
        }

        /// <summary>
        /// Proves that a start vertex outside the graph is refused by both traversals with ArgumentException.
        /// </summary>
        [Fact]
        public void UnknownStart_Throws()
        {
            DirectedGraph<string> graph = BuildSample();
            Assert.Throws<ArgumentException>(() => GraphTraversal.BreadthFirst(graph, "Z"));
            Assert.Throws<ArgumentException>(() => GraphTraversal.DepthFirst(graph, "Z"));
        }

        /// <summary>
        /// Builds the sample graph A->B, A->C, B->D.
        /// </summary>
        /// <returns>The graph.</returns>
        private static DirectedGraph<string> BuildSample()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddVertex("C");
            graph.AddVertex("D");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("A", "C", 1);
            graph.AddEdge("B", "D", 1);
            return graph;
        }
    }
}
