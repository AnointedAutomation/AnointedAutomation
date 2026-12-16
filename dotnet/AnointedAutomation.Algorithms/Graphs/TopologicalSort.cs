// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Graphs
{
    /// <summary>
    /// Orders nodes so every prerequisite comes first, and names a cycle when the edges cannot be ordered.
    /// </summary>
    public static class TopologicalSort
    {
        /// <summary>
        /// Orders nodes with a stable Kahn sort (lowest ready index first) and returns a cycle when ordering fails.
        /// </summary>
        /// <param name="nodeCount">The number of nodes, from 0 to <see cref="int.MaxValue"/>.</param>
        /// <param name="edgeFrom">The start node of each edge, in declaration order.</param>
        /// <param name="edgeTo">The end node of each edge, the same length as <paramref name="edgeFrom"/>; an edge means from before to.</param>
        /// <param name="order">Every node in prerequisite order when the method returns true; otherwise empty.</param>
        /// <param name="cycle">The nodes of one cycle in edge order starting at the repeated node, without repeating it, when the method returns false; otherwise empty.</param>
        /// <returns>True when every node can be ordered; false when the edges contain a cycle.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="nodeCount"/> is negative, or an edge index is outside the nodes.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="edgeFrom"/> or <paramref name="edgeTo"/> is null.</exception>
        /// <exception cref="ArgumentException">The edge arrays have different lengths.</exception>
        [Algorithm(
            "topological-sort",
            "Order tasks so every prerequisite comes first: build steps, workflow steps, migrations.",
            "nodeCount (int >= 0), edgeFrom (int[]), edgeTo (int[] same length; edge means from before to)",
            "bool; order (int[]) when true, cycle (int[]) when false",
            "topological-sort 3 [0,0] [1,2] => [0,1,2]")]
        public static bool TryStableOrder(int nodeCount, int[] edgeFrom, int[] edgeTo, out int[] order, out int[] cycle)
        {
            if (nodeCount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(nodeCount),
                    "The node count must be zero or more, but it is " + nodeCount + ".");
            }

            if (edgeFrom == null)
            {
                throw new ArgumentNullException(nameof(edgeFrom));
            }

            if (edgeTo == null)
            {
                throw new ArgumentNullException(nameof(edgeTo));
            }

            if (edgeFrom.Length != edgeTo.Length)
            {
                throw new ArgumentException(
                    "The edge arrays must be the same length, but edgeFrom has " + edgeFrom.Length
                    + " values and edgeTo has " + edgeTo.Length + " values.",
                    nameof(edgeTo));
            }

            List<int>[] outgoing = new List<int>[nodeCount];
            int[] indegree = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                outgoing[i] = new List<int>();
            }

            for (int e = 0; e < edgeFrom.Length; e++)
            {
                int from = edgeFrom[e];
                int to = edgeTo[e];
                if (from < 0 || from >= nodeCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(edgeFrom),
                        "The from node at edge " + e + " must be between 0 and " + (nodeCount - 1)
                        + ", but it is " + from + ".");
                }

                if (to < 0 || to >= nodeCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(edgeTo),
                        "The to node at edge " + e + " must be between 0 and " + (nodeCount - 1)
                        + ", but it is " + to + ".");
                }

                outgoing[from].Add(to);
                indegree[to]++;
            }

            SortedSet<int> ready = new SortedSet<int>();
            for (int i = 0; i < nodeCount; i++)
            {
                if (indegree[i] == 0)
                {
                    ready.Add(i);
                }
            }

            List<int> sorted = new List<int>(nodeCount);
            while (ready.Count > 0)
            {
                int node = ready.Min;
                ready.Remove(node);
                sorted.Add(node);
                List<int> targets = outgoing[node];
                for (int i = 0; i < targets.Count; i++)
                {
                    int target = targets[i];
                    indegree[target]--;
                    if (indegree[target] == 0)
                    {
                        ready.Add(target);
                    }
                }
            }

            if (sorted.Count == nodeCount)
            {
                order = sorted.ToArray();
                cycle = Array.Empty<int>();
                return true;
            }

            order = Array.Empty<int>();
            cycle = FindCycle(nodeCount, outgoing, indegree);
            return false;
        }

        /// <summary>
        /// Finds one cycle among the nodes that the Kahn pass could not remove.
        /// </summary>
        /// <param name="nodeCount">The number of nodes.</param>
        /// <param name="outgoing">The outgoing edges per node in declaration order.</param>
        /// <param name="indegree">The remaining indegree per node; a node left over has a value above zero.</param>
        /// <returns>The nodes of one cycle in edge order, starting at the repeated node without repeating it.</returns>
        /// <exception cref="InvalidOperationException">No cycle was found, which cannot happen while a node remains.</exception>
        private static int[] FindCycle(int nodeCount, List<int>[] outgoing, int[] indegree)
        {
            bool[] deadEnd = new bool[nodeCount];
            for (int start = 0; start < nodeCount; start++)
            {
                if (indegree[start] <= 0 || deadEnd[start])
                {
                    continue;
                }

                List<int> path = new List<int>();
                Dictionary<int, int> positions = new Dictionary<int, int>();
                int current = start;
                while (true)
                {
                    int known;
                    if (positions.TryGetValue(current, out known))
                    {
                        int[] cycle = new int[path.Count - known];
                        for (int i = known; i < path.Count; i++)
                        {
                            cycle[i - known] = path[i];
                        }

                        return cycle;
                    }

                    positions.Add(current, path.Count);
                    path.Add(current);
                    int next = -1;
                    List<int> targets = outgoing[current];
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (indegree[targets[i]] > 0)
                        {
                            next = targets[i];
                            break;
                        }
                    }

                    if (next < 0 || deadEnd[next])
                    {
                        for (int i = 0; i < path.Count; i++)
                        {
                            deadEnd[path[i]] = true;
                        }

                        break;
                    }

                    current = next;
                }
            }

            throw new InvalidOperationException(
                "No cycle was found among the remaining nodes, but " + nodeCount + " nodes were offered.");
        }
    }
}
