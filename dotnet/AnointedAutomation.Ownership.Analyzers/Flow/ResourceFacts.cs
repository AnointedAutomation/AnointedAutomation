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
        /// The kind of lease this resource is, or null for an owner or non-lease resource.
        /// </summary>
        public LeaseKind? LeaseKind { get; set; }

        /// <summary>
        /// The local or parameter this lease resource is bound to, or null for an owner or non-lease resource.
        /// </summary>
        public ISymbol? LeaseSymbol { get; set; }

        /// <summary>
        /// The live leases keyed by lease symbol, with the lease kind.
        /// </summary>
        public ImmutableDictionary<ISymbol, LeaseKind> LiveLeases { get; set; } =
            ImmutableDictionary.Create<ISymbol, LeaseKind>(SymbolEqualityComparer.Default);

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