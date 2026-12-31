// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Irreverence: treating God and holy things lightly. "Whom have you reproached and blasphemed?" (Malachi 1:6)</summary>
    public abstract class Irreverence : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Irreverence";

        /// <inheritdoc/>
        /// <remarks>Isaiah 37:23 pictures pride without a word for it: a raised voice and eyes lifted on high against the Holy One.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Isaiah 37:23");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Irreverence;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Malachi 1:6";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }
}
