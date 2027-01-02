// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Concepts the per-book agents asked for that were genuinely moral (not events or sacraments,
    // which are modelled as SacredMystery, and not synonyms of existing concepts). Added in the final
    // completeness audit so nothing the canon names is left unrepresented.

    /// <summary>Wisdom: skill in living by the fear of the LORD. "The fear of the LORD is the beginning of wisdom." (Proverbs 9:10)</summary>
    /// <summary>Integrity: wholeness and uprightness of heart. "May integrity and uprightness protect me." (Psalm 25:21)</summary>
    /// <summary>Reverence: the fear of the LORD. "The fear of the LORD is the beginning of knowledge." (Proverbs 1:7)</summary>
    /// <summary>Thankfulness: gratitude to God in all things. "Give thanks in all circumstances." (1 Thessalonians 5:18)</summary>
    /// <summary>Contentment: peace with what God provides. "Godliness with contentment is great gain." (1 Timothy 6:6)</summary>
    /// <summary>Diligence: faithful, hardworking stewardship. "Diligent hands will rule." (Proverbs 12:24)</summary>
    /// <summary>Discernment: the trained sense to distinguish good from evil. (Hebrews 5:14)</summary>
    /// <summary>Friendship: loyal love between companions. "A friend loves at all times." (Proverbs 17:17)</summary>
    /// <summary>Grace: undeserved favor and kindness shown. "By grace you have been saved." (Ephesians 2:8)</summary>
    /// <summary>Provision: meeting the needs of the dependent. "Your heavenly Father feeds them." (Matthew 6:26)</summary>
    /// <summary>Comfort: consoling the afflicted. "The God of all comfort." (2 Corinthians 1:3-4)</summary>
    /// <summary>Cruelty: hardhearted infliction of suffering. "A cruel man brings trouble on himself." (Proverbs 11:17)</summary>
    public sealed class Cruelty : MoralConcept
    {
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public override string Name => "Cruelty";
        /// <inheritdoc/>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Scripture => "Proverbs 11:17";
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) =>
            facet is LoveFacet || facet is Mercy || facet is Justice;
    }
}
