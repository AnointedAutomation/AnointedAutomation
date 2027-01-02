// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Dishonoring parents: refusing the honour the Law commands. "Honor your father and your mother." (Exodus 20:12)</summary>
    public sealed class DishonoringParents : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "DishonoringParents";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:12";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }
}
