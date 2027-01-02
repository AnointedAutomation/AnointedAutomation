// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Folly: rejecting wisdom and the fear of the LORD. "The fear of the LORD is the beginning of knowledge." (Proverbs 1:7)</summary>
    public abstract class Folly : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Folly";

        /// <inheritdoc/>
        /// <remarks>Romans 1:22 pictures pride without a word for it: claiming to be wise, they became fools.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Romans 1:22");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Folly;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 1:7";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>RejectingCorrection: a concrete Folly sin.</summary>
    public sealed class RejectingCorrection : Folly
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "RejectingCorrection";

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 12:1";
    }
}
