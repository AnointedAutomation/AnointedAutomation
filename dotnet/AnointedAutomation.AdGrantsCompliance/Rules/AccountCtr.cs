// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account click-through rate the two CTR rules share: the months that hold data, the rate of a month from its
    /// own totals, the Smart campaign exemption, and the fix text that names the keywords worth pausing. Every rate is a
    /// ratio in decimal, so two runs over one snapshot give the same numbers.
    /// </summary>
    internal static class AccountCtr
    {

        /// <summary>The fix the policy guide suggests when the export carries no keyword figures.</summary>
        internal const string GenericFix =
            "Pause or rewrite high-impression keywords with a low click-through rate, using the last 7 days of data, and tighten ad relevance.";

        /// <summary>How many keywords the fix text names at most, so a report stays readable.</summary>
        internal const int MaximumKeywordsInFix = 10;

        /// <summary>The account click-through rate of a month as a ratio, from the month's clicks and impressions.</summary>
        /// <param name="month">The month. Not null.</param>
        /// <returns>The ratio, for example <c>0.049m</c> for 4.9 percent.</returns>
        /// <exception cref="ArgumentNullException">The month is null.</exception>
        /// <exception cref="ArgumentException">The month has no impressions.</exception>
        internal static decimal Ctr(MonthlyPerformance month)
        {
            if (month == null)
            {
                throw new ArgumentNullException(nameof(month));
            }
            if (!month.impressions.HasValue || !month.clicks.HasValue || month.impressions.Value == 0)
            {
                throw new ArgumentException("A month without impressions or clicks has no click-through rate.", nameof(month));
            }

            return (decimal)month.clicks.Value / (decimal)month.impressions.Value;
        }

        /// <summary>
        /// Puts the fix under the finding with its own lead. A keyword list starts on the line after <c>Fix:</c>, so every
        /// keyword line begins with a dash, and a single sentence follows the lead on the same line.
        /// </summary>
        /// <param name="fix">The fix text. Not null or blank.</param>
        /// <returns>The lead and the fix.</returns>
        /// <exception cref="ArgumentException">The fix is blank.</exception>
        internal static string FixBlock(string fix)
        {
            if (string.IsNullOrWhiteSpace(fix))
            {
                throw new ArgumentException("A fix needs text.", nameof(fix));
            }
            if (fix.StartsWith("- ", StringComparison.Ordinal))
            {
                return "Fix:\n" + fix;
            }

            return "Fix: " + fix;
        }

        /// <summary>
        /// True when the export names at least one enabled campaign and every enabled campaign is a Smart campaign, the one
        /// case the account management policy exempts from the 5 percent rule. A paused or removed campaign serves no ads,
        /// so it does not change the kind of account.
        /// </summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>True when every enabled campaign is a Smart campaign.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        internal static bool IsSmartOnly(AccountSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            bool anyEnabled = false;
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (!campaign.isEnabled)
                {
                    continue;
                }
                if (campaign.type != CampaignType.Smart)
                {
                    return false;
                }

                anyEnabled = true;
            }

            return anyEnabled;
        }

        /// <summary>
        /// The fix for a month under the policy line. When the keyword export carries figures, it lists up to ten keywords
        /// that are enabled, have impressions, and keep a click-through rate under 5 percent: the ones worth pausing or
        /// rewriting, highest impressions first. Without such a keyword it gives the policy guide's advice.
        /// </summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>A sentence, and the keyword lines under it when there are any.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        internal static string LowCtrKeywordFix(AccountSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            List<LowCtrKeyword> keywords = CollectLowCtrKeywords(snapshot);
            if (keywords.Count == 0)
            {
                return GenericFix;
            }

            keywords.Sort(CompareLowCtrKeywords);
            int count = keywords.Count < MaximumKeywordsInFix ? keywords.Count : MaximumKeywordsInFix;
            List<string> lines = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                lines.Add(FormatLowCtrKeyword(keywords[i]));
            }

            return string.Join("\n", lines);
        }

        /// <summary>Writes the month a person reads, for example <c>November 2026</c>.</summary>
        /// <param name="month">The month.</param>
        /// <returns>The month name and year.</returns>
        internal static string MonthName(DateOnly month)
        {
            return month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The months that hold data, oldest first. A month with no impressions, or none reported, has no rate, so it is left
        /// out and it breaks a run of consecutive months.
        /// </summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The months with at least one impression.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        internal static IReadOnlyList<MonthlyPerformance> MonthsWithData(AccountSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            List<MonthlyPerformance> months = new List<MonthlyPerformance>();
            for (int i = 0; i < snapshot.Months.Count; i++)
            {
                MonthlyPerformance candidate = snapshot.Months[i];
                if (!candidate.impressions.HasValue || !candidate.clicks.HasValue || candidate.impressions.Value == 0)
                {
                    continue;
                }

                months.Add(snapshot.Months[i]);
            }

            months.Sort(CompareMonths);
            return months.AsReadOnly();
        }

        /// <summary>Writes a rate as the percent a person reads, with two decimals.</summary>
        /// <param name="ctr">The rate as a ratio.</param>
        /// <returns>The percent text, for example <c>4.90</c>.</returns>
        internal static string Percent(decimal ctr)
        {
            return (ctr * 100m).ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static void AddLowCtrKeywords(string campaignName, AdGroupData adGroup, List<LowCtrKeyword> keywords)
        {
            for (int k = 0; k < adGroup.Keywords.Count; k++)
            {
                KeywordData keyword = adGroup.Keywords[k];
                decimal? ctr = keyword.ClickThroughRate;
                if (!keyword.isEnabled || keyword.IsNegativeMatchType || keyword.impressions == null || keyword.impressions == 0 || ctr == null)
                {
                    continue;
                }
                if (ctr.Value >= CtrMonthlyBelowFiveRule.MinimumCtr)
                {
                    continue;
                }

                keywords.Add(new LowCtrKeyword(
                    keyword.Text,
                    campaignName,
                    adGroup.Name,
                    keyword.impressions.Value,
                    ctr.Value));
            }
        }

        private static List<LowCtrKeyword> CollectLowCtrKeywords(AccountSnapshot snapshot)
        {
            List<LowCtrKeyword> keywords = new List<LowCtrKeyword>();
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    AddLowCtrKeywords(campaign.Name, campaign.AdGroups[j], keywords);
                }
            }

            return keywords;
        }

        private static int CompareLowCtrKeywords(LowCtrKeyword left, LowCtrKeyword right)
        {
            int byImpressions = right.impressions.CompareTo(left.impressions);
            if (byImpressions != 0)
            {
                return byImpressions;
            }

            int byCtr = left.ctr.CompareTo(right.ctr);
            if (byCtr != 0)
            {
                return byCtr;
            }

            return string.CompareOrdinal(left.Text, right.Text);
        }

        private static int CompareMonths(MonthlyPerformance left, MonthlyPerformance right)
        {
            return left.Month.CompareTo(right.Month);
        }

        private static string FormatLowCtrKeyword(LowCtrKeyword keyword)
        {
            return "- " + keyword.Text + " (" + keyword.Campaign + " / " + keyword.AdGroup + "): "
                + keyword.impressions.ToString(CultureInfo.InvariantCulture) + " impressions, "
                + Percent(keyword.ctr) + "% CTR";
        }

        /// <summary>One keyword the fix names, with the figures it was ranked by.</summary>
        private sealed class LowCtrKeyword
        {
            internal LowCtrKeyword(string Text, string Campaign, string AdGroup, long impressions, decimal ctr)
            {
                this.Text = Text;
                this.Campaign = Campaign;
                this.AdGroup = AdGroup;
                this.impressions = impressions;
                this.ctr = ctr;
            }

            internal string AdGroup { get; }

            internal string Campaign { get; }

            internal decimal ctr { get; }

            internal long impressions { get; }

            internal string Text { get; }
        }
    }
}
