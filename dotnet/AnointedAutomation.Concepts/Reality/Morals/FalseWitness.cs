// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>False witness: a lying witness who pours out lies, which the LORD hates. "A false witness who pours out lies." (Proverbs 6:19; Exodus 20:16)</summary>
    public sealed class FalseWitness : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "FalseWitness";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:16";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice || facet is Faithfulness;
    }
}
