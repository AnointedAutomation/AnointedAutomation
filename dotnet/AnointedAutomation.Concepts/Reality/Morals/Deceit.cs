// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{

    /// <summary>Deceit: lying and false witness. "The LORD detests lying lips." (Proverbs 12:22; Exodus 20:16)</summary>
    public sealed class Deceit : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Deceit";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 12:22";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;

        // Context-sensitive: a deception to shield the innocent from those who would murder them is
        // not the lie God condemns. Rahab hid the spies (Joshua 2; commended in Hebrews 11:31), and
        // the Hebrew midwives deceived Pharaoh and God dealt well with them (Exodus 1:19-21).
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet, Act act)
        {
            if (act.InContextOf(new Circumstance("protectingInnocentLife")))
            {
                return false;
            }

            return Violates(facet);
        }
    }
}
