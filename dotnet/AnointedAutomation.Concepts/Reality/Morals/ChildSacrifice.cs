// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Child sacrifice: the detestable practice of the nations. "Do not give your children to Molek." (Leviticus 18:21)</summary>
    public sealed class ChildSacrifice : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Capital;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "ChildSacrifice";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Leviticus 18:21";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) =>
            facet is Justice || facet is LoveFacet || facet is Faithfulness;
    }
}
