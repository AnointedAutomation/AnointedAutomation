// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Idolatry: worship turned from God to dead idols. "You shall have no other gods before me." (Exodus 20:3)</summary>
    public abstract class Idolatry : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Idolatry";

        /// <inheritdoc/>
        /// <remarks>Romans 1:22-23 pictures pride without a word for it: claiming to be wise, they became fools and exchanged the glory of God for idols.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Romans 1:22-23");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Idolatry;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Exodus 20:3";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>FalseWorship: a concrete Idolatry sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class FalseWorship : Idolatry
    {
    }
}
