// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// One directed edge from a vertex to another, with a finite weight.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    public readonly struct Edge<TVertex>
        where TVertex : notnull
    {
        /// <summary>
        /// Creates an edge with the given ends and weight.
        /// </summary>
        /// <param name="from">The start vertex.</param>
        /// <param name="to">The end vertex.</param>
        /// <param name="weight">The edge weight; must be finite.</param>
        /// <exception cref="ArgumentNullException"><paramref name="from"/> or <paramref name="to"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="weight"/> is NaN or infinite.</exception>
        public Edge(TVertex from, TVertex to, double weight)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }

            if (to == null)
            {
                throw new ArgumentNullException(nameof(to));
            }

            if (double.IsNaN(weight) || double.IsInfinity(weight))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weight),
                    "The edge weight must be finite, but it is " + weight + ".");
            }

            From = from;
            To = to;
            Weight = weight;
        }

        /// <summary>Gets the start vertex.</summary>
        public TVertex From { get; }

        /// <summary>Gets the end vertex.</summary>
        public TVertex To { get; }

        /// <summary>Gets the finite edge weight.</summary>
        public double Weight { get; }
    }
}
