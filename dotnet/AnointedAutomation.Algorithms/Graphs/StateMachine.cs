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
        /// <param name="stateCount">The number of states, from 1 to <see cref="int.MaxValue"/>.</param>
        /// <param name="transitionFrom">The start node of each directed edge, in declaration order.</param>
        /// <param name="transitionTo">The end node of each directed edge, the same length as <paramref name="transitionFrom"/>; an edge means from <paramref name="transitionFrom"/> to <paramref name="transitionTo"/>.</param>
        /// <param name="start">The state id to start the reachability search from.</param>
        /// <returns>The reachable state ids sorted ascending.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="stateCount"/> is less than 1,
        /// or an edge index is outside the nodes, or <paramref name="start"/> is outside [0, stateCount).</exception>
        /// <exception cref="ArgumentNullException">transitionFrom or transitionTo is null.</exception>
        /// <exception cref="ArgumentException">The transition arrays have different lengths.</exception>
        [Algorithm(
            "reachable-states",
            "Find all states reachable from a start state via directed transitions: state transition graphs.",
            "stateCount (int >= 1), transitionFrom (int[]), transitionTo (int[] same length; edge means from to), start (int in [0, stateCount))",
            "int[] sorted ascending; start included",
            "reachable-states 4 [0,1] [1,2] 0 => [0,1,2]")]
        public static int[] ReachableStates(int stateCount, int[] transitionFrom, int[] transitionTo, int start)
        {
            GraphNaming naming = new GraphNaming
            {
                CountName = nameof(stateCount),
                CountDisplay = "state count",
                FromName = nameof(transitionFrom),
                ToName = nameof(transitionTo),
                ArrayPhrase = "transition",
                MinimumPhrase = "at least 1",
            };

            GraphInput.Validate(stateCount, transitionFrom, transitionTo, naming, 1);

            if (start < 0 || start >= stateCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(start),
                    "The start state must be between 0 and " + (stateCount - 1)
                    + ", but it is " + start + ".");
            }

            List<int>[] adjacency = GraphInput.BuildAdjacency(stateCount, transitionFrom, transitionTo, naming, out _);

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
}