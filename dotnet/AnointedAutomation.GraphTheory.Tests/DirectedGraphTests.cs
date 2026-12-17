// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.GraphTheory.Tests
{
    /// <summary>
    /// Unit tests for the directed graph: insertion order is kept and invalid vertices, duplicate edges and bad weights
    /// are refused.
    /// </summary>
    public class DirectedGraphTests
    {

        /// <summary>
        /// Proves that a second edge with the same ends is refused with ArgumentException.
        /// </summary>
        [Fact]
        public void AddEdge_Duplicate_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddEdge("A", "B", 1);
            Assert.Throws<ArgumentException>(() => graph.AddEdge("A", "B", 2));
        }

        /// <summary>
        /// Proves that a NaN edge weight is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void AddEdge_NaNWeight_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.AddEdge("A", "B", double.PositiveInfinity));
        }

        /// <summary>
        /// Proves that vertices and outgoing edges keep insertion order and that self-loops are allowed.
        /// </summary>
        [Fact]
        public void AddEdge_SelfLoop_KeepsInsertionOrder()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("A", "A", 0);
            Assert.Equal(new string[] { "A", "B" }, graph.Vertices);
            Assert.True(graph.ContainsVertex("B"));
            Assert.False(graph.ContainsVertex("C"));
            Assert.Equal(2, graph.OutEdges("A").Count);
            Assert.Equal("B", graph.OutEdges("A")[0].To);
            Assert.Equal("A", graph.OutEdges("A")[1].To);
        }
        /// <summary>
        /// Proves that adding an edge from or to an unknown vertex is refused with ArgumentException.
        /// </summary>
        [Fact]
        public void AddEdge_UnknownVertex_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            Assert.Throws<ArgumentException>(() => graph.AddEdge("A", "B", 1));
            Assert.Throws<ArgumentException>(() => graph.AddEdge("B", "A", 1));
        }

        /// <summary>
        /// Proves that adding the same vertex twice is refused with ArgumentException.
        /// </summary>
        [Fact]
        public void AddVertex_Duplicate_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            Assert.Throws<ArgumentException>(() => graph.AddVertex("A"));
        }
    }
}
