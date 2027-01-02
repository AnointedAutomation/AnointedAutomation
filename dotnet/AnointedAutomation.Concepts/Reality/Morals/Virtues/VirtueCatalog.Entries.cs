// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    public static partial class VirtueCatalog
    {

        private const string AaDuplicateLiteral1 = "Matthew 25:36";
        private const string FruitOfSpiritReference = "Galatians 5:22";

        /// <summary>
        /// Builds every catalogued virtue: the nine fruits of the Spirit first, in the order of
        /// Galatians 5:22-23, then the other virtues by category. Typed references stay within the
        /// 66-book <see cref="BibleBook"/> canon; Orthodox and deuterocanonical parallels live in
        /// <see cref="VirtueEntry.Note"/>.
        /// </summary>
        /// <returns>The entries in id order.</returns>
        private static List<VirtueEntry> BuildEntries()
        {
            List<VirtueEntry> entries = new List<VirtueEntry>(59);

            // The fruit of the Spirit (Galatians 5:22-23).
            entries.Add(Fruit(VirtueId.Love, "Love", "ἀγάπη (agapē)", "אַהֲבָה (ʾahavah)", "The first fruit in Galatians 5:22. Wisdom 3:9 joins love to the mercy God shows his holy ones.", new[] { typeof(LoveFacet) }, Ref("1 Corinthians 13:4-8"), Ref("1 John 4:8")));
            entries.Add(Fruit(VirtueId.Joy, "Joy", "χαρά (chara)", "שִׂמְחָה (śimḥah)", "Sirach 30:22 calls a joyful heart life itself and says rejoicing lengthens one's life span.", new[] { typeof(LoveFacet) }, Ref(FruitOfSpiritReference), Ref("Psalm 16:11")));
            entries.Add(Fruit(VirtueId.Peace, "Peace", "εἰρήνη (eirēnē)", "שָׁלוֹם (šalom)", "Wisdom 3:1-3 says the righteous are in God's hand and at peace.", new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref(FruitOfSpiritReference), Ref("John 14:27")));
            entries.Add(Fruit(VirtueId.Patience, "Patience", "μακροθυμία (makrothymia)", "אֶרֶךְ אַפַּיִם (ʾerek ʾappayim)", "Sirach 2:4 calls the faithful to wait patiently in humiliation.", new[] { typeof(LoveFacet) }, Ref("1 Corinthians 13:4"), Ref(FruitOfSpiritReference), Ref("Psalm 86:15")));
            entries.Add(Fruit(VirtueId.Kindness, "Kindness", "χρηστότης (chrēstotēs)", "חֶסֶד (ḥesed)", "Tobit 4:7-11 commands almsgiving and forbids turning away from the poor.", new[] { typeof(LoveFacet) }, Ref("1 Corinthians 13:4"), Ref(FruitOfSpiritReference)));
            entries.Add(Fruit(VirtueId.Goodness, "Goodness", "ἀγαθωσύνη (agathōsynē)", "טוֹב (ṭov)", "Wisdom 7:26 calls wisdom an image of God's goodness.", new[] { typeof(LoveFacet), typeof(Justice) }, Ref(FruitOfSpiritReference), Ref("Psalm 34:8")));
            entries.Add(Fruit(VirtueId.Fidelity, "Fidelity", "πίστις (pistis)", "אֱמוּנָה (ʾemunah)", "The fruit of the Spirit named faithfulness; the engine's type is Fidelity. Sirach 2:6-8 calls the faithful to trust God, make their ways straight and hope in him.", new[] { typeof(Faithfulness) }, Ref(FruitOfSpiritReference), Ref("Lamentations 3:23")));
            entries.Add(Fruit(VirtueId.Gentleness, "Gentleness", "πραΰτης (prautēs)", "עֲנָוָה (ʿanavah)", "Sirach 3:17-20 praises the gentle and humble heart.", new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Galatians 5:23"), Ref("Numbers 12:3")));
            entries.Add(Fruit(VirtueId.SelfControl, "SelfControl", "ἐγκράτεια (enkrateia)", "מֹשֵׁל בְּרוּחוֹ (mošel bəruḥo)", "Sirach 18:30-33 warns against following base desire and commends self-restraint.", new[] { typeof(Faithfulness) }, Ref("Galatians 5:23"), Ref("Proverbs 25:28")));

            // Toward God.
            entries.Add(Entry(VirtueId.Worship, "Worship", VirtueCategory.TowardGod, "The Song of the Three Young Men (Daniel 3:52-90 in the Orthodox canon) is a canticle of worship.", 0.0, new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref("Psalm 29:2"), Ref("John 4:24")));
            entries.Add(Entry(VirtueId.ObedienceToGod, "ObedienceToGod", VirtueCategory.TowardGod, "Sirach 35:1-2 counts keeping the law as an offering to God.", 0.0, new[] { typeof(Faithfulness) }, Ref("Deuteronomy 28:1"), Ref("John 14:15")));
            entries.Add(Entry(VirtueId.Repentance, "Repentance", VirtueCategory.TowardGod, "Wisdom 11:23 says God overlooks sins so that people may repent.", 0.5, new[] { typeof(Faithfulness), typeof(Mercy) }, Ref("Joel 2:13"), Ref("Luke 15:7")));
            entries.Add(Entry(VirtueId.Trust, "Trust", VirtueCategory.TowardGod, "Sirach 2:6-9 calls the faithful to trust God in trial.", 0.0, new[] { typeof(Faithfulness) }, Ref("Habakkuk 2:4"), Ref("Proverbs 3:5")));
            entries.Add(Entry(VirtueId.CovenantFaithfulness, "CovenantFaithfulness", VirtueCategory.TowardGod, "Sirach 44:1-15 sings the praises of the famous ancestors, the godly whose righteous deeds are not forgotten.", 0.0, new[] { typeof(Faithfulness) }, Ref("Lamentations 3:23"), Ref("Deuteronomy 7:9")));
            entries.Add(Entry(VirtueId.Humility, "Humility", VirtueCategory.TowardGod, "Sirach 3:17-20 teaches humility as the way to be accepted by God.", 0.0, new[] { typeof(LoveFacet), typeof(Faithfulness) }, Ref("Micah 6:8"), Ref("1 Peter 5:6")));
            entries.Add(Entry(VirtueId.Reverence, "Reverence", VirtueCategory.TowardGod, string.Empty, 0.0, new[] { typeof(Faithfulness) }, Ref("Proverbs 1:7"), Ref("Hebrews 12:28")));
            entries.Add(Entry(VirtueId.Thankfulness, "Thankfulness", VirtueCategory.TowardGod, "Sirach 51:1-12 is a psalm of thanksgiving.", 0.0, new[] { typeof(LoveFacet), typeof(Faithfulness) }, Ref("1 Thessalonians 5:18"), Ref("Psalm 100:4")));
            entries.Add(Entry(VirtueId.Contentment, "Contentment", VirtueCategory.TowardGod, "Sirach 29:21-23 counts water, bread, clothing and shelter as the main things in life.", 0.0, new[] { typeof(Faithfulness) }, Ref("1 Timothy 6:6"), Ref("Hebrews 13:5")));
            entries.Add(Entry(VirtueId.PovertyOfSpirit, "PovertyOfSpirit", VirtueCategory.TowardGod, string.Empty, 0.0, new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref("Matthew 5:3")));
            entries.Add(Entry(VirtueId.HungerForRighteousness, "HungerForRighteousness", VirtueCategory.TowardGod, string.Empty, 0.0, new[] { typeof(Justice), typeof(Faithfulness) }, Ref("Matthew 5:6")));
            entries.Add(Entry(VirtueId.Purity, "Purity", VirtueCategory.TowardGod, string.Empty, 0.0, new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref("Matthew 5:8")));

            // Toward a neighbour.
            entries.Add(Entry(VirtueId.Compassion, "Compassion", VirtueCategory.TowardNeighbor, "Tobit 4:7-11 joins compassion for the poor to almsgiving.", 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Luke 6:36"), Ref("Colossians 3:12")));
            entries.Add(Entry(VirtueId.Forgiveness, "Forgiveness", VirtueCategory.TowardNeighbor, "Sirach 28:1-7 commands forgiveness and warns the vengeful.", 0.5, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Colossians 3:13"), Ref("Matthew 6:14")));
            entries.Add(Entry(VirtueId.Hospitality, "Hospitality", VirtueCategory.TowardNeighbor, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Deuteronomy 10:19"), Ref("Hebrews 13:2")));
            entries.Add(Entry(VirtueId.Generosity, "Generosity", VirtueCategory.TowardNeighbor, "Tobit 12:8-9 says almsgiving saves from death and purges away sin.", 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Proverbs 19:17"), Ref("2 Corinthians 9:7")));
            entries.Add(Entry(VirtueId.HonoringTheVulnerable, "HonoringTheVulnerable", VirtueCategory.TowardNeighbor, "Sirach 4:1-6 forbids cheating the poor or turning away the needy.", 0.0, new[] { typeof(LoveFacet), typeof(Justice) }, Ref("Exodus 22:22"), Ref("James 1:27")));
            entries.Add(Entry(VirtueId.Peacemaking, "Peacemaking", VirtueCategory.TowardNeighbor, "Sirach 50:23-24 prays for peace in Israel in our days.", 0.0, new[] { typeof(LoveFacet), typeof(Faithfulness) }, Ref("Matthew 5:9"), Ref("Romans 12:18")));
            entries.Add(Entry(VirtueId.Friendship, "Friendship", VirtueCategory.TowardNeighbor, "Sirach 6:14-16 calls a faithful friend a sturdy shelter and a treasure.", 0.0, new[] { typeof(LoveFacet) }, Ref("Proverbs 17:17")));
            entries.Add(Entry(VirtueId.Comfort, "Comfort", VirtueCategory.TowardNeighbor, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("2 Corinthians 1:3-4"), Ref("Isaiah 40:1")));
            entries.Add(Entry(VirtueId.Meekness, "Meekness", VirtueCategory.TowardNeighbor, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Faithfulness) }, Ref("Matthew 5:5"), Ref("Psalm 37:11")));
            entries.Add(Entry(VirtueId.Mourning, "Mourning", VirtueCategory.TowardNeighbor, "Sirach 7:34 commands mourning with those who mourn and forbids avoiding those who weep.", 0.0, new[] { typeof(Mercy), typeof(LoveFacet) }, Ref("Matthew 5:4"), Ref("Romans 12:15")));
            entries.Add(Entry(VirtueId.Provision, "Provision", VirtueCategory.TowardNeighbor, string.Empty, 0.0, new[] { typeof(Mercy), typeof(LoveFacet) }, Ref("Matthew 6:26"), Ref("James 2:15-16")));
            entries.Add(Entry(VirtueId.Grace, "Grace", VirtueCategory.TowardNeighbor, "Wisdom 3:9 says grace and mercy are upon God's holy ones.", 0.75, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Ephesians 2:8"), Ref("2 Corinthians 12:9")));

            // Justice and mercy.
            entries.Add(Entry(VirtueId.Righteousness, "Righteousness", VirtueCategory.JusticeAndMercy, "Wisdom 8:7 joins the love of righteousness to self-control, prudence, justice and courage.", 0.0, new[] { typeof(Justice) }, Ref("Psalm 11:7"), Ref("Amos 5:24")));
            entries.Add(Entry(VirtueId.JustRecompense, "JustRecompense", VirtueCategory.JusticeAndMercy, string.Empty, 0.0, new[] { typeof(Justice) }, Ref("Romans 13:7"), Ref("Micah 6:8")));
            entries.Add(Entry(VirtueId.Pardon, "Pardon", VirtueCategory.JusticeAndMercy, string.Empty, 0.5, new[] { typeof(Mercy) }, Ref("Romans 5:8"), Ref("Luke 23:34")));
            entries.Add(Entry(VirtueId.Deliverance, "Deliverance", VirtueCategory.JusticeAndMercy, "Judith 9:11 calls God the helper of the oppressed and the savior of those without hope.", 0.0, new[] { typeof(Justice), typeof(Mercy) }, Ref("Exodus 3:8"), Ref("Psalm 34:17")));
            entries.Add(Entry(VirtueId.DefendingTheWeak, "DefendingTheWeak", VirtueCategory.JusticeAndMercy, string.Empty, 0.0, new[] { typeof(Justice) }, Ref("Psalm 82:3"), Ref("Proverbs 31:8-9")));
            entries.Add(Entry(VirtueId.Atonement, "Atonement", VirtueCategory.JusticeAndMercy, "Sirach 3:30 says almsgiving atones for sin.", 1.0, new[] { typeof(Justice) }, Ref("Romans 3:25"), Ref("Leviticus 16:30")));
            entries.Add(Entry(VirtueId.FeedingTheHungry, "FeedingTheHungry", VirtueCategory.JusticeAndMercy, "Tobit 1:16-17 records food given to the hungry.", 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Matthew 25:35"), Ref("Isaiah 58:7")));
            entries.Add(Entry(VirtueId.GivingDrink, "GivingDrink", VirtueCategory.JusticeAndMercy, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Matthew 25:35"), Ref("Matthew 10:42")));
            entries.Add(Entry(VirtueId.ClothingTheNaked, "ClothingTheNaked", VirtueCategory.JusticeAndMercy, "Tobit 1:17 records clothing given to the naked.", 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref(AaDuplicateLiteral1), Ref("Isaiah 58:7")));
            entries.Add(Entry(VirtueId.CaringForTheSick, "CaringForTheSick", VirtueCategory.JusticeAndMercy, "Sirach 38:1-15 honors the physician and calls for prayer in sickness.", 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref(AaDuplicateLiteral1), Ref("James 5:14")));
            entries.Add(Entry(VirtueId.VisitingThePrisoner, "VisitingThePrisoner", VirtueCategory.JusticeAndMercy, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref(AaDuplicateLiteral1), Ref("Hebrews 13:3")));

            // Courage and endurance.
            entries.Add(Entry(VirtueId.CourageousFaith, "CourageousFaith", VirtueCategory.CourageAndEndurance, "1 Maccabees 2:59-60 remembers Hananiah, Azariah and Mishael, who believed and were saved from the flame, and Daniel, rescued from the lions' mouth.", 0.0, new[] { typeof(Faithfulness) }, Ref("Joshua 1:9"), Ref("Daniel 3:17-18")));
            entries.Add(Entry(VirtueId.SelfSacrifice, "SelfSacrifice", VirtueCategory.CourageAndEndurance, "2 Maccabees 7 records the martyrdom of the seven brothers and their mother.", 0.0, new[] { typeof(LoveFacet) }, Ref("John 15:13"), Ref("Philippians 2:8")));
            entries.Add(Entry(VirtueId.Protection, "Protection", VirtueCategory.CourageAndEndurance, "Wisdom 10 tells how wisdom protected the righteous through every trial.", 0.0, new[] { typeof(LoveFacet) }, Ref("1 Corinthians 13:7"), Ref("Psalm 121:7")));
            entries.Add(Entry(VirtueId.Trustworthiness, "Trustworthiness", VirtueCategory.CourageAndEndurance, string.Empty, 0.0, new[] { typeof(Faithfulness) }, Ref("Proverbs 11:13"), Ref("Luke 16:10")));
            entries.Add(Entry(VirtueId.PromiseFulfilled, "PromiseFulfilled", VirtueCategory.CourageAndEndurance, string.Empty, 0.0, new[] { typeof(Faithfulness) }, Ref("Luke 24:44"), Ref("Joshua 21:45")));
            entries.Add(Entry(VirtueId.Endurance, "Endurance", VirtueCategory.CourageAndEndurance, "2 Maccabees 7 records the martyrs' endurance under persecution, and 4 Maccabees praises it.", 0.0, new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref("Matthew 5:10"), Ref("James 1:12")));
            entries.Add(Entry(VirtueId.Diligence, "Diligence", VirtueCategory.CourageAndEndurance, string.Empty, 0.0, new[] { typeof(Faithfulness) }, Ref("Proverbs 12:24"), Ref("Colossians 3:23")));
            entries.Add(Entry(VirtueId.Integrity, "Integrity", VirtueCategory.CourageAndEndurance, string.Empty, 0.0, new[] { typeof(Faithfulness), typeof(Justice) }, Ref("Psalm 25:21"), Ref("Proverbs 11:3")));

            // Life and truth.
            entries.Add(Entry(VirtueId.Healing, "Healing", VirtueCategory.LifeAndTruth, string.Empty, 0.0, new[] { typeof(LoveFacet), typeof(Mercy) }, Ref("Matthew 9:35"), Ref("James 5:15")));
            entries.Add(Entry(VirtueId.RestoringLife, "RestoringLife", VirtueCategory.LifeAndTruth, "2 Maccabees 7:9 and 7:14 confess the hope of resurrection.", 0.0, new[] { typeof(LoveFacet), typeof(Faithfulness) }, Ref("John 11:43"), Ref("Ezekiel 37:5")));
            entries.Add(Entry(VirtueId.CreationOrder, "CreationOrder", VirtueCategory.LifeAndTruth, "Wisdom 11:24-26 says God loves all things that exist and spares all he made.", 0.0, new[] { typeof(Faithfulness) }, Ref("Colossians 1:17"), Ref("Genesis 1:31")));
            entries.Add(Entry(VirtueId.RejoicingInTruth, "RejoicingInTruth", VirtueCategory.LifeAndTruth, string.Empty, 0.0, new[] { typeof(LoveFacet) }, Ref("1 Corinthians 13:6"), Ref("Psalm 119:160")));
            entries.Add(Entry(VirtueId.Wisdom, "Wisdom", VirtueCategory.LifeAndTruth, "Wisdom 7:25-26 calls wisdom the breath of God's power and an image of his goodness; Baruch 3:9-4:4 calls Israel to learn wisdom and walk toward her light.", 0.0, new[] { typeof(Faithfulness), typeof(LoveFacet) }, Ref("Proverbs 9:10"), Ref("James 1:5")));
            entries.Add(Entry(VirtueId.Discernment, "Discernment", VirtueCategory.LifeAndTruth, "Wisdom 9:17 says wisdom and the holy spirit are given from on high to learn God's counsel.", 0.0, new[] { typeof(Faithfulness) }, Ref("Hebrews 5:14"), Ref("1 John 4:1")));
            entries.Add(Entry(VirtueId.TeachingTruth, "TeachingTruth", VirtueCategory.LifeAndTruth, string.Empty, 0.0, new[] { typeof(LoveFacet) }, Ref("John 8:32"), Ref("2 Timothy 4:2")));

            return entries;
        }

        /// <summary>
        /// Creates a catalogued virtue without original-language terms.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <param name="name">The label.</param>
        /// <param name="category">The category.</param>
        /// <param name="note">The note, or empty.</param>
        /// <param name="restoration">How much this virtue restores broken order, from 0.0 to 1.0.</param>
        /// <param name="upholds">The <see cref="DivineAttribute"/> types the virtue upholds.</param>
        /// <param name="references">The Scripture references.</param>
        /// <returns>The entry.</returns>
        private static VirtueEntry Entry(VirtueId id, string name, VirtueCategory category, string note, double restoration, Type[] upholds, params ScriptureReference[] references) =>
            new VirtueEntry(id, name, category, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = note }, restoration, upholds, references);

        /// <summary>
        /// Creates a fruit of the Spirit with its Greek and Hebrew terms.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <param name="name">The label.</param>
        /// <param name="greekTerm">The Greek term and transliteration.</param>
        /// <param name="hebrewTerm">The Hebrew term and transliteration.</param>
        /// <param name="note">The note, or empty.</param>
        /// <param name="upholds">The <see cref="DivineAttribute"/> types the virtue upholds.</param>
        /// <param name="references">The Scripture references.</param>
        /// <returns>The entry.</returns>
        private static VirtueEntry Fruit(VirtueId id, string name, string greekTerm, string hebrewTerm, string note, Type[] upholds, params ScriptureReference[] references) =>
            new VirtueEntry(id, name, VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = greekTerm, Hebrew = hebrewTerm, Note = note }, 0.0, upholds, references);

        /// <summary>
        /// Parses a display reference into its validated parts.
        /// </summary>
        /// <param name="text">The reference text.</param>
        /// <returns>The reference.</returns>
        private static ScriptureReference Ref(string text) => ScriptureReference.Parse(text);
    }
}
