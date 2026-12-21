// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>The facets, sins and scripture supporting a verdict.</summary>
    public readonly record struct ConscienceEvidence
    {
        /// <summary>Gets the supporting references.</summary>
        public required IReadOnlyList<ScriptureReference> Scripture { get; init; }

        /// <summary>Gets the identified sins.</summary>
        public required IReadOnlyList<SinId> Sins { get; init; }

        /// <summary>Gets the upheld facets.</summary>
        public required IReadOnlyList<CharterFacetId> Upheld { get; init; }

        /// <summary>Gets the violated facets.</summary>
        public required IReadOnlyList<CharterFacetId> Violated { get; init; }
    }
}
