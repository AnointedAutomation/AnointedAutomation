// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The provenance of a value: no ownership, a lease-derived borrow, or an owned resource.
    /// </summary>
    internal enum Provenance
    {
        /// <summary>The value has no ownership provenance.</summary>
        None = 0,

        /// <summary>The value is derived from a lease.</summary>
        Lease = 1,

        /// <summary>The value is an owner.</summary>
        Owner = 2,
    }

    /// <summary>
    /// The facts about a resource in the ownership flow analysis.
    /// </summary>
    internal class ResourceFacts
    {
        /// <summary>
        /// The owner state flags.
        /// </summary>
        public OwnerStates Flags { get; set; }

        /// <summary>
        /// The live leases associated with this resource.
        /// </summary>
        public ImmutableHashSet<ISymbol> LiveLeases { get; set; } = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default);

        /// <summary>
        /// True when this resource is owned by the method; false for a borrowed parameter.
        /// </summary>
        public bool Owned { get; set; }

        /// <summary>
        /// True when the value is a copy (an unmanaged value or string) and does not escape the lease.
        /// </summary>
        internal bool IsCopy { get; set; }

        /// <summary>
        /// The provenance of the value bound to this resource.
        /// </summary>
        internal Provenance Provenance { get; set; }
    }
}
