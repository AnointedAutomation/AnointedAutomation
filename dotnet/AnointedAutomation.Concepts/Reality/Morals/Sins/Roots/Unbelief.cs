// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Unbelief: refusal to trust God and His word. "Take care, brethren, that there not be in any one of you an evil, unbelieving heart." (Hebrews 3:12)</summary>
    public abstract class Unbelief : Pride
    {
        private static readonly ScriptureReference[] AdditionalRoots =
        {
            ScriptureReference.Parse("Romans 14:23")
        };

        /// <inheritdoc/>
        [JsonIgnore]
        public override IReadOnlyList<ScriptureReference> AlsoRootedIn => AdditionalRoots;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Unbelief";

        /// <inheritdoc/>
        /// <remarks>Psalm 10:4 has gobah, haughtiness (H1363).</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => ScriptureReference.Parse("Psalm 10:4");

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Unbelief;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Hebrews 3:12";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>HardnessOfHeart: a concrete Unbelief sin.</summary>
    public sealed class HardnessOfHeart : Unbelief
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "HardnessOfHeart";

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Hebrews 3:15";
    }

    /// <summary>Apostasy: a concrete Unbelief sin.</summary>
    public sealed class Apostasy : Unbelief
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Apostasy";

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Hebrews 6:6";
    }
}
