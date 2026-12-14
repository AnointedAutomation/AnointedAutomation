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
        private static readonly IReadOnlyList<VirtueEntry> Empty = System.Array.AsReadOnly(new VirtueEntry[0]);
        private static readonly Dictionary<SinCategory, IReadOnlyList<VirtueEntry>> ByCategory;
        private static readonly Dictionary<SinId, IReadOnlyList<VirtueEntry>> BySin;

        static SinVirtueMap()
        {
            ByCategory = new Dictionary<SinCategory, IReadOnlyList<VirtueEntry>>();
            ByCategory.Add(SinCategory.AgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Trust, VirtueId.Worship));
            ByCategory.Add(SinCategory.FalseWorshipAndOccult, Map(VirtueId.Worship, VirtueId.ObedienceToGod, VirtueId.Reverence));
            ByCategory.Add(SinCategory.ScriptureAndDoctrine, Map(VirtueId.TeachingTruth, VirtueId.ObedienceToGod, VirtueId.Discernment));
            ByCategory.Add(SinCategory.Speech, Map(VirtueId.TeachingTruth, VirtueId.Gentleness, VirtueId.Kindness));
            ByCategory.Add(SinCategory.AgainstOthers, Map(VirtueId.Compassion, VirtueId.Forgiveness, VirtueId.Generosity));
            ByCategory.Add(SinCategory.AngerAndViolence, Map(VirtueId.Peacemaking, VirtueId.Gentleness, VirtueId.Forgiveness));
            ByCategory.Add(SinCategory.Sexual, Map(VirtueId.Purity, VirtueId.SelfControl, VirtueId.Fidelity));
            ByCategory.Add(SinCategory.GreedAndMoney, Map(VirtueId.Generosity, VirtueId.Contentment, VirtueId.Trust));
            ByCategory.Add(SinCategory.DishonestyAndTheft, Map(VirtueId.Trustworthiness, VirtueId.Integrity, VirtueId.JustRecompense));
            ByCategory.Add(SinCategory.Pride, Map(VirtueId.Humility, VirtueId.Meekness));
            ByCategory.Add(SinCategory.HeartAndMind, Map(VirtueId.Trust, VirtueId.Contentment, VirtueId.Peace));
            ByCategory.Add(SinCategory.BodyAndExcess, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Diligence));
            ByCategory.Add(SinCategory.FamilyAndMarriage, Map(VirtueId.Fidelity, VirtueId.Forgiveness, VirtueId.HonoringTheVulnerable));
            ByCategory.Add(SinCategory.AuthorityAndWork, Map(VirtueId.ObedienceToGod, VirtueId.Diligence, VirtueId.Trustworthiness));
            ByCategory.Add(SinCategory.Omission, Map(VirtueId.Generosity, VirtueId.Compassion, VirtueId.Diligence));
            ByCategory.Add(SinCategory.Worldliness, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Trust));
            ByCategory.Add(SinCategory.Leadership, Map(VirtueId.Integrity, VirtueId.Diligence, VirtueId.Compassion));
            ByCategory.Add(SinCategory.AgainstBelievers, Map(VirtueId.Forgiveness, VirtueId.Compassion, VirtueId.Peacemaking));

            BySin = new Dictionary<SinId, IReadOnlyList<VirtueEntry>>();
            BySin.Add(SinId.Backbiting, Map(VirtueId.Kindness, VirtueId.TeachingTruth));
            BySin.Add(SinId.Cursing, Map(VirtueId.Gentleness, VirtueId.Kindness));
            BySin.Add(SinId.CursingTheLordsName, Map(VirtueId.Worship, VirtueId.Reverence));
            BySin.Add(SinId.Envy, Map(VirtueId.Contentment, VirtueId.Generosity));
            BySin.Add(SinId.Hate, Map(VirtueId.Love, VirtueId.Forgiveness, VirtueId.Peacemaking));
            BySin.Add(SinId.Hypocritical, Map(VirtueId.Integrity, VirtueId.TeachingTruth));
            BySin.Add(SinId.NotForgivingOthers, Map(VirtueId.Forgiveness, VirtueId.Compassion));
            BySin.Add(SinId.NotLovingGodWithAllYourHeartSoulAndMind, Map(VirtueId.Love, VirtueId.Worship));
            BySin.Add(SinId.NotTrustingInGod, Map(VirtueId.Trust, VirtueId.Fidelity));
            BySin.Add(SinId.NotWorshippingGodInSpiritAndTruth, Map(VirtueId.Worship, VirtueId.Reverence));
            BySin.Add(SinId.RebellingAgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Humility));
            BySin.Add(SinId.NotGivingThanksToGodForAllThings, Map(VirtueId.Thankfulness, VirtueId.Worship));
            BySin.Add(SinId.NotBeingContentWithWhatYouHave, Map(VirtueId.Contentment, VirtueId.Thankfulness));
            BySin.Add(SinId.NotHavingCompassion, Map(VirtueId.Compassion, VirtueId.Kindness));
            BySin.Add(SinId.NotBeingHospitable, Map(VirtueId.Hospitality, VirtueId.Generosity));
            BySin.Add(SinId.BeingAGlutton, Map(VirtueId.SelfControl, VirtueId.Contentment));
            BySin.Add(SinId.Drinking, Map(VirtueId.SelfControl, VirtueId.Contentment));
            BySin.Add(SinId.Drugs, Map(VirtueId.SelfControl, VirtueId.Trust));
            BySin.Add(SinId.Gambling, Map(VirtueId.Contentment, VirtueId.Diligence));
            BySin.Add(SinId.Stealing, Map(VirtueId.Generosity, VirtueId.Integrity));
            BySin.Add(SinId.FastingUntoGodButNotSecretlyToBeSeenByMen, Map(VirtueId.Humility, VirtueId.Reverence));
            BySin.Add(SinId.DivorceExceptForCertainConditions, Map(VirtueId.Fidelity, VirtueId.Forgiveness));
        }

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
