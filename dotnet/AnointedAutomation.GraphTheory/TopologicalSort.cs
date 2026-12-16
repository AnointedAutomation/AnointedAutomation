// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// Orders the vertices of a directed graph so every edge points forward, or names a cycle when ordering fails.
    /// </summary>
    public static class TopologicalSort
    {
        /// <summary>
        /// Sorts the graph by calling the shared stable topological sort in AnointedAutomation.Algorithms and mapping
        /// the resulting indexes back to vertices.
        /// </summary>
        /// <typeparam name="TVertex">The vertex type.</typeparam>
        /// <param name="graph">The graph to order.</param>
        /// <returns>An acyclic order of every vertex, or a cycle when the graph is cyclic.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/> is null.</exception>
        public static TopologicalSortResult<TVertex> Sort<TVertex>(DirectedGraph<TVertex> graph)
            where TVertex : notnull
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            IReadOnlyList<TVertex> vertices = graph.Vertices;
            Dictionary<TVertex, int> indexes = new Dictionary<TVertex, int>(graph.Comparer);
            for (int i = 0; i < vertices.Count; i++)
            {
                indexes.Add(vertices[i], i);
            }

            List<int> edgeFrom = new List<int>();
            List<int> edgeTo = new List<int>();
            for (int i = 0; i < vertices.Count; i++)
            {
                IReadOnlyList<Edge<TVertex>> edges = graph.OutEdges(vertices[i]);
                for (int e = 0; e < edges.Count; e++)
                {
                    edgeFrom.Add(i);
                    edgeTo.Add(indexes[edges[e].To]);
                }
            }

            int[] order;
            int[] cycle;
            bool acyclic = global::AnointedAutomation.Algorithms.Graphs.TopologicalSort.TryStableOrder(
                vertices.Count,
                edgeFrom.ToArray(),
                edgeTo.ToArray(),
                out order,
                out cycle);
            if (acyclic)
            {
                List<TVertex> ordered = new List<TVertex>(order.Length);
                for (int i = 0; i < order.Length; i++)
                {
                    ordered.Add(vertices[order[i]]);
                }

                return new TopologicalSortResult<TVertex>(true, ordered.AsReadOnly(), Array.Empty<TVertex>());
            }

            List<TVertex> cycleVertices = new List<TVertex>(cycle.Length);
            for (int i = 0; i < cycle.Length; i++)
            {
                cycleVertices.Add(vertices[cycle[i]]);
            }

            return new TopologicalSortResult<TVertex>(false, Array.Empty<TVertex>(), cycleVertices.AsReadOnly());
        }
    }
}
