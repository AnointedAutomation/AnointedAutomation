// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// Visits every reachable vertex once, following neighbors in edge insertion order.
    /// </summary>
    public static class GraphTraversal
    {
        /// <summary>
        /// Traverses the graph breadth first from a start vertex. Each reachable vertex appears once.
        /// </summary>
        /// <typeparam name="TVertex">The vertex type.</typeparam>
        /// <param name="graph">The graph to traverse.</param>
        /// <param name="start">The vertex to start from; must be in the graph.</param>
        /// <returns>The reachable vertices in breadth-first visitor order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="start"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
        public static IReadOnlyList<TVertex> BreadthFirst<TVertex>(DirectedGraph<TVertex> graph, TVertex start)
            where TVertex : notnull
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            if (!graph.ContainsVertex(start))
            {
                throw new ArgumentException(
                    "The start vertex '" + start + "' is not in the graph, so traversal cannot begin.",
                    nameof(start));
            }

            HashSet<TVertex> visited = new HashSet<TVertex>(graph.Comparer);
            Queue<TVertex> pending = new Queue<TVertex>();
            List<TVertex> result = new List<TVertex>();
            visited.Add(start);
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                TVertex vertex = pending.Dequeue();
                result.Add(vertex);
                IReadOnlyList<Edge<TVertex>> edges = graph.OutEdges(vertex);
                for (int i = 0; i < edges.Count; i++)
                {
                    TVertex next = edges[i].To;
                    if (visited.Add(next))
                    {
                        pending.Enqueue(next);
                    }
                }
            }

            return result.AsReadOnly();
        }

        /// <summary>
        /// Traverses the graph depth first in preorder from a start vertex, pushing neighbors in reverse so the first
        /// neighbor is visited first. Each reachable vertex appears once.
        /// </summary>
        /// <typeparam name="TVertex">The vertex type.</typeparam>
        /// <param name="graph">The graph to traverse.</param>
        /// <param name="start">The vertex to start from; must be in the graph.</param>
        /// <returns>The reachable vertices in depth-first preorder.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="start"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="start"/> is not in the graph.</exception>
        public static IReadOnlyList<TVertex> DepthFirst<TVertex>(DirectedGraph<TVertex> graph, TVertex start)
            where TVertex : notnull
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            if (!graph.ContainsVertex(start))
            {
                throw new ArgumentException(
                    "The start vertex '" + start + "' is not in the graph, so traversal cannot begin.",
                    nameof(start));
            }

            HashSet<TVertex> visited = new HashSet<TVertex>(graph.Comparer);
            Stack<TVertex> pending = new Stack<TVertex>();
            List<TVertex> result = new List<TVertex>();
            visited.Add(start);
            pending.Push(start);
            while (pending.Count > 0)
            {
                TVertex vertex = pending.Pop();
                result.Add(vertex);
                IReadOnlyList<Edge<TVertex>> edges = graph.OutEdges(vertex);
                for (int i = edges.Count - 1; i >= 0; i--)
                {
                    TVertex next = edges[i].To;
                    if (visited.Add(next))
                    {
                        pending.Push(next);
                    }
                }
            }

            return result.AsReadOnly();
        }
    }
}
