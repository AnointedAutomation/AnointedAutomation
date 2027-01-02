// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Sloth: the sluggard's refusal of his charge. "A little sleep, a little slumber ... and poverty will come." (Proverbs 6:10-11; 2 Thessalonians 3:10)</summary>
    public abstract class Sloth : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Minor;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Sloth";

        /// <inheritdoc/>
        /// <remarks>Proverbs 26:16 pictures pride without a word for it: the sluggard is wiser in his own eyes.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Proverbs 26:16");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Sloth;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 6:10-11";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Laziness: a concrete Sloth sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class Laziness : Sloth
    {
    }
}
