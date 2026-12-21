// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A sacred mystery: a redemptive act of God or a sacrament of the Church, not a moral virtue or
    /// sin but a holy work in which the whole character of God is present. The engine previously
    /// could only model the moral character of an act; the per-book agents kept reaching for the
    /// Incarnation, the Resurrection, the Eucharist, and could only approximate them with adjacent
    /// virtues. A mystery is its own kind of concept: it embodies every facet of God's character at
    /// once, so it reads as a fully coherent divine act that destabilizes nothing.
    /// </summary>
    public abstract class SacredMystery : MoralConcept
    {
        /// <summary>A holy mystery embodies the whole character of God; it offends no facet.</summary>
        /// <param name="facet">A facet of God's character.</param>
        /// <returns>Always <c>true</c>: the mystery upholds every facet.</returns>
        public override bool Upholds(DivineAttribute facet)
        {
            return true;
        }
    }

    /// <summary>The Incarnation: "the Word became flesh and made his dwelling among us." (John 1:14)</summary>
    public sealed class Incarnation : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Incarnation";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "John 1:14";
    }

    /// <summary>The Resurrection: "he was raised on the third day." (1 Corinthians 15:4)</summary>
    public sealed class Resurrection : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Resurrection";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "1 Corinthians 15:4";
    }

    /// <summary>The Transfiguration: "his face shone like the sun." (Matthew 17:2)</summary>
    public sealed class Transfiguration : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Transfiguration";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Matthew 17:2";
    }

    /// <summary>The Ascension: "he was taken up before their very eyes." (Acts 1:9)</summary>
    public sealed class Ascension : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Ascension";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Acts 1:9";
    }

    /// <summary>Pentecost: "all of them were filled with the Holy Spirit." (Acts 2:4)</summary>
    public sealed class Pentecost : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Pentecost";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Acts 2:4";
    }

    /// <summary>The Eucharist: "This is my body given for you; do this in remembrance of me." (Luke 22:19)</summary>
    public sealed class Eucharist : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Eucharist";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Luke 22:19";
    }

    /// <summary>Baptism: "baptizing them in the name of the Father and of the Son and of the Holy Spirit." (Matthew 28:19)</summary>
    public sealed class Baptism : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Baptism";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Matthew 28:19";
    }

    /// <summary>Ordination: the laying on of hands to set apart for ministry. (Acts 6:6; 1 Timothy 4:14)</summary>
    public sealed class Ordination : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Ordination";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Acts 6:6";
    }

    /// <summary>Divine revelation: "God ... has spoken to us by his Son." (Hebrews 1:1-2)</summary>
    public sealed class DivineRevelation : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "DivineRevelation";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Hebrews 1:1-2";
    }

    /// <summary>The new creation: "I am making everything new." (Revelation 21:5)</summary>
    public sealed class NewCreation : SacredMystery
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "NewCreation";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Revelation 21:5";
    }
}
