// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Proves the two account CTR rules: the monthly warning for a month under 5 percent, the error for two consecutive
    /// months under it, the rate from the month's own totals, the Smart campaign exemption and the keyword fix text.
    /// </summary>
    public sealed class CtrRulesTests
    {

        /// <summary>
        /// The fix lists at most ten keywords, highest impressions first, each line naming the keyword, its campaign and
        /// ad group, and its own rate.
        /// </summary>
        [Fact]
        public void FixText_ListsTop10LowCtrKeywordsInOrder()
        {
            List<KeywordData> keywords = new List<KeywordData>();
            for (int i = 1; i <= 12; i++)
            {
                keywords.Add(SampleAccount.Keyword(
                    "keyword " + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    8,
                    100L * i,
                    1L));
            }

            AdGroupData adGroup = new AdGroupData(
                "low",
                "Low",
                new List<AdData>().AsReadOnly(),
                keywords.AsReadOnly());
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.CampaignOfType("Community", CampaignType.Search, adGroup));

            AdGrantsFinding finding = Assert.Single(new CtrMonthlyBelowFiveRule().Evaluate(snapshot));
            string[] lines = finding.Message.Split('\n');

            int listed = 0;
            string first = string.Empty;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("- ", StringComparison.Ordinal))
                {
                    listed++;
                    if (listed == 1)
                    {
                        first = lines[i];
                    }
                }
            }

            Assert.Equal(10, listed);
            Assert.Contains("keyword 12 (Community / Low): 1200 impressions, 0.08% CTR", first, StringComparison.Ordinal);
        }

        /// <summary>
        /// Without keyword figures the fix is the policy guide's advice, because the export does not say which keyword is
        /// worth pausing.
        /// </summary>
        [Fact]
        public void FixText_NoKeywordReport_GenericText()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            AdGrantsFinding finding = Assert.Single(new CtrMonthlyBelowFiveRule().Evaluate(snapshot));

            Assert.Contains("using the last 7 days of data", finding.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("\n- ", finding.Message, StringComparison.Ordinal);
        }
        /// <summary>The policy floor is the published 5 percent, held as a constant rather than an option.</summary>
        [Fact]
        public void MinimumCtr_IsFivePercent()
        {
            Assert.Equal(0.05m, CtrMonthlyBelowFiveRule.MinimumCtr);
        }

        /// <summary>
        /// An account with no enabled campaign gives no Smart exemption, because the decision needs at least one enabled
        /// campaign, so the monthly rule goes on and warns.
        /// </summary>
        [Fact]
        public void NoEnabledCampaign_NoExemption()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.CampaignOfStatus("Smart one", EntityStatus.Paused, CampaignType.Smart, SampleAccount.AdGroup("smart", 2)));

            AdGrantsFinding finding = Assert.Single(new CtrMonthlyBelowFiveRule().Evaluate(snapshot));

            Assert.Equal(AdGrantSeverity.Warning, finding.severity);
            Assert.Contains("1.00%", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Months that are not neighbours give no error: October and December at 4 percent, with no November row, give
        /// two warnings and nothing from the pair rule.
        /// </summary>
        [Fact]
        public void NonAdjacentMonths_NoError()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 10), 1000, 40, 2),
                SampleAccount.Month((2026, 12), 1000, 40, 2),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            Assert.Equal(2, new CtrMonthlyBelowFiveRule().Evaluate(snapshot).Count);
            Assert.Empty(new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot));
        }

        /// <summary>
        /// A month with no impressions has no rate, so it gives no finding and breaks the run: October and December both
        /// at 4 percent give two warnings and no error.
        /// </summary>
        [Fact]
        public void NullImpressionsMonth_NoFindingAndBreaksRun()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 10), 1000, 40, 2),
                SampleAccount.Month((2026, 11), 0, 0, 0),
                SampleAccount.Month((2026, 12), 1000, 40, 2),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            IReadOnlyList<AdGrantsFinding> monthly = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);
            IReadOnlyList<AdGrantsFinding> pair = new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot);

            Assert.Equal(2, monthly.Count);
            Assert.Empty(pair);
        }

        /// <summary>
        /// A paused Search campaign does not change the kind of account: the only enabled campaign is Smart, so the account
        /// is exempt, as the issue's Smart-only decision says.
        /// </summary>
        [Fact]
        public void SmartEnabledWithPausedSearchCampaign_IsExempt()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 11), 1000, 10, 2),
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.CampaignOfStatus("Smart one", EntityStatus.Enabled, CampaignType.Smart, SampleAccount.AdGroup("smart", 2)),
                SampleAccount.CampaignOfStatus("Search one", EntityStatus.Paused, CampaignType.Search, SampleAccount.AdGroup("search", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Info, finding.severity);
            Assert.Empty(new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot));
        }

        /// <summary>
        /// An account whose campaigns are all Smart campaigns is exempt: one Info finding and no warning, whatever the
        /// rate, because the policy applies the 5 percent rule to accounts not exclusively on Smart campaigns.
        /// </summary>
        [Fact]
        public void SmartOnly_InfoExemption_NoWarnings()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 11), 1000, 10, 2),
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.CampaignOfType("Smart one", CampaignType.Smart, SampleAccount.AdGroup("smart", 2)),
                SampleAccount.CampaignOfType("Smart two", CampaignType.Smart, SampleAccount.AdGroup("smart-2", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Info, finding.severity);
            Assert.Null(finding.Subject);
            Assert.Contains("Exempt", finding.Message, StringComparison.Ordinal);
            Assert.Contains("Smart campaign", finding.Message, StringComparison.Ordinal);
            Assert.Empty(new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot));
        }

        /// <summary>A Smart campaign beside a Search campaign is not exempt, so the monthly rule warns.</summary>
        [Fact]
        public void SmartPlusSearch_NotExempt()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 12), 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.CampaignOfType("Smart one", CampaignType.Smart, SampleAccount.AdGroup("smart", 2)),
                SampleAccount.CampaignOfType("Search one", CampaignType.Search, SampleAccount.AdGroup("search", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, finding.severity);
        }

        /// <summary>
        /// November at 4.9 percent then December at 4.8 percent gives one error that names both months and the December
        /// month id, because two consecutive misses can deactivate the grant.
        /// </summary>
        [Fact]
        public void TwoMonths_4_9_Then_4_8_GivesError()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 11), 1000, 49, 2),
                SampleAccount.Month((2026, 12), 1000, 48, 2),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            IReadOnlyList<AdGrantsFinding> findings = new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Equal("2026-12", finding.Subject);
            Assert.Contains("November 2026", finding.Message, StringComparison.Ordinal);
            Assert.Contains("December 2026", finding.Message, StringComparison.Ordinal);
            Assert.Contains("4.90%", finding.Message, StringComparison.Ordinal);
            Assert.Contains("4.80%", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// November at 4.9 percent then December at 5.1 percent gives one warning and no error, because the second month
        /// clears the line.
        /// </summary>
        [Fact]
        public void TwoMonths_4_9_Then_5_1_GivesOneWarningNoError()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 11), 1000, 49, 2),
                SampleAccount.Month((2026, 12), 1000, 51, 2),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            IReadOnlyList<AdGrantsFinding> monthly = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);
            IReadOnlyList<AdGrantsFinding> pair = new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot);

            AdGrantsFinding warning = Assert.Single(monthly);
            Assert.Equal(AdGrantSeverity.Warning, warning.severity);
            Assert.Equal("2026-11", warning.Subject);
            Assert.Contains("November 2026", warning.Message, StringComparison.Ordinal);
            Assert.Contains("4.90%", warning.Message, StringComparison.Ordinal);
            Assert.Contains("policy minimum 5%", warning.Message, StringComparison.Ordinal);
            Assert.Empty(pair);
        }

        /// <summary>
        /// The rate comes from the month's totals: the two campaign rates of 10 percent and 3 percent average 6.5 percent,
        /// but the account totals are 310 clicks of 11000 impressions, which is 2.82 percent, so the month warns.
        /// </summary>
        [Fact]
        public void UsesTotalsNotMeanOfCampaigns()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 12), 11000, 310, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Campaign A", GeoSetting.Presence, SampleAccount.City("Denver")),
                SampleAccount.Campaign("Campaign B", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new CtrMonthlyBelowFiveRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Contains("2.82%", finding.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("6.50%", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>A month with zero impressions gives no finding from either rule.</summary>
        [Fact]
        public void ZeroImpressionsMonth_NoFinding()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month((2026, 11), 0, 0, 0),
            };
            AccountSnapshot snapshot = SnapshotOf(months);

            Assert.Empty(new CtrMonthlyBelowFiveRule().Evaluate(snapshot));
            Assert.Empty(new CtrTwoConsecutiveMonthsRule().Evaluate(snapshot));
        }

        /// <summary>Builds a compliant single campaign account with the given months.</summary>
        /// <param name="months">The monthly performance.</param>
        /// <returns>The snapshot.</returns>
        private static AccountSnapshot SnapshotOf(List<MonthlyPerformance> months)
        {
            return SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));
        }
    }
}
