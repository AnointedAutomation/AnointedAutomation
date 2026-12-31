// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Hatred: enmity toward neighbour. "The acts of the flesh ... hatred." (Galatians 5:20)</summary>
    public abstract class Hatred : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Hatred";

        /// <inheritdoc/>
        /// <remarks>Psalm 73:6 has ga'avah, pride (H1346), beside chamas (H2555), which is violence, not the feeling of hatred.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Psalm 73:6");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Hatred;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Galatians 5:20";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>HatredOfBrother: a concrete Hatred sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class HatredOfBrother : Hatred
    {
    }
}
