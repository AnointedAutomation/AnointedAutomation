// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The default sin-to-virtue mapping: every <see cref="SinCategory"/> names the virtues that
    /// oppose its sins, and a few <see cref="SinId"/> values name a closer set. Exposed through
    /// <see cref="SinEntry.OpposingVirtues"/>; it is not a separate public API.
    /// </summary>
    internal static class SinVirtueMap
    {
        private static readonly Dictionary<SinCategory, IReadOnlyList<VirtueEntry>> ByCategory = BuildByCategory();
        private static readonly Dictionary<SinId, IReadOnlyList<VirtueEntry>> BySin = BuildBySin();
        private static readonly IReadOnlyList<VirtueEntry> Empty = System.Array.AsReadOnly(new VirtueEntry[0]);

        /// <summary>
        /// Gets the virtues that oppose a catalogued sin: its own set when one is named, otherwise
        /// its category's defaults, otherwise empty (the omitted placeholder).
        /// </summary>
        /// <param name="sin">The entry.</param>
        /// <returns>The opposing virtues; empty when there are none.</returns>
        internal static IReadOnlyList<VirtueEntry> For(SinEntry sin)
        {
            if (BySin.TryGetValue(sin.Id, out IReadOnlyList<VirtueEntry>? specific))
            {
                return specific;
            }

            if (sin.Category.HasValue && ByCategory.TryGetValue(sin.Category.Value, out IReadOnlyList<VirtueEntry>? category))
            {
                return category;
            }

            return Empty;
        }

        private static Dictionary<SinCategory, IReadOnlyList<VirtueEntry>> BuildByCategory()
        {
            Dictionary<SinCategory, IReadOnlyList<VirtueEntry>> byCategory = new Dictionary<SinCategory, IReadOnlyList<VirtueEntry>>();
            byCategory.Add(SinCategory.AgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Trust, VirtueId.Worship));
            byCategory.Add(SinCategory.FalseWorshipAndOccult, Map(VirtueId.Worship, VirtueId.ObedienceToGod, VirtueId.Reverence));
            byCategory.Add(SinCategory.ScriptureAndDoctrine, Map(VirtueId.TeachingTruth, VirtueId.ObedienceToGod, VirtueId.Discernment));
            byCategory.Add(SinCategory.Speech, Map(VirtueId.TeachingTruth, VirtueId.Gentleness, VirtueId.Kindness));
            byCategory.Add(SinCategory.AgainstOthers, Map(VirtueId.Compassion, VirtueId.Forgiveness, VirtueId.Generosity));
            byCategory.Add(SinCategory.AngerAndViolence, Map(VirtueId.Peacemaking, VirtueId.Gentleness, VirtueId.Forgiveness));
            byCategory.Add(SinCategory.Sexual, Map(VirtueId.Purity, VirtueId.SelfControl, VirtueId.Fidelity));
            byCategory.Add(SinCategory.GreedAndMoney, Map(VirtueId.Generosity, VirtueId.Contentment, VirtueId.Trust));
            byCategory.Add(SinCategory.DishonestyAndTheft, Map(VirtueId.Trustworthiness, VirtueId.Integrity, VirtueId.JustRecompense));
            byCategory.Add(SinCategory.Pride, Map(VirtueId.Humility, VirtueId.Meekness));
            byCategory.Add(SinCategory.HeartAndMind, Map(VirtueId.Trust, VirtueId.Contentment, VirtueId.Peace));
            byCategory.Add(SinCategory.BodyAndExcess, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Diligence));
            byCategory.Add(SinCategory.FamilyAndMarriage, Map(VirtueId.Fidelity, VirtueId.Forgiveness, VirtueId.HonoringTheVulnerable));
            byCategory.Add(SinCategory.AuthorityAndWork, Map(VirtueId.ObedienceToGod, VirtueId.Diligence, VirtueId.Trustworthiness));
            byCategory.Add(SinCategory.Omission, Map(VirtueId.Generosity, VirtueId.Compassion, VirtueId.Diligence));
            byCategory.Add(SinCategory.Worldliness, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Trust));
            byCategory.Add(SinCategory.Leadership, Map(VirtueId.Integrity, VirtueId.Diligence, VirtueId.Compassion));
            byCategory.Add(SinCategory.AgainstBelievers, Map(VirtueId.Forgiveness, VirtueId.Compassion, VirtueId.Peacemaking));
            return byCategory;
        }

        private static Dictionary<SinId, IReadOnlyList<VirtueEntry>> BuildBySin()
        {
            Dictionary<SinId, IReadOnlyList<VirtueEntry>> bySin = new Dictionary<SinId, IReadOnlyList<VirtueEntry>>();
            bySin.Add(SinId.Backbiting, Map(VirtueId.Kindness, VirtueId.TeachingTruth));
            bySin.Add(SinId.Cursing, Map(VirtueId.Gentleness, VirtueId.Kindness));
            bySin.Add(SinId.CursingTheLordsName, Map(VirtueId.Worship, VirtueId.Reverence));
            bySin.Add(SinId.Envy, Map(VirtueId.Contentment, VirtueId.Generosity));
            bySin.Add(SinId.Hate, Map(VirtueId.Love, VirtueId.Forgiveness, VirtueId.Peacemaking));
            bySin.Add(SinId.Hypocritical, Map(VirtueId.Integrity, VirtueId.TeachingTruth));
            bySin.Add(SinId.NotForgivingOthers, Map(VirtueId.Forgiveness, VirtueId.Compassion));
            bySin.Add(SinId.NotLovingGodWithAllYourHeartSoulAndMind, Map(VirtueId.Love, VirtueId.Worship));
            bySin.Add(SinId.NotTrustingInGod, Map(VirtueId.Trust, VirtueId.Fidelity));
            bySin.Add(SinId.NotWorshippingGodInSpiritAndTruth, Map(VirtueId.Worship, VirtueId.Reverence));
            bySin.Add(SinId.RebellingAgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Humility));
            bySin.Add(SinId.NotGivingThanksToGodForAllThings, Map(VirtueId.Thankfulness, VirtueId.Worship));
            bySin.Add(SinId.NotBeingContentWithWhatYouHave, Map(VirtueId.Contentment, VirtueId.Thankfulness));
            bySin.Add(SinId.NotHavingCompassion, Map(VirtueId.Compassion, VirtueId.Kindness));
            bySin.Add(SinId.NotBeingHospitable, Map(VirtueId.Hospitality, VirtueId.Generosity));
            bySin.Add(SinId.BeingAGlutton, Map(VirtueId.SelfControl, VirtueId.Contentment));
            bySin.Add(SinId.Drinking, Map(VirtueId.SelfControl, VirtueId.Contentment));
            bySin.Add(SinId.Drugs, Map(VirtueId.SelfControl, VirtueId.Trust));
            bySin.Add(SinId.Gambling, Map(VirtueId.Contentment, VirtueId.Diligence));
            bySin.Add(SinId.Stealing, Map(VirtueId.Generosity, VirtueId.Integrity));
            bySin.Add(SinId.FastingUntoGodButNotSecretlyToBeSeenByMen, Map(VirtueId.Humility, VirtueId.Reverence));
            bySin.Add(SinId.DivorceExceptForCertainConditions, Map(VirtueId.Fidelity, VirtueId.Forgiveness));
            return bySin;
        }

        /// <summary>
        /// Resolves the catalog entries for a set of ids.
        /// </summary>
        /// <param name="ids">The virtue ids.</param>
        /// <returns>The entries, in the given order.</returns>
        private static IReadOnlyList<VirtueEntry> Map(params VirtueId[] ids)
        {
            VirtueEntry[] entries = new VirtueEntry[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                entries[i] = VirtueCatalog.Get(ids[i]);
            }

            return System.Array.AsReadOnly(entries);
        }
    }
}
