// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The grouping a catalogued virtue belongs to. Every member is a real category: there is deliberately no Unknown
    /// or None member (a virtue is never "unknown"), so the numbering starts at 1. Use a nullable
    /// <c>VirtueCategory?</c> for "no category".
    /// </summary>
    public enum VirtueCategory : uint
    {
        /// <summary>The nine fruit of the Spirit, in the order of Galatians 5:22-23.</summary>
        FruitOfTheSpirit = 1,

        /// <summary>Love, mercy and self-giving toward God and neighbour (1 Corinthians 13:4-7).</summary>
        LoveAndCompassion = 2,

        /// <summary>Justice, mercy and restoration in dealing with others (Micah 6:8).</summary>
        JusticeAndMercy = 3,

        /// <summary>Steadfast trust and reliability under God's covenant (Lamentations 3:23).</summary>
        FaithfulnessAndTrust = 4,

        /// <summary>Reverence, obedience and repentance before God (Deuteronomy 28:1).</summary>
        WorshipAndObedience = 5,

        /// <summary>Humility, truth and peaceable character (Micah 6:8; Matthew 5:9).</summary>
        WisdomAndCharacter = 6,
    }
}
