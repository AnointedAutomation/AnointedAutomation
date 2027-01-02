// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Greed: the love of money that grasps at the expense of others. (1 Timothy 6:10). The Greek has no article: the love of money is a root, not the only one.</summary>
    public abstract class Greed : Pride
    {
        private static readonly ScriptureReference[] AdditionalRoots =
        {
            ScriptureReference.Parse("1 Timothy 6:10")
        };

        /// <inheritdoc/>
        [JsonIgnore]
        public override IReadOnlyList<ScriptureReference> AlsoRootedIn => AdditionalRoots;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Greed";

        /// <inheritdoc/>
        /// <remarks>Habakkuk 2:5 has yahir, haughty (H3093).</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Habakkuk 2:5");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Greed;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "1 Timothy 6:10";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet || facet is Justice;
    }

    /// <summary>LoveOfMoney: a concrete Greed sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class LoveOfMoney : Greed
    {
    }
}
