// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Lust: the eye and heart that grasp in desire. "Anyone who looks ... lustfully." (Matthew 5:28). James 1:15 is epithymia, desire in general, not only sexual desire.</summary>
    public abstract class Lust : Pride
    {
        private static readonly ScriptureReference[] AdditionalRoots =
        {
            ScriptureReference.Parse("James 1:15")
        };

        /// <inheritdoc/>
        [JsonIgnore]
        public override IReadOnlyList<ScriptureReference> AlsoRootedIn => AdditionalRoots;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Lust";

        /// <inheritdoc/>
        /// <remarks>No verse ties lust to pride directly.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => null;

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Lust;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Matthew 5:28";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>LustfulDesire: a concrete Lust sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class LustfulDesire : Lust
    {
    }
}
