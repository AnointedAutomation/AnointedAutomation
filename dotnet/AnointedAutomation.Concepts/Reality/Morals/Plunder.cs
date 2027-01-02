// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Plunder: violent seizing of others' goods. "Woe to you who have plundered." (Isaiah 33:1)</summary>
    public sealed class Plunder : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Plunder";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Isaiah 33:1";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice;
    }
}
