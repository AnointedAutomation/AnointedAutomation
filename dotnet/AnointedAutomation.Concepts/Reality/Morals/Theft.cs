// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Theft: taking what is not due. "You shall not steal." (Exodus 20:15)</summary>
    public sealed class Theft : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Theft";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:15";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice;

        // Context-sensitive: eating from a neighbour's field as you pass through, in real need, is a
        // provision of the Law, not theft (Deuteronomy 23:24-25; the disciples plucking grain, Matthew 12:1).
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet, Act act)
        {
            if (act.InContextOf(new Circumstance("direNeed")))
            {
                return false;
            }

            return Violates(facet);
        }
    }
}
