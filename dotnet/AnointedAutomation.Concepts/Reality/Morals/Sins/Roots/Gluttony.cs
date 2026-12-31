// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Gluttony: the belly made a god. "Their god is their stomach." (Philippians 3:19; Proverbs 23:21). Ezekiel 16:49 names it beside pride: ga'on, pride (H1347), beside fullness of bread.</summary>
    public abstract class Gluttony : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Minor;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Gluttony";

        /// <inheritdoc/>
        /// <remarks>Ezekiel 16:49 has ga'on, pride (H1347), beside fullness of bread.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Ezekiel 16:49");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Gluttony;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 23:21";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Overindulgence: a concrete Gluttony sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class Overindulgence : Gluttony
    {
    }
}
