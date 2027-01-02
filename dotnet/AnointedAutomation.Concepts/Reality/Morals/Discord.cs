// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Discord: stirring up strife and dissension. "The acts of the flesh ... discord." (Galatians 5:20; Proverbs 6:19)</summary>
    public sealed class Discord : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Discord";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Galatians 5:20";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }
}
