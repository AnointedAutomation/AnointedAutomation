// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Injustice: wronging others and perverting judgment. "He who justifies the wicked and he who condemns the righteous are both alike an abomination to the LORD." (Proverbs 17:15)</summary>
    public abstract class Injustice : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Injustice";

        /// <inheritdoc/>
        /// <remarks>Psalm 10:2 has ga'avah, pride (H1346).</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Psalm 10:2");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Injustice;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 17:15";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice || facet is LoveFacet;
    }
}
