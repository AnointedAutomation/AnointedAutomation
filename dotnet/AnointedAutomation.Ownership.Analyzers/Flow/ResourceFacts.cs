// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The facts about a resource in the ownership flow analysis.
    /// </summary>
    public class ResourceFacts
{
        /// <summary>
        /// The owner state flags.
        /// </summary>
        public OwnerStates Flags { get; set; }

        /// <summary>
        /// The live leases associated with this resource.
        /// </summary>
        public ImmutableHashSet<ISymbol> LiveLeases { get; set; } = ImmutableHashSet<ISymbol>.Empty;

        /// <summary>
        /// True when the resource is owned (has Live or Moved flag).
        /// </summary>
        public bool Owned => Flags.HasFlag(OwnerStates.Live) || Flags.HasFlag(OwnerStates.Moved);
    }
}