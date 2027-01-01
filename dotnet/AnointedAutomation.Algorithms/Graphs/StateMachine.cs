// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Algorithms.Graphs
{
    /// <summary>
    /// Finds all states reachable from a start state via directed transitions.
    /// </summary>
    public static class StateMachine
    {
        /// <summary>
        /// Returns all state ids reachable from <paramref name="start"/> via the directed edges,
        /// sorted ascending (includes <paramref name="start"/>).
        /// </summary>
        /// <param name="stateCount">The number of states, from 0 to <see cref="int.MaxValue"/>.</param>
        /// <param name="transitionFrom">The start node of each directed edge, in declaration order.</param>
        /// <param name="transitionTo">The end node of each directed edge, the same length as <paramref name="transitionFrom"/>; an edge means from <paramref name="transitionFrom"/> to <paramref name="transitionTo"/>.</param>
        /// <param name="start">The state id to start the reachability search from.</param>
        /// <returns>The reachable state ids sorted ascending.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="stateCount"/> is less than 1,
        /// or an edge index is outside the nodes, or <paramref name="start"/> is outside [0, stateCount).</exception>
        /// <exception cref="ArgumentException">The transition arrays have different lengths.</exception>
        [Algorithm(
            "reachable-states",
            "Find all states reachable from a start state via directed transitions: state transition graphs.",
            "stateCount (int >= 1), transitionFrom (int[]), transitionTo (int[] same length; edge means from to), start (int in [0, stateCount))",
            "int[] sorted ascending; start included",
            "reachable-states 4 [0] [1] [1] [2] => [0,1,2]")]
        public static int[] ReachableStates(int stateCount, int[] transitionFrom, int[] transitionTo, int start)
        {
            ValidateInput(stateCount, transitionFrom, transitionTo);

            if (start < 0 || start >= stateCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(start),
                    "The start state must be between 0 and " + (stateCount - 1)
                    + ", but it is " + start + ".");
            }

            List<int>[] adjacency = BuildAdjacencyList(stateCount, transitionFrom, transitionTo);

            bool[] visited = new bool[stateCount];
            Queue<int> queue = new Queue<int>();
            visited[start] = true;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();

                foreach (int next in adjacency[current])
                {
                    if (!visited[next])
                    {
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }

            return Enumerable.Range(0, stateCount)
                .Where(i => visited[i])
                .ToArray();
        }

        /// <summary>
        /// Builds an adjacency list from the transition edges.
        /// </summary>
        private static List<int>[] BuildAdjacencyList(int stateCount, int[] transitionFrom, int[] transitionTo)
        {
            List<int>[] adjacency = new List<int>[stateCount];
            for (int i = 0; i < stateCount; i++)
            {
                adjacency[i] = new List<int>();
            }

            for (int i = 0; i < transitionFrom.Length; i++)
            {
                adjacency[transitionFrom[i]].Add(transitionTo[i]);
            }

            return adjacency;
        }

        /// <summary>
        /// Validates the input parameters for <see cref="ReachableStates"/>.
        /// </summary>
        private static void ValidateInput(int stateCount, int[] transitionFrom, int[] transitionTo)
        {
            if (stateCount < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(stateCount),
                    "The state count must be at least 1, but it is " + stateCount + ".");
            }

            if (transitionFrom == null)
            {
                throw new ArgumentNullException(nameof(transitionFrom));
            }

            if (transitionTo == null)
            {
                throw new ArgumentNullException(nameof(transitionTo));
            }

            if (transitionFrom.Length != transitionTo.Length)
            {
                throw new ArgumentException(
                    "The transition arrays must be the same length, but transitionFrom has " + transitionFrom.Length
                    + " values and transitionTo has " + transitionTo.Length + " values.",
                    nameof(transitionTo));
            }

            for (int i = 0; i < transitionFrom.Length; i++)
            {
                int from = transitionFrom[i];
                int to = transitionTo[i];

                if (from < 0 || from >= stateCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(transitionFrom),
                        "The from node at edge " + i + " must be between 0 and " + (stateCount - 1)
                        + ", but it is " + from + ".");
                }

                if (to < 0 || to >= stateCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(transitionTo),
                        "The to node at edge " + i + " must be between 0 and " + (stateCount - 1)
                        + ", but it is " + to + ".");
                }
            }
        }
    }
}