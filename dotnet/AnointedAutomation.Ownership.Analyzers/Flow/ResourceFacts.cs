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
        /// The live leases associated with this resource, keyed by lease symbol.
        /// </summary>
        public ImmutableDictionary<ISymbol, LeaseKind> LiveLeases { get; set; } = ImmutableDictionary<ISymbol, LeaseKind>.Empty.WithComparers(SymbolEqualityComparer.Default);

        /// <summary>
        /// True when this resource is owned by the method; false for a borrowed parameter.
        /// </summary>
        public bool Owned { get; set; }
    }
}
