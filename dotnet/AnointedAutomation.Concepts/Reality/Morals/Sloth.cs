// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Sloth: the sluggard's refusal of his charge. "A little sleep, a little slumber ... and poverty will come." (Proverbs 6:10-11; 2 Thessalonians 3:10)</summary>
    public sealed class Sloth : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Minor;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Sloth";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 6:10-11";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }
}
