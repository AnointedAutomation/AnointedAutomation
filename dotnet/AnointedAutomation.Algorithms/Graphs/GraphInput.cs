// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Graphs
{
    /// <summary>
    /// The names and wording a graph algorithm uses in its parameter and exception messages.
    /// </summary>
    internal sealed class GraphNaming
    {
        /// <summary>Gets or sets the words used for the arrays in messages.</summary>
        public string ArrayPhrase { get; set; } = string.Empty;

        /// <summary>Gets or sets the words used for the node count in messages.</summary>
        public string CountDisplay { get; set; } = string.Empty;

        /// <summary>Gets or sets the parameter name of the node count.</summary>
        public string CountName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parameter name of the start-node array.</summary>
        public string FromName { get; set; } = string.Empty;

        /// <summary>Gets or sets the words used for the minimum node count in messages.</summary>
        public string MinimumPhrase { get; set; } = string.Empty;

        /// <summary>Gets or sets the parameter name of the end-node array.</summary>
        public string ToName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The input checks and adjacency construction shared by the graph algorithms, so two entry points do not carry the
    /// same blocks.
    /// </summary>
    internal static class GraphInput
    {
        /// <summary>
        /// Builds the outgoing adjacency list and the indegree of every node, checking every edge index first.
        /// </summary>
        /// <param name="nodeCount">The number of nodes.</param>
        /// <param name="edgeFrom">The start node of each edge.</param>
        /// <param name="edgeTo">The end node of each edge, the same length as <paramref name="edgeFrom"/>.</param>
        /// <param name="naming">The names and wording used in the messages.</param>
        /// <param name="indegree">Receives the indegree of every node.</param>
        /// <returns>The outgoing edges per node.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An edge index is outside the nodes.</exception>
        internal static List<int>[] BuildAdjacency(
            int nodeCount,
            int[] edgeFrom,
            int[] edgeTo,
            GraphNaming naming,
            out int[] indegree)
        {
            List<int>[] adjacency = new List<int>[nodeCount];
            indegree = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                adjacency[i] = new List<int>();
            }

            for (int e = 0; e < edgeFrom.Length; e++)
            {
                int from = edgeFrom[e];
                int to = edgeTo[e];

                if (from < 0 || from >= nodeCount)
                {
                    throw new ArgumentOutOfRangeException(
                        naming.FromName,
                        "The from node at edge " + e + " must be between 0 and " + (nodeCount - 1)
                        + ", but it is " + from + ".");
                }

                if (to < 0 || to >= nodeCount)
                {
                    throw new ArgumentOutOfRangeException(
                        naming.ToName,
                        "The to node at edge " + e + " must be between 0 and " + (nodeCount - 1)
                        + ", but it is " + to + ".");
                }

                adjacency[from].Add(to);
                indegree[to]++;
            }

            return adjacency;
        }

        /// <summary>
        /// Checks a node count and a pair of equal-length edge arrays, throwing the same exception types the graph
        /// algorithms use.
        /// </summary>
        /// <param name="nodeCount">The number of nodes.</param>
        /// <param name="edgeFrom">The start node of each edge.</param>
        /// <param name="edgeTo">The end node of each edge, the same length as <paramref name="edgeFrom"/>.</param>
        /// <param name="naming">The names and wording used in the messages.</param>
        /// <param name="minimum">The smallest accepted node count.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="nodeCount"/> is below <paramref name="minimum"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="edgeFrom"/> or <paramref name="edgeTo"/> is null.</exception>
        /// <exception cref="ArgumentException">The edge arrays have different lengths.</exception>
        internal static void Validate(
            int nodeCount,
            int[] edgeFrom,
            int[] edgeTo,
            GraphNaming naming,
            int minimum)
        {
            if (nodeCount < minimum)
            {
                throw new ArgumentOutOfRangeException(
                    naming.CountName,
                    "The " + naming.CountDisplay + " must be " + naming.MinimumPhrase
                    + ", but it is " + nodeCount + ".");
            }

            if (edgeFrom == null)
            {
                throw new ArgumentNullException(naming.FromName);
            }

            if (edgeTo == null)
            {
                throw new ArgumentNullException(naming.ToName);
            }

            if (edgeFrom.Length != edgeTo.Length)
            {
                throw new ArgumentException(
                    "The " + naming.ArrayPhrase + " arrays must be the same length, but " + naming.FromName
                    + " has " + edgeFrom.Length + " values and " + naming.ToName + " has " + edgeTo.Length + " values.",
                    naming.ToName);
            }
        }
    }
}