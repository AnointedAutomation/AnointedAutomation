// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Ingratitude: the unthankful heart of the last days. "Ungrateful, unholy." (2 Timothy 3:2)</summary>
    public abstract class Ingratitude : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Minor;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Ingratitude";

        /// <inheritdoc/>
        /// <remarks>2 Chronicles 32:25 has gabah lev, his heart was lifted up (H1361).</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("2 Chronicles 32:25");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Ingratitude;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "2 Timothy 3:2";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>Thanklessness: a concrete Ingratitude sin; inherits its name, gravity, Scripture, and facets</summary>
    public sealed class Thanklessness : Ingratitude
    {
    }
}
