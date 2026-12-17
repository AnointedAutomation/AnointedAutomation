// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// A directed graph with insertion-ordered vertices and neighbors. Model an undirected graph by adding both edge
    /// directions.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    public sealed class DirectedGraph<TVertex>
        where TVertex : notnull
    {
        /// <summary>The vertex looked up by itself, mapped to its insertion index.</summary>
        private readonly Dictionary<TVertex, int> indexes;

        /// <summary>The outgoing edges per vertex in insertion order, matched to <see cref="vertices"/>.</summary>
        private readonly List<List<Edge<TVertex>>> outgoing;

        /// <summary>The targets of the outgoing edges per vertex, matched to <see cref="vertices"/>.</summary>
        private readonly List<HashSet<TVertex>> targets;

        /// <summary>The vertices in insertion order.</summary>
        private readonly List<TVertex> vertices;

        /// <summary>
        /// Creates an empty graph that compares vertices with the given comparer.
        /// </summary>
        /// <param name="comparer">The comparer that decides when two vertices are equal.</param>
        /// <exception cref="ArgumentNullException"><paramref name="comparer"/> is null.</exception>
        public DirectedGraph(IEqualityComparer<TVertex> comparer)
        {
            if (comparer == null)
            {
                throw new ArgumentNullException(nameof(comparer));
            }

            Comparer = comparer;
            indexes = new Dictionary<TVertex, int>(comparer);
            vertices = new List<TVertex>();
            outgoing = new List<List<Edge<TVertex>>>();
            targets = new List<HashSet<TVertex>>();
        }

        /// <summary>Gets the vertices in insertion order.</summary>
        public IReadOnlyList<TVertex> Vertices
        {
            get { return vertices.AsReadOnly(); }
        }

        /// <summary>Gets the comparer that decides when two vertices are equal.</summary>
        internal IEqualityComparer<TVertex> Comparer { get; }

        /// <summary>
        /// Adds a directed edge between two vertices that are already in the graph. Self-loops are allowed.
        /// </summary>
        /// <param name="from">The start vertex; must already be in the graph.</param>
        /// <param name="to">The end vertex; must already be in the graph.</param>
        /// <param name="weight">The edge weight; must be finite. Negative weights are allowed here and refused by Dijkstra.</param>
        /// <exception cref="ArgumentNullException"><paramref name="from"/> or <paramref name="to"/> is null.</exception>
        /// <exception cref="ArgumentException">A vertex is not in the graph, or an equal edge already exists from <paramref name="from"/> to <paramref name="to"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="weight"/> is NaN or infinite.</exception>
        public void AddEdge(TVertex from, TVertex to, double weight)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }

            if (to == null)
            {
                throw new ArgumentNullException(nameof(to));
            }

            int fromIndex;
            if (!indexes.TryGetValue(from, out fromIndex))
            {
                throw new ArgumentException(
                    "The edge starts at '" + from + "', which is not a vertex in the graph. Add the vertex first.",
                    nameof(from));
            }

            if (!indexes.ContainsKey(to))
            {
                throw new ArgumentException(
                    "The edge ends at '" + to + "', which is not a vertex in the graph. Add the vertex first.",
                    nameof(to));
            }

            if (targets[fromIndex].Contains(to))
            {
                throw new ArgumentException(
                    "The edge from '" + from + "' to '" + to + "' already exists, so it cannot be added again.",
                    nameof(to));
            }

            Edge<TVertex> edge = new Edge<TVertex>(from, to, weight);
            targets[fromIndex].Add(to);
            outgoing[fromIndex].Add(edge);
        }

        /// <summary>
        /// Adds a vertex at the end of the insertion order.
        /// </summary>
        /// <param name="vertex">The vertex to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="vertex"/> is null.</exception>
        /// <exception cref="ArgumentException">The graph already contains an equal vertex.</exception>
        public void AddVertex(TVertex vertex)
        {
            if (vertex == null)
            {
                throw new ArgumentNullException(nameof(vertex));
            }

            if (indexes.ContainsKey(vertex))
            {
                throw new ArgumentException(
                    "The vertex '" + vertex + "' is already in the graph, so it cannot be added again.",
                    nameof(vertex));
            }

            indexes.Add(vertex, vertices.Count);
            vertices.Add(vertex);
            outgoing.Add(new List<Edge<TVertex>>());
            targets.Add(new HashSet<TVertex>(Comparer));
        }

        /// <summary>
        /// Tells whether the graph contains an equal vertex.
        /// </summary>
        /// <param name="vertex">The vertex to look for.</param>
        /// <returns>True when the graph contains an equal vertex.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="vertex"/> is null.</exception>
        public bool ContainsVertex(TVertex vertex)
        {
            if (vertex == null)
            {
                throw new ArgumentNullException(nameof(vertex));
            }

            return indexes.ContainsKey(vertex);
        }

        /// <summary>
        /// Gets the outgoing edges of a vertex in insertion order.
        /// </summary>
        /// <param name="vertex">The vertex whose edges to read; must be in the graph.</param>
        /// <returns>The outgoing edges in insertion order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="vertex"/> is null.</exception>
        /// <exception cref="ArgumentException">The vertex is not in the graph.</exception>
        public IReadOnlyList<Edge<TVertex>> OutEdges(TVertex vertex)
        {
            if (vertex == null)
            {
                throw new ArgumentNullException(nameof(vertex));
            }

            int index;
            if (!indexes.TryGetValue(vertex, out index))
            {
                throw new ArgumentException(
                    "The vertex '" + vertex + "' is not in the graph, so its edges cannot be read.",
                    nameof(vertex));
            }

            return outgoing[index].AsReadOnly();
        }
    }
}
