// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The result of the ownership flow analysis for a method body.
    /// </summary>
    public sealed class OwnershipFlowResult
    {
        /// <summary>
        /// The ownership state bindings: local or parameter to resource id.
        /// </summary>
        public ImmutableDictionary<ISymbol, int> Bindings { get; set; } = ImmutableDictionary<ISymbol, int>.Empty;

        /// <summary>
        /// The resource facts.
        /// </summary>
        public ImmutableDictionary<int, ResourceFacts> Resources { get; set; } = ImmutableDictionary<int, ResourceFacts>.Empty;

        /// <summary>
        /// The aggregated ownership state over the analyzed graph.
        /// </summary>
        public OwnershipState State { get; set; } = OwnershipState.Empty;

        /// <summary>
        /// True when strict mode was enabled.
        /// </summary>
        public bool Strict { get; set; }

        /// <summary>
        /// The joined state at the method's terminal blocks, used for exit checks.
        /// </summary>
        internal OwnershipState ExitState { get; set; } = OwnershipState.Empty;

        internal ImmutableArray<OwnershipUse> Uses { get; set; } = ImmutableArray<OwnershipUse>.Empty;
    }

    /// <summary>
    /// One use of a resource, with the resource flags at that point and whether the use is a release.
    /// </summary>
    internal sealed class OwnershipUse
    {
        internal OwnershipUse(Location location, OwnerStates flags, bool isDispose)
        {
            Location = location;
            Flags = flags;
            IsDispose = isDispose;
        }

        internal OwnerStates Flags { get; }

        internal bool IsDispose { get; }

        internal Location Location { get; }
    }
}