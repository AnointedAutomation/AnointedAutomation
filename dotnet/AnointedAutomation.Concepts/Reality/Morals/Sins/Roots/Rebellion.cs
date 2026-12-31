// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Rebellion against God. "Rebellion is like the sin of divination." (1 Samuel 15:23)</summary>
    public abstract class Rebellion : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Rebellion";

        /// <inheritdoc/>
        /// <remarks>Nehemiah 9:16 has zud, act arrogantly (H2102).</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Nehemiah 9:16");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Rebellion;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "1 Samuel 15:23";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>Defiance: a concrete Rebellion sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class Defiance : Rebellion
    {
    }
}
