// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Deceit: lying and false witness. "The LORD detests lying lips." (Proverbs 12:22; Exodus 20:16)</summary>
    public abstract class Deceit : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Deceit";

        /// <inheritdoc/>
        /// <remarks>Psalm 119:69 has zed, arrogant (H2086), beside sheqer, falsehood.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Psalm 119:69");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Deceit;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 12:22";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>Lying: a concrete Deceit sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class Lying : Deceit
    {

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
