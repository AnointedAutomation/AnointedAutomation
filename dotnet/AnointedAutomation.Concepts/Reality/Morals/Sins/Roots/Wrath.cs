// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Wrath: uncontrolled anger and rage. "But now put them all aside: anger, wrath, malice, slander, and abusive speech." (Colossians 3:8)</summary>
    public abstract class Wrath : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Wrath";

        /// <inheritdoc/>
        /// <remarks>Proverbs 21:24 has zed (H2086) and yahir, haughty (H3093), with ebrah, fury.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Proverbs 21:24");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Wrath;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Colossians 3:8";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }
}
