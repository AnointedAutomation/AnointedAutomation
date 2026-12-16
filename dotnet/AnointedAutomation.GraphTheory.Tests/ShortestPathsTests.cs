// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.GraphTheory.Tests
{
    /// <summary>
    /// Unit tests for Dijkstra shortest paths: the cheaper route wins, zero weights work, an unreachable target is null,
    /// negative weights throw, and a source equal to the target has distance zero.
    /// </summary>
    public class ShortestPathsTests
    {
        /// <summary>
        /// Proves that A->B 1, B->D 1 beats A->D 3 with distance 2 and path A, B, D.
        /// </summary>
        [Fact]
        public void CompetingPaths_PicksCheaper()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddVertex("D");
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "D", 1);
            graph.AddEdge("A", "D", 3);

            ShortestPathResult<string>? result = ShortestPaths.Dijkstra(graph, "A", "D");

            Assert.NotNull(result);
            Assert.Equal(2.0, result.Distance);
            Assert.Equal(new string[] { "A", "B", "D" }, result.Path);
        }

        /// <summary>
        /// Proves that zero-weight edges are allowed and found at distance zero.
        /// </summary>
        [Fact]
        public void ZeroWeights_Allowed()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddEdge("A", "B", 0);

            ShortestPathResult<string>? result = ShortestPaths.Dijkstra(graph, "A", "B");

            Assert.NotNull(result);
            Assert.Equal(0.0, result.Distance);
            Assert.Equal(new string[] { "A", "B" }, result.Path);
        }

        /// <summary>
        /// Proves that an unreachable target returns null.
        /// </summary>
        [Fact]
        public void Unreachable_ReturnsNull()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddEdge("A", "B", 1);

            ShortestPathResult<string>? result = ShortestPaths.Dijkstra(graph, "B", "A");

            Assert.Null(result);
        }

        /// <summary>
        /// Proves that any negative edge weight is refused with ArgumentException before the search.
        /// </summary>
        [Fact]
        public void NegativeWeight_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");
            graph.AddVertex("B");
            graph.AddEdge("A", "B", -1);

            Assert.Throws<ArgumentException>(() => ShortestPaths.Dijkstra(graph, "A", "B"));
        }

        /// <summary>
        /// Proves that a source equal to the target returns distance zero and a single-vertex path.
        /// </summary>
        [Fact]
        public void SourceEqualsTarget_ZeroDistance()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");

            ShortestPathResult<string>? result = ShortestPaths.Dijkstra(graph, "A", "A");

            Assert.NotNull(result);
            Assert.Equal(0.0, result.Distance);
            Assert.Equal(new string[] { "A" }, result.Path);
        }

        /// <summary>
        /// Proves that an unknown source or target is refused with ArgumentException.
        /// </summary>
        [Fact]
        public void UnknownVertex_Throws()
        {
            DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
            graph.AddVertex("A");

            Assert.Throws<ArgumentException>(() => ShortestPaths.Dijkstra(graph, "Z", "A"));
            Assert.Throws<ArgumentException>(() => ShortestPaths.Dijkstra(graph, "A", "Z"));
        }
    }
}
