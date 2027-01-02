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
        /// The live lease resource ids associated with this owner.
        /// </summary>
        public ImmutableHashSet<int> LiveLeaseResourceIds { get; set; } = ImmutableHashSet<int>.Empty;

        /// <summary>
        /// The live leases associated with this resource.
        /// </summary>
        public ImmutableHashSet<ISymbol> LiveLeases { get; set; } = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default);

        /// <summary>
        /// True when this resource is owned by the method; false for a borrowed parameter.
        /// </summary>
        public bool Owned { get; set; }

        /// <summary>
        /// The owner resource id this resource is a lease of, or null for an owner.
        /// </summary>
        public int? OwnerResourceId { get; set; }
    }
}
