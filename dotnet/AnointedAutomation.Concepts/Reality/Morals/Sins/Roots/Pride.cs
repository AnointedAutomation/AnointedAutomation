// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Pride: self-exaltation against God and neighbour. "Pride goes before destruction." (Proverbs 16:18)</summary>
    public abstract class Pride : SinConcept
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Pride";

        /// <summary>
        /// The verse that ties this sin to pride, or null when no verse does directly. Pride is the
        /// root itself, so this stays null.
        /// </summary>
        [JsonIgnore]
        public virtual ScriptureReference? PrideWitness => null;

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Pride;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 16:18";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>SelfExaltation: a concrete Pride sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class SelfExaltation : Pride
    {
    }
}
