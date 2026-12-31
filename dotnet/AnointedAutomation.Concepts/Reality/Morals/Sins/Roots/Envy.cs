// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Envy: "Love does not envy." (1 Corinthians 13:4)</summary>
    public abstract class Envy : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Minor;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Envy";

        /// <inheritdoc/>
        /// <remarks>1 Timothy 6:4 has typhoo, puffed up; phthonos (envy) and eris (strife) come from it.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("1 Timothy 6:4");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Envy;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "1 Corinthians 13:4";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>EnvyOfNeighbor: a concrete Envy sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class EnvyOfNeighbor : Envy
    {
    }
}
