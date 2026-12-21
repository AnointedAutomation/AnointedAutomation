// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// The result of a topological sort: either every vertex in order, or a cycle that prevents ordering.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    public sealed class TopologicalSortResult<TVertex>
        where TVertex : notnull
    {
        /// <summary>
        /// Creates a result with an order or a cycle.
        /// </summary>
        /// <param name="isAcyclic">True when the graph has no cycle.</param>
        /// <param name="order">Every vertex in order when acyclic; otherwise empty.</param>
        /// <param name="cycle">One cycle when cyclic; otherwise empty.</param>
        internal TopologicalSortResult(bool isAcyclic, IReadOnlyList<TVertex> order, IReadOnlyList<TVertex> cycle)
        {
            IsAcyclic = isAcyclic;
            Order = order;
            Cycle = cycle;
        }

        /// <summary>Gets one cycle in edge order when <see cref="IsAcyclic"/> is false; otherwise empty.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<TVertex> Cycle { get; }

        /// <summary>Gets whether the graph has no cycle.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool IsAcyclic { get; }

        /// <summary>Gets every vertex in prerequisite order when <see cref="IsAcyclic"/> is true; otherwise empty.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<TVertex> Order { get; }
    }
}
