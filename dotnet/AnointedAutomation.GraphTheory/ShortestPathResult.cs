// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.GraphTheory
{
    /// <summary>
    /// One shortest path and its total weight, with the source first and the target last.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    public sealed class ShortestPathResult<TVertex>
        where TVertex : notnull
    {
        /// <summary>
        /// Creates a shortest path result.
        /// </summary>
        /// <param name="distance">The total weight of the path.</param>
        /// <param name="path">The vertices of the path, source first and target last.</param>
        internal ShortestPathResult(double distance, IReadOnlyList<TVertex> path)
        {
            Distance = distance;
            Path = path;
        }

        /// <summary>Gets the total weight of the path.</summary>
        public double Distance { get; }

        /// <summary>Gets the path vertices, source first and target last.</summary>
        public IReadOnlyList<TVertex> Path { get; }
    }
}
