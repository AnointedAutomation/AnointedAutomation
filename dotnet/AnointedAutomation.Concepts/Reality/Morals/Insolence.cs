// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Insolence: the violent, arrogant despiser of others. "Insolent, arrogant and boastful." (Romans 1:30)</summary>
    public sealed class Insolence : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Insolence";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Romans 1:30";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }
}
