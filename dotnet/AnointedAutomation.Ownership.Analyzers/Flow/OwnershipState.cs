// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The ownership state of one program point: the binding of each local or parameter to a resource id
    /// and the facts known about each resource.
    /// </summary>
    internal sealed class OwnershipState
    {
        /// <summary>
        /// The bindings from local or parameter to resource id.
        /// </summary>
        public ImmutableDictionary<ISymbol, int> Bindings { get; set; } = ImmutableDictionary<ISymbol, int>.Empty.WithComparers(SymbolEqualityComparer.Default);

        /// <summary>
        /// The empty state.
        /// </summary>
        public static OwnershipState Empty { get; } = new OwnershipState();

        /// <summary>
        /// The resource facts keyed by resource id.
        /// </summary>
        public ImmutableDictionary<int, ResourceFacts> Resources { get; set; } = ImmutableDictionary<int, ResourceFacts>.Empty;
    }
}
