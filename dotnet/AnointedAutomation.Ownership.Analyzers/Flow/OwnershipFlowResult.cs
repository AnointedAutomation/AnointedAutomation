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
        public ImmutableDictionary<ISymbol, int> Bindings { get; set; } = ImmutableDictionary<ISymbol, int>.Empty.WithComparers(SymbolEqualityComparer.Default);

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
        /// The owner operations that disposed or moved a resource while a lease was live.
        /// </summary>
        internal ImmutableArray<OwnershipLeaseViolation> LeaseViolations { get; set; } = ImmutableArray<OwnershipLeaseViolation>.Empty;

        internal ImmutableArray<OwnershipUse> Uses { get; set; } = ImmutableArray<OwnershipUse>.Empty;
    }

    /// <summary>
    /// One use of a resource that is moved on at least one path.
    /// </summary>
    internal sealed class OwnershipUse
    {
        internal OwnershipUse(Location location, bool uncertain)
        {
            Location = location;
            Uncertain = uncertain;
        }

        internal Location Location { get; }

        internal bool Uncertain { get; }
    }

    /// <summary>
    /// An owner disposal or move that happened while a lease was live.
    /// </summary>
    internal sealed class OwnershipLeaseViolation
    {
        internal OwnershipLeaseViolation(Location location, int resourceId)
        {
            Location = location;
            ResourceId = resourceId;
        }

        internal Location Location { get; }

        internal int ResourceId { get; }
    }
}
