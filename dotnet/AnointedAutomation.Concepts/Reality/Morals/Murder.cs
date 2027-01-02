// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Moral concepts that offend facets of God's character. Each declares its own Scripture, which
    // facets of God it violates, and how heinous it is (its Gravity, which drives the disorder it
    // unleashes). A concept that offends more than one facet reads as a graver wrong; a capital
    // concept unleashes the most destruction.

    /// <summary>Murder: the unjust taking of a life. "You shall not murder." (Exodus 20:13)</summary>
    public sealed class Murder : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Capital;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Murder";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:13";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice || facet is LoveFacet;
    }
}
