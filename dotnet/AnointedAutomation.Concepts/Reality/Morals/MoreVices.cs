// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Further sins the broader canon names, each with its Scripture, the facets it offends, and its
    // gravity.

    /// <summary>Adultery: betrayal of the marriage covenant. "You shall not commit adultery." (Exodus 20:14)</summary>
    public sealed class Adultery : Lust
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Adultery";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:14";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) =>
            facet is LoveFacet || facet is Faithfulness || facet is Justice;
    }

    /// <summary>Blasphemy: reviling the holy name of God. "Anyone who blasphemes the name of the LORD." (Leviticus 24:16)</summary>
    public sealed class Blasphemy : Irreverence
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Blasphemy";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Leviticus 24:16";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

}
