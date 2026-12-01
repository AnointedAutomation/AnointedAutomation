// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Concepts the per-book agents asked for that were genuinely moral (not events or sacraments,
    // which are modelled as SacredMystery, and not synonyms of existing concepts). Added in the final
    // completeness audit so nothing the canon names is left unrepresented.

    /// <summary>Wisdom: skill in living by the fear of the LORD. "The fear of the LORD is the beginning of wisdom." (Proverbs 9:10)</summary>
    public sealed class Wisdom : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Wisdom";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 9:10";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>Integrity: wholeness and uprightness of heart. "May integrity and uprightness protect me." (Psalm 25:21)</summary>
    public sealed class Integrity : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Integrity";
        /// <inheritdoc/>
        public override string Scripture => "Psalm 25:21";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness || facet is Justice;
    }

    /// <summary>Reverence: the fear of the LORD. "The fear of the LORD is the beginning of knowledge." (Proverbs 1:7)</summary>
    public sealed class Reverence : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Reverence";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 1:7";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Thankfulness: gratitude to God in all things. "Give thanks in all circumstances." (1 Thessalonians 5:18)</summary>
    public sealed class Thankfulness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Thankfulness";
        /// <inheritdoc/>
        public override string Scripture => "1 Thessalonians 5:18";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>Contentment: peace with what God provides. "Godliness with contentment is great gain." (1 Timothy 6:6)</summary>
    public sealed class Contentment : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Contentment";
        /// <inheritdoc/>
        public override string Scripture => "1 Timothy 6:6";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Diligence: faithful, hardworking stewardship. "Diligent hands will rule." (Proverbs 12:24)</summary>
    public sealed class Diligence : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Diligence";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 12:24";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Discernment: the trained sense to distinguish good from evil. (Hebrews 5:14)</summary>
    public sealed class Discernment : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Discernment";
        /// <inheritdoc/>
        public override string Scripture => "Hebrews 5:14";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Friendship: loyal love between companions. "A friend loves at all times." (Proverbs 17:17)</summary>
    public sealed class Friendship : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Friendship";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 17:17";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Grace: undeserved favor and kindness shown. "By grace you have been saved." (Ephesians 2:8)</summary>
    public sealed class Grace : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Grace";
        /// <inheritdoc/>
        public override string Scripture => "Ephesians 2:8";
        /// <inheritdoc/>
        public override double Restoration => 0.75;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Provision: meeting the needs of the dependent. "Your heavenly Father feeds them." (Matthew 6:26)</summary>
    public sealed class Provision : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Provision";
        /// <inheritdoc/>
        public override string Scripture => "Matthew 6:26";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Mercy || facet is LoveFacet;
    }

    /// <summary>Comfort: consoling the afflicted. "The God of all comfort." (2 Corinthians 1:3-4)</summary>
    public sealed class Comfort : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Comfort";
        /// <inheritdoc/>
        public override string Scripture => "2 Corinthians 1:3-4";
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Cruelty: hardhearted infliction of suffering. "A cruel man brings trouble on himself." (Proverbs 11:17)</summary>
    public sealed class Cruelty : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Cruelty";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 11:17";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) =>
            facet is LoveFacet || facet is Mercy || facet is Justice;
    }

    /// <summary>Tyranny: oppressive, unjust rule over the powerless. "When the wicked rule, the people groan." (Proverbs 29:2)</summary>
    public sealed class Tyranny : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Tyranny";
        /// <inheritdoc/>
        public override string Scripture => "Proverbs 29:2";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice || facet is LoveFacet;
    }

    /// <summary>Plunder: violent seizing of others' goods. "Woe to you who have plundered." (Isaiah 33:1)</summary>
    public sealed class Plunder : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Plunder";
        /// <inheritdoc/>
        public override string Scripture => "Isaiah 33:1";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Justice;
    }

    /// <summary>Sacrilege: profaning what is holy to God. "You who abhor idols, do you rob temples?" (Romans 2:22; Daniel 5)</summary>
    public sealed class Sacrilege : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Sacrilege";
        /// <inheritdoc/>
        public override string Scripture => "Romans 2:22";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Grave;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Hypocrisy: an outward form of godliness denying its power. "Inside you are full of hypocrisy." (Matthew 23:28)</summary>
    public sealed class Hypocrisy : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Hypocrisy";
        /// <inheritdoc/>
        public override string Scripture => "Matthew 23:28";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>Simony: trafficking in the holy things of God for gain. "May your money perish with you!" (Acts 8:20)</summary>
    public sealed class Simony : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => "Simony";
        /// <inheritdoc/>
        public override string Scripture => "Acts 8:20";
        /// <inheritdoc/>
        public override Gravity Gravity => Gravity.Serious;
        /// <inheritdoc/>
        public override bool Violates(DivineAttribute facet) => facet is Faithfulness || facet is Justice;
    }
}
