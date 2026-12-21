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
        private static readonly Dictionary<SinCategory, IReadOnlyList<VirtueEntry>> ByCategory = new()
        {
            { SinCategory.AgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Trust, VirtueId.Worship) },
            { SinCategory.FalseWorshipAndOccult, Map(VirtueId.Worship, VirtueId.ObedienceToGod, VirtueId.Reverence) },
            { SinCategory.ScriptureAndDoctrine, Map(VirtueId.TeachingTruth, VirtueId.ObedienceToGod, VirtueId.Discernment) },
            { SinCategory.Speech, Map(VirtueId.TeachingTruth, VirtueId.Gentleness, VirtueId.Kindness) },
            { SinCategory.AgainstOthers, Map(VirtueId.Compassion, VirtueId.Forgiveness, VirtueId.Generosity) },
            { SinCategory.AngerAndViolence, Map(VirtueId.Peacemaking, VirtueId.Gentleness, VirtueId.Forgiveness) },
            { SinCategory.Sexual, Map(VirtueId.Purity, VirtueId.SelfControl, VirtueId.Fidelity) },
            { SinCategory.GreedAndMoney, Map(VirtueId.Generosity, VirtueId.Contentment, VirtueId.Trust) },
            { SinCategory.DishonestyAndTheft, Map(VirtueId.Trustworthiness, VirtueId.Integrity, VirtueId.JustRecompense) },
            { SinCategory.Pride, Map(VirtueId.Humility, VirtueId.Meekness) },
            { SinCategory.HeartAndMind, Map(VirtueId.Trust, VirtueId.Contentment, VirtueId.Peace) },
            { SinCategory.BodyAndExcess, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Diligence) },
            { SinCategory.FamilyAndMarriage, Map(VirtueId.Fidelity, VirtueId.Forgiveness, VirtueId.HonoringTheVulnerable) },
            { SinCategory.AuthorityAndWork, Map(VirtueId.ObedienceToGod, VirtueId.Diligence, VirtueId.Trustworthiness) },
            { SinCategory.Omission, Map(VirtueId.Generosity, VirtueId.Compassion, VirtueId.Diligence) },
            { SinCategory.Worldliness, Map(VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Trust) },
            { SinCategory.Leadership, Map(VirtueId.Integrity, VirtueId.Diligence, VirtueId.Compassion) },
            { SinCategory.AgainstBelievers, Map(VirtueId.Forgiveness, VirtueId.Compassion, VirtueId.Peacemaking) },
        };
        private static readonly Dictionary<SinId, IReadOnlyList<VirtueEntry>> BySin = new()
        {
            { SinId.Backbiting, Map(VirtueId.Kindness, VirtueId.TeachingTruth) },
            { SinId.Cursing, Map(VirtueId.Gentleness, VirtueId.Kindness) },
            { SinId.CursingTheLordsName, Map(VirtueId.Worship, VirtueId.Reverence) },
            { SinId.Envy, Map(VirtueId.Contentment, VirtueId.Generosity) },
            { SinId.Hate, Map(VirtueId.Love, VirtueId.Forgiveness, VirtueId.Peacemaking) },
            { SinId.Hypocritical, Map(VirtueId.Integrity, VirtueId.TeachingTruth) },
            { SinId.NotForgivingOthers, Map(VirtueId.Forgiveness, VirtueId.Compassion) },
            { SinId.NotLovingGodWithAllYourHeartSoulAndMind, Map(VirtueId.Love, VirtueId.Worship) },
            { SinId.NotTrustingInGod, Map(VirtueId.Trust, VirtueId.Fidelity) },
            { SinId.NotWorshippingGodInSpiritAndTruth, Map(VirtueId.Worship, VirtueId.Reverence) },
            { SinId.RebellingAgainstGod, Map(VirtueId.ObedienceToGod, VirtueId.Humility) },
            { SinId.NotGivingThanksToGodForAllThings, Map(VirtueId.Thankfulness, VirtueId.Worship) },
            { SinId.NotBeingContentWithWhatYouHave, Map(VirtueId.Contentment, VirtueId.Thankfulness) },
            { SinId.NotHavingCompassion, Map(VirtueId.Compassion, VirtueId.Kindness) },
            { SinId.NotBeingHospitable, Map(VirtueId.Hospitality, VirtueId.Generosity) },
            { SinId.BeingAGlutton, Map(VirtueId.SelfControl, VirtueId.Contentment) },
            { SinId.Drinking, Map(VirtueId.SelfControl, VirtueId.Contentment) },
            { SinId.Drugs, Map(VirtueId.SelfControl, VirtueId.Trust) },
            { SinId.Gambling, Map(VirtueId.Contentment, VirtueId.Diligence) },
            { SinId.Stealing, Map(VirtueId.Generosity, VirtueId.Integrity) },
            { SinId.FastingUntoGodButNotSecretlyToBeSeenByMen, Map(VirtueId.Humility, VirtueId.Reverence) },
            { SinId.DivorceExceptForCertainConditions, Map(VirtueId.Fidelity, VirtueId.Forgiveness) },
        };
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
