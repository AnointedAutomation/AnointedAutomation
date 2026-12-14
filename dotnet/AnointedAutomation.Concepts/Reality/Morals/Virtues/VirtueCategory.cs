// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The grouping a catalogued virtue belongs to. Every member is a real category: there is
    /// deliberately no Unknown or None member, so the numbering starts at 1. Use a nullable
    /// <c>VirtueCategory?</c> for "no category".
    /// </summary>
    public enum VirtueCategory : uint
    {
        /// <summary>The nine fruits of the Spirit, in the order of Galatians 5:22-23.</summary>
        FruitOfTheSpirit = 1,

        /// <summary>Toward God directly: worship, obedience, repentance, trust, covenant faithfulness, humility, reverence, thankfulness, contentment, poverty of spirit, hunger for righteousness and purity (Matthew 22:37).</summary>
        TowardGod = 2,

        /// <summary>Toward a neighbour: compassion, forgiveness, hospitality, generosity, honor for the vulnerable, peacemaking, friendship, comfort, meekness, mourning, provision and grace (Leviticus 19:18).</summary>
        TowardNeighbor = 3,

        /// <summary>Justice and mercy: righteousness, just recompense, pardon, deliverance, defense of the weak, atonement and the works of mercy (Micah 6:8).</summary>
        JusticeAndMercy = 4,

        /// <summary>Courage and endurance: courageous faith, self-sacrifice, protection, trustworthiness, the promise fulfilled, endurance, diligence and integrity (Joshua 1:9).</summary>
        CourageAndEndurance = 5,

        /// <summary>Life and truth: healing, restoring life, the order of creation, rejoicing in the truth, wisdom, discernment and teaching the truth (John 8:32).</summary>
        LifeAndTruth = 6,
    }
}
