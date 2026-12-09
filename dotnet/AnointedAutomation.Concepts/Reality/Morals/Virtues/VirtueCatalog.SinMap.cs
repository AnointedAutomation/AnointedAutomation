// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    public static partial class VirtueCatalog
    {
        private static readonly IReadOnlyDictionary<SinCategory, IReadOnlyList<VirtueId>> CategoryVirtues = BuildCategoryVirtues();
        private static readonly IReadOnlyDictionary<SinId, IReadOnlyList<VirtueId>> SinVirtues = BuildSinVirtues();

        /// <summary>
        /// Gets the virtues that oppose a catalogued sin. A sin listed with its own opposition keeps it; every other
        /// catalogued sin answers through its category, so every sin has at least one opposing virtue. The omitted
        /// placeholder has none.
        /// </summary>
        /// <param name="sin">The sin id.</param>
        /// <returns>The opposing virtues, in catalogue order; empty only for the omitted placeholder.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued.</exception>
        public static IReadOnlyList<VirtueId> Opposing(SinId sin)
        {
            SinEntry entry = SinCatalog.Get(sin);
            if (entry.IsOmitted)
            {
                return EmptyVirtues;
            }

            if (SinVirtues.TryGetValue(sin, out IReadOnlyList<VirtueId>? listed))
            {
                return listed;
            }

            return Opposing(entry.RequiredCategory);
        }

        /// <summary>
        /// Gets the virtues that oppose every sin of a category, which is how a sin without its own opposition is
        /// answered.
        /// </summary>
        /// <param name="category">The sin category.</param>
        /// <returns>The opposing virtues, in catalogue order.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when no virtues oppose the category.</exception>
        public static IReadOnlyList<VirtueId> Opposing(SinCategory category)
        {
            if (!CategoryVirtues.TryGetValue(category, out IReadOnlyList<VirtueId>? virtues))
            {
                throw new KeyNotFoundException("No virtues oppose sin category " + category + ".");
            }

            return virtues;
        }

        /// <summary>
        /// Gets the catalogued sins that a virtue opposes.
        /// </summary>
        /// <param name="virtue">The virtue id.</param>
        /// <returns>The non-omitted sins, in catalogue order.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the virtue id is not catalogued.</exception>
        public static IReadOnlyList<SinEntry> SinsOpposing(VirtueId virtue)
        {
            Get(virtue);
            List<SinEntry> sins = new List<SinEntry>();
            foreach (SinEntry entry in SinCatalog.All)
            {
                if (entry.IsOmitted)
                {
                    continue;
                }

                IReadOnlyList<VirtueId> virtues = Opposing(entry.Id);
                foreach (VirtueId candidate in virtues)
                {
                    if (candidate == virtue)
                    {
                        sins.Add(entry);
                        break;
                    }
                }
            }

            return sins.AsReadOnly();
        }

        private static readonly IReadOnlyList<VirtueId> EmptyVirtues = System.Array.AsReadOnly(new VirtueId[0]);

        private static IReadOnlyDictionary<SinCategory, IReadOnlyList<VirtueId>> BuildCategoryVirtues()
        {
            Dictionary<SinCategory, IReadOnlyList<VirtueId>> map = new Dictionary<SinCategory, IReadOnlyList<VirtueId>>();
            map.Add(SinCategory.AgainstGod, ReadOnly(VirtueId.Faithfulness, VirtueId.ObedienceToGod, VirtueId.Trust, VirtueId.Worship));
            map.Add(SinCategory.FalseWorshipAndOccult, ReadOnly(VirtueId.Worship, VirtueId.Faithfulness, VirtueId.Trust));
            map.Add(SinCategory.ScriptureAndDoctrine, ReadOnly(VirtueId.TeachingTruth, VirtueId.ObedienceToGod, VirtueId.RejoicingInTruth));
            map.Add(SinCategory.Speech, ReadOnly(VirtueId.Kindness, VirtueId.Gentleness, VirtueId.Peacemaking, VirtueId.RejoicingInTruth));
            map.Add(SinCategory.AgainstOthers, ReadOnly(VirtueId.Love, VirtueId.Compassion, VirtueId.Kindness, VirtueId.Righteousness, VirtueId.Generosity));
            map.Add(SinCategory.AngerAndViolence, ReadOnly(VirtueId.Peacemaking, VirtueId.Gentleness, VirtueId.SelfControl, VirtueId.Forgiveness, VirtueId.Patience));
            map.Add(SinCategory.Sexual, ReadOnly(VirtueId.SelfControl, VirtueId.CovenantFaithfulness, VirtueId.Love));
            map.Add(SinCategory.GreedAndMoney, ReadOnly(VirtueId.Generosity, VirtueId.SelfControl, VirtueId.Trust, VirtueId.Love));
            map.Add(SinCategory.DishonestyAndTheft, ReadOnly(VirtueId.Trustworthiness, VirtueId.RejoicingInTruth, VirtueId.JustRecompense, VirtueId.Atonement));
            map.Add(SinCategory.Pride, ReadOnly(VirtueId.Humility, VirtueId.Love, VirtueId.ObedienceToGod));
            map.Add(SinCategory.HeartAndMind, ReadOnly(VirtueId.Peace, VirtueId.Trust, VirtueId.Joy, VirtueId.SelfControl));
            map.Add(SinCategory.BodyAndExcess, ReadOnly(VirtueId.SelfControl, VirtueId.Gentleness, VirtueId.Patience));
            map.Add(SinCategory.FamilyAndMarriage, ReadOnly(VirtueId.CovenantFaithfulness, VirtueId.Love, VirtueId.Kindness, VirtueId.ObedienceToGod));
            map.Add(SinCategory.AuthorityAndWork, ReadOnly(VirtueId.ObedienceToGod, VirtueId.Trustworthiness, VirtueId.JustRecompense));
            map.Add(SinCategory.Omission, ReadOnly(VirtueId.Compassion, VirtueId.Generosity, VirtueId.Kindness, VirtueId.DefendingTheWeak));
            map.Add(SinCategory.Worldliness, ReadOnly(VirtueId.SelfControl, VirtueId.Love, VirtueId.Faithfulness, VirtueId.Trust));
            map.Add(SinCategory.Leadership, ReadOnly(VirtueId.Humility, VirtueId.TeachingTruth, VirtueId.JustRecompense, VirtueId.CourageousFaith));
            map.Add(SinCategory.AgainstBelievers, ReadOnly(VirtueId.Love, VirtueId.Kindness, VirtueId.Forgiveness, VirtueId.Peacemaking));
            return map;
        }

        private static IReadOnlyDictionary<SinId, IReadOnlyList<VirtueId>> BuildSinVirtues()
        {
            Dictionary<SinId, IReadOnlyList<VirtueId>> map = new Dictionary<SinId, IReadOnlyList<VirtueId>>();
            map.Add(SinId.Abortion, ReadOnly(VirtueId.Protection, VirtueId.DefendingTheWeak, VirtueId.Compassion));
            map.Add(SinId.Adultery, ReadOnly(VirtueId.CovenantFaithfulness, VirtueId.SelfControl, VirtueId.Faithfulness));
            map.Add(SinId.Anxious, ReadOnly(VirtueId.Trust, VirtueId.Peace, VirtueId.Faithfulness));
            map.Add(SinId.Backbiting, ReadOnly(VirtueId.Kindness, VirtueId.Peacemaking, VirtueId.Trustworthiness));
            map.Add(SinId.BoastingIsEvil, ReadOnly(VirtueId.Humility, VirtueId.Love));
            map.Add(SinId.ConceitedPride, ReadOnly(VirtueId.Humility, VirtueId.Love));
            map.Add(SinId.CovetousnessAnInsatiableDesireForWorldlyGain, ReadOnly(VirtueId.Generosity, VirtueId.SelfControl, VirtueId.Trust));
            map.Add(SinId.CursingTheLordsName, ReadOnly(VirtueId.Worship, VirtueId.RejoicingInTruth));
            map.Add(SinId.DisobedientToParents, ReadOnly(VirtueId.ObedienceToGod, VirtueId.CovenantFaithfulness, VirtueId.Humility));
            map.Add(SinId.DivorceExceptForCertainConditions, ReadOnly(VirtueId.CovenantFaithfulness, VirtueId.Faithfulness, VirtueId.Forgiveness));
            map.Add(SinId.Envy, ReadOnly(VirtueId.Love, VirtueId.Joy, VirtueId.Generosity));
            map.Add(SinId.FearBeingAfraidBeingFearful, ReadOnly(VirtueId.Trust, VirtueId.CourageousFaith, VirtueId.Peace));
            map.Add(SinId.FilthyConversation, ReadOnly(VirtueId.Gentleness, VirtueId.SelfControl, VirtueId.RejoicingInTruth));
            map.Add(SinId.Fornication, ReadOnly(VirtueId.SelfControl, VirtueId.CovenantFaithfulness, VirtueId.Love));
            map.Add(SinId.Greediness, ReadOnly(VirtueId.Generosity, VirtueId.SelfControl, VirtueId.Trust));
            map.Add(SinId.LiesLying, ReadOnly(VirtueId.Trustworthiness, VirtueId.RejoicingInTruth, VirtueId.TeachingTruth));
            map.Add(SinId.NotForgivingOthers, ReadOnly(VirtueId.Forgiveness, VirtueId.Compassion, VirtueId.Patience));
            map.Add(SinId.Partiality, ReadOnly(VirtueId.JustRecompense, VirtueId.Love, VirtueId.DefendingTheWeak));
            map.Add(SinId.PrideProud, ReadOnly(VirtueId.Humility, VirtueId.Love, VirtueId.ObedienceToGod));
            map.Add(SinId.SlanderBackbiters, ReadOnly(VirtueId.Kindness, VirtueId.Trustworthiness, VirtueId.Peacemaking));
            map.Add(SinId.SlanderingYourNeighborInSecret, ReadOnly(VirtueId.Kindness, VirtueId.Trustworthiness, VirtueId.Peacemaking));
            map.Add(SinId.Stealing, ReadOnly(VirtueId.Generosity, VirtueId.JustRecompense, VirtueId.Trustworthiness));
            map.Add(SinId.ToHateYourBrotherIsTheSameAsMurderKilling, ReadOnly(VirtueId.Love, VirtueId.Forgiveness, VirtueId.Peacemaking));
            map.Add(SinId.UnjustifiedAngerWraths, ReadOnly(VirtueId.Patience, VirtueId.Gentleness, VirtueId.SelfControl, VirtueId.Forgiveness));
            map.Add(SinId.WhisperingOrGossip, ReadOnly(VirtueId.Trustworthiness, VirtueId.Kindness, VirtueId.Peacemaking));
            map.Add(SinId.Witchcraft, ReadOnly(VirtueId.Worship, VirtueId.Faithfulness, VirtueId.Trust));
            return map;
        }

        private static IReadOnlyList<VirtueId> ReadOnly(params VirtueId[] virtues)
        {
            return System.Array.AsReadOnly(virtues);
        }
    }
}
