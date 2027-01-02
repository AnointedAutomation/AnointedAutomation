// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>Cowardice: shrinking from faithfulness through fear. "The cowardly ... will have their part in the lake that burns with fire." (Revelation 21:8). The Greek word is deilos, cowardly; ordinary fear is not the sin.</summary>
    public abstract class Cowardice : Pride
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Serious;

        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "Cowardice";

        /// <inheritdoc/>
        /// <remarks>No verse ties cowardice to pride directly.</remarks>
        [JsonIgnore]
        public override ScriptureReference? PrideWitness => null;

        /// <inheritdoc/>
        [JsonIgnore]
        public override SinRoot Root => SinRoot.Cowardice;

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Revelation 21:8";

        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>FearOfMan: a concrete Cowardice sin.</summary>
    public sealed class FearOfMan : Cowardice
    {
        /// <inheritdoc/>
        [JsonPropertyOrder(-2000)]
        public override string Name => "FearOfMan";

        /// <inheritdoc/>
        [JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 29:25";
    }
}
