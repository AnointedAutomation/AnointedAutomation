// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Sabbath breaking: profaning the day God hallowed. "Remember the Sabbath day, to keep it holy." (Exodus 20:8)</summary>
    public sealed class SabbathBreaking : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "SabbathBreaking";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:8";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;

        // Context-sensitive: "it is lawful to do good on the Sabbath." (Matthew 12:11-12) A work of
        // mercy on the Sabbath does not break it; the Lord of the Sabbath wills mercy, not legalism.
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet, Act act)
        {
            if (act.InContextOf(new Circumstance("workOfMercy")))
            {
                return false;
            }

            return Violates(facet);
        }
    }
}
