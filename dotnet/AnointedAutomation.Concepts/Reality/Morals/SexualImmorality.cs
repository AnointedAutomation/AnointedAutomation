// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // The remaining moral concepts Scripture names in its explicit catalogues: the Ten Commandments
    // (Exodus 20), the works of the flesh and the fruit of the Spirit (Galatians 5:19-23), the seven
    // the LORD hates (Proverbs 6:16-19), the vice lists (Romans 1:29-31; Colossians 3:5-9;
    // 1 Corinthians 6:9-10; Mark 7:21-22; 2 Timothy 3:2-5), the works of mercy (Matthew 25:35-36),
    // the Beatitudes (Matthew 5), and the love attributes (1 Corinthians 13:4-8). Each is first-class
    // code with its own Scripture, the facets it bears on, and (for sins) its gravity. Concepts
    // already represented elsewhere are reused, not duplicated.

    // ---- Vices: works of the flesh, the seven the LORD hates, and the vice lists ----

    /// <summary>Sexual immorality: porneia, the works of the flesh. "The acts of the flesh ... sexual immorality." (Galatians 5:19)</summary>
    public sealed class SexualImmorality : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "SexualImmorality";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Galatians 5:19";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }
}
