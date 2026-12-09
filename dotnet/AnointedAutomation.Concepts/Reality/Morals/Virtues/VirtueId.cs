// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Stable numeric id of every catalogued virtue. Ids are never reused or renumbered. The nine
    /// fruits of the Spirit come first, in the order of Galatians 5:22-23, followed by the other
    /// virtues grouped by <see cref="VirtueCategory"/>. Every member is a real virtue: there is
    /// deliberately no Unknown or None member and nothing is numbered 0, because a virtue is never
    /// "unknown". Use a nullable <c>VirtueId?</c> for "no virtue". Persist the number.
    /// </summary>
    public enum VirtueId : uint
    {
        /// <summary>Love, the first fruit of the Spirit (1 Corinthians 13:4-8; 1 John 4:8).</summary>
        Love = 1,

        /// <summary>Joy, a fruit of the Spirit (Galatians 5:22).</summary>
        Joy = 2,

        /// <summary>Peace, a fruit of the Spirit (Galatians 5:22).</summary>
        Peace = 3,

        /// <summary>Patience, a fruit of the Spirit (Galatians 5:22).</summary>
        Patience = 4,

        /// <summary>Kindness, a fruit of the Spirit (Galatians 5:22).</summary>
        Kindness = 5,

        /// <summary>Goodness, a fruit of the Spirit (Galatians 5:22).</summary>
        Goodness = 6,

        /// <summary>Fidelity, the fruit of the Spirit named faithfulness (Galatians 5:22).</summary>
        Fidelity = 7,

        /// <summary>Gentleness, a fruit of the Spirit (Galatians 5:23).</summary>
        Gentleness = 8,

        /// <summary>Self-control, a fruit of the Spirit (Galatians 5:23).</summary>
        SelfControl = 9,

        /// <summary>Worship of God (Psalm 29:2; John 4:24).</summary>
        Worship = 10,

        /// <summary>Obedience to God (Deuteronomy 28:1; John 14:15).</summary>
        ObedienceToGod = 11,

        /// <summary>Repentance, turning back from sin to God (Joel 2:13; Luke 15:7).</summary>
        Repentance = 12,

        /// <summary>Trust in God's faithfulness (Habakkuk 2:4; Proverbs 3:5).</summary>
        Trust = 13,

        /// <summary>Covenant faithfulness, keeping one's promise (Lamentations 3:23; Deuteronomy 7:9).</summary>
        CovenantFaithfulness = 14,

        /// <summary>Humility before God and others (Micah 6:8; 1 Peter 5:6).</summary>
        Humility = 15,

        /// <summary>Reverence, the fear of the LORD (Proverbs 1:7; Hebrews 12:28).</summary>
        Reverence = 16,

        /// <summary>Thankfulness to God in all things (1 Thessalonians 5:18; Psalm 100:4).</summary>
        Thankfulness = 17,

        /// <summary>Contentment with what God provides (1 Timothy 6:6; Hebrews 13:5).</summary>
        Contentment = 18,

        /// <summary>Poverty of spirit, the first Beatitude (Matthew 5:3).</summary>
        PovertyOfSpirit = 19,

        /// <summary>Hungering and thirsting for righteousness (Matthew 5:6).</summary>
        HungerForRighteousness = 20,

        /// <summary>Purity of heart (Matthew 5:8).</summary>
        Purity = 21,

        /// <summary>Compassion, mercy to the afflicted (Luke 6:36; Colossians 3:12).</summary>
        Compassion = 22,

        /// <summary>Forgiveness, releasing the debt as the Lord forgave (Colossians 3:13; Matthew 6:14).</summary>
        Forgiveness = 23,

        /// <summary>Hospitality, welcoming the stranger (Deuteronomy 10:19; Hebrews 13:2).</summary>
        Hospitality = 24,

        /// <summary>Generosity, open-handed giving to the needy (Proverbs 19:17; 2 Corinthians 9:7).</summary>
        Generosity = 25,

        /// <summary>Honoring the vulnerable: the widow, the orphan, the child (Exodus 22:22; James 1:27).</summary>
        HonoringTheVulnerable = 26,

        /// <summary>Peacemaking between the estranged (Matthew 5:9; Romans 12:18).</summary>
        Peacemaking = 27,

        /// <summary>Friendship, loyal love between companions (Proverbs 17:17).</summary>
        Friendship = 28,

        /// <summary>Comfort, consoling the afflicted (2 Corinthians 1:3-4; Isaiah 40:1).</summary>
        Comfort = 29,

        /// <summary>Meekness, strength surrendered to God (Matthew 5:5; Psalm 37:11).</summary>
        Meekness = 30,

        /// <summary>Mourning over sin and loss (Matthew 5:4; Romans 12:15).</summary>
        Mourning = 31,

        /// <summary>Provision, meeting the needs of the dependent (Matthew 6:26; James 2:15-16).</summary>
        Provision = 32,

        /// <summary>Grace, undeserved favor and kindness (Ephesians 2:8; 2 Corinthians 12:9).</summary>
        Grace = 33,

        /// <summary>Righteousness (Psalm 11:7; Amos 5:24).</summary>
        Righteousness = 34,

        /// <summary>Just recompense, rendering to each what is due (Romans 13:7; Micah 6:8).</summary>
        JustRecompense = 35,

        /// <summary>Pardon, sparing the guilty (Romans 5:8; Luke 23:34).</summary>
        Pardon = 36,

        /// <summary>Deliverance, rescuing the oppressed (Exodus 3:8; Psalm 34:17).</summary>
        Deliverance = 37,

        /// <summary>Defending the weak (Psalm 82:3; Proverbs 31:8-9).</summary>
        DefendingTheWeak = 38,

        /// <summary>Atonement, paying the debt that justice requires (Romans 3:25; Leviticus 16:30).</summary>
        Atonement = 39,

        /// <summary>Feeding the hungry, a work of mercy (Matthew 25:35; Isaiah 58:7).</summary>
        FeedingTheHungry = 40,

        /// <summary>Giving drink to the thirsty, a work of mercy (Matthew 25:35; Matthew 10:42).</summary>
        GivingDrink = 41,

        /// <summary>Clothing the naked, a work of mercy (Matthew 25:36; Isaiah 58:7).</summary>
        ClothingTheNaked = 42,

        /// <summary>Caring for the sick, a work of mercy (Matthew 25:36; James 5:14).</summary>
        CaringForTheSick = 43,

        /// <summary>Visiting the prisoner, a work of mercy (Matthew 25:36; Hebrews 13:3).</summary>
        VisitingThePrisoner = 44,

        /// <summary>Courageous faithfulness under threat (Joshua 1:9; Daniel 3:17-18).</summary>
        CourageousFaith = 45,

        /// <summary>Self-sacrifice, laying down one's life (John 15:13; Philippians 2:8).</summary>
        SelfSacrifice = 46,

        /// <summary>Protection, love that always protects (1 Corinthians 13:7; Psalm 121:7).</summary>
        Protection = 47,

        /// <summary>Trustworthiness, a faithful keeper of confidence and covenant (Proverbs 11:13; Luke 16:10).</summary>
        Trustworthiness = 48,

        /// <summary>The promise fulfilled, God keeping His word across history (Luke 24:44; Joshua 21:45).</summary>
        PromiseFulfilled = 49,

        /// <summary>Endurance under persecution (Matthew 5:10; James 1:12).</summary>
        Endurance = 50,

        /// <summary>Diligence, faithful and hardworking stewardship (Proverbs 12:24; Colossians 3:23).</summary>
        Diligence = 51,

        /// <summary>Integrity, wholeness and uprightness of heart (Psalm 25:21; Proverbs 11:3).</summary>
        Integrity = 52,

        /// <summary>Healing the sick (Matthew 9:35; James 5:15).</summary>
        Healing = 53,

        /// <summary>Restoring life, reversing death itself (John 11:43; Ezekiel 37:5).</summary>
        RestoringLife = 54,

        /// <summary>Upholding the order of creation (Colossians 1:17; Genesis 1:31).</summary>
        CreationOrder = 55,

        /// <summary>Rejoicing in the truth (1 Corinthians 13:6; Psalm 119:160).</summary>
        RejoicingInTruth = 56,

        /// <summary>Wisdom, skill in living by the fear of the LORD (Proverbs 9:10; James 1:5).</summary>
        Wisdom = 57,

        /// <summary>Discernment, the trained sense to distinguish good from evil (Hebrews 5:14; 1 John 4:1).</summary>
        Discernment = 58,

        /// <summary>Teaching the truth (John 8:32; 2 Timothy 4:2).</summary>
        TeachingTruth = 59,
    }
}
