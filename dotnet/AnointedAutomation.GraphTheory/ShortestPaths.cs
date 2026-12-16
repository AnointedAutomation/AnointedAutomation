// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// Finds the cheapest path between two vertices for nonnegative edge weights.
    /// </summary>
    public static class ShortestPaths
    {
        /// <summary>
        /// Finds the shortest path from a source to a target with Dijkstra's algorithm. Among equal-length paths the first
        /// discovered in edge insertion order wins. Zero weights are allowed.
        /// </summary>
        /// <typeparam name="TVertex">The vertex type.</typeparam>
        /// <param name="graph">The graph to search; every edge weight in it must be zero or more.</param>
        /// <param name="source">The start vertex; must be in the graph.</param>
        /// <param name="target">The destination vertex; must be in the graph.</param>
        /// <returns>The shortest path and its distance, or null when <paramref name="target"/> is unreachable.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/>, <paramref name="source"/> or <paramref name="target"/> is null.</exception>
        /// <exception cref="ArgumentException">A vertex is not in the graph, or the graph has a negative edge weight.</exception>
        public static ShortestPathResult<TVertex>? Dijkstra<TVertex>(
            DirectedGraph<TVertex> graph,
            TVertex source,
            TVertex target)
            where TVertex : notnull
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (!graph.ContainsVertex(source))
            {
                throw new ArgumentException(
                    "The source vertex '" + source + "' is not in the graph, so no path can start there.",
                    nameof(source));
            }

            if (!graph.ContainsVertex(target))
            {
                throw new ArgumentException(
                    "The target vertex '" + target + "' is not in the graph, so no path can end there.",
                    nameof(target));
            }

            IReadOnlyList<TVertex> vertices = graph.Vertices;
            for (int i = 0; i < vertices.Count; i++)
            {
                IReadOnlyList<Edge<TVertex>> edges = graph.OutEdges(vertices[i]);
                for (int e = 0; e < edges.Count; e++)
                {
                    if (edges[e].Weight < 0)
                    {
                        throw new ArgumentException(
                            "The graph has a negative edge weight " + edges[e].Weight + " from '" + edges[e].From
                            + "' to '" + edges[e].To + "', so Dijkstra cannot find a shortest path.",
                            nameof(graph));
                    }
                }
            }

            Dictionary<TVertex, double> distances = new Dictionary<TVertex, double>(graph.Comparer);
            Dictionary<TVertex, TVertex> previous = new Dictionary<TVertex, TVertex>(graph.Comparer);
            PriorityQueue<TVertex, double> pending = new PriorityQueue<TVertex, double>();
            distances.Add(source, 0);
            pending.Enqueue(source, 0);
            while (pending.Count > 0)
            {
                TVertex? vertex;
                double distance;
                if (!pending.TryDequeue(out vertex, out distance) || vertex == null)
                {
                    continue;
                }

                double known = distances[vertex];
                if (distance > known)
                {
                    continue;
                }

                IReadOnlyList<Edge<TVertex>> edges = graph.OutEdges(vertex);
                for (int i = 0; i < edges.Count; i++)
                {
                    Edge<TVertex> edge = edges[i];
                    double candidate = distance + edge.Weight;
                    double existing;
                    if (!distances.TryGetValue(edge.To, out existing) || candidate < existing)
                    {
                        distances[edge.To] = candidate;
                        previous[edge.To] = vertex;
                        pending.Enqueue(edge.To, candidate);
                    }
                }
            }

            double reached;
            if (!distances.TryGetValue(target, out reached))
            {
                return null;
            }

            List<TVertex> path = new List<TVertex>();
            TVertex step = target;
            path.Add(step);
            while (!graph.Comparer.Equals(step, source))
            {
                TVertex prior = previous[step];
                path.Add(prior);
                step = prior;
            }

            path.Reverse();
            return new ShortestPathResult<TVertex>(reached, path.AsReadOnly());
        }
    }
}
