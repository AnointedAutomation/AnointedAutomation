// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Disobedience to parents: the rebellious child of the vice lists. "Disobedient to their parents." (Romans 1:30; 2 Timothy 3:2)</summary>
    public sealed class DisobedienceToParents : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "DisobedienceToParents";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Romans 1:30";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }
}
