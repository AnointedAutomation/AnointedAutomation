// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Strife: conflict, factions, and discord. "The acts of the flesh ... strife." (Galatians 5:20). James 3:16 has zelos and eritheia, jealousy and selfish ambition.</summary>
    public abstract class Strife : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Strife";

        /// <inheritdoc/>
        /// <remarks>Proverbs 13:10 has zadon, arrogance (H2087), with matstsah, quarrel.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Proverbs 13:10");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Strife;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Galatians 5:20";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }
}
