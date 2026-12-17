// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AdGrantsCompliance.Import;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class SnapshotBuilderTests
    {
        /// <summary>The folder with the invented CSV fixtures of this import.</summary>
        private static string Folder
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Fixtures", "Import"); }
        }

        /// <summary>Reads one fixture of the import folder.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file text.</returns>
        private static string Read(string name)
        {
            return File.ReadAllText(Path.Combine(Folder, name));
        }

        /// <summary>Builds a report set with one invented CSV of every report type.</summary>
        /// <returns>The report set.</returns>
        private static ReportSet AllReports()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, Read("campaigns.csv"));
            reports.Add(ReportType.AdGroup, Read("ad-groups.csv"));
            reports.Add(ReportType.Ad, Read("ads.csv"));
            reports.Add(ReportType.Keyword, Read("keywords.csv"));
            reports.Add(ReportType.SitelinkAsset, Read("sitelink-assets.csv"));
            reports.Add(ReportType.Conversion, Read("conversions.csv"));
            reports.Add(ReportType.MonthlyAccountStats, Read("monthly-account-stats.csv"));
            reports.Add(ReportType.Location, Read("locations.csv"));
            return reports;
        }

        /// <summary>Counts what a snapshot holds for one report.</summary>
        /// <param name="snapshot">The snapshot.</param>
        /// <param name="report">The report to count.</param>
        /// <returns>The count of the report's rows the snapshot models.</returns>
        private static int Count(AccountSnapshot snapshot, ReportType report)
        {
            if (report == ReportType.Campaign)
            {
                return snapshot.Campaigns.Count;
            }
            if (report == ReportType.SitelinkAsset)
            {
                return snapshot.sitelinkAssets;
            }
            if (report == ReportType.Conversion)
            {
                if (snapshot.Conversion.trackingEnabled)
                {
                    return 1;
                }
                return 0;
            }
            if (report == ReportType.MonthlyAccountStats)
            {
                return snapshot.Months.Count;
            }
            if (report == ReportType.Location)
            {
                int targets = 0;
                for (int i = 0; i < snapshot.Campaigns.Count; i++)
                {
                    targets = targets + snapshot.Campaigns[i].GeoTargets.Count;
                }
                return targets;
            }

            int items = 0;
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                items = items + CountCampaignItems(campaign, report);
            }

            return items;
        }

        private static int CountCampaignItems(CampaignData campaign, ReportType report)
        {
            if (report == ReportType.AdGroup)
            {
                return campaign.AdGroups.Count;
            }

            int items = 0;
            for (int j = 0; j < campaign.AdGroups.Count; j++)
            {
                if (report == ReportType.Ad)
                {
                    items = items + campaign.AdGroups[j].Ads.Count;
                }
                else
                {
                    items = items + campaign.AdGroups[j].Keywords.Count;
                }
            }

            return items;
        }

        /// <summary>
        /// Proves every invented fixture loads to the expected snapshot count, so title rows, totals rows, thousands
        /// commas, quoted cells and the optional columns all read as the report says.
        /// </summary>
        [Theory]
        [InlineData(ReportType.Campaign, 2)]
        [InlineData(ReportType.AdGroup, 3)]
        [InlineData(ReportType.Ad, 4)]
        [InlineData(ReportType.Keyword, 4)]
        [InlineData(ReportType.SitelinkAsset, 3)]
        [InlineData(ReportType.Conversion, 1)]
        [InlineData(ReportType.MonthlyAccountStats, 2)]
        [InlineData(ReportType.Location, 3)]
        public void FromReports_EachFixture_LoadsExpectedCounts(ReportType report, int expected)
        {
            AccountSnapshot snapshot = SnapshotBuilder.FromReports(AllReports());

            Assert.Equal(expected, Count(snapshot, report));
        }

        /// <summary>
        /// Proves the sitelink report keeps each asset's text, final URL, status and campaign, so the minimum rule can
        /// count unique enabled assets and tell account level from campaign level.
        /// </summary>
        [Fact]
        public void FromReports_SitelinkAssets_KeepTextUrlStatusAndCampaign()
        {
            AccountSnapshot snapshot = SnapshotBuilder.FromReports(AllReports());

            Assert.Equal(3, snapshot.Sitelinks.Count);
            Assert.Equal("Get Help Today", snapshot.Sitelinks[0].Text);
            Assert.Equal("https://example.org/help", snapshot.Sitelinks[0].FinalUrl);
            Assert.Equal(EntityStatus.Enabled, snapshot.Sitelinks[0].status);
            Assert.Null(snapshot.Sitelinks[0].campaignName);
            Assert.Equal("Meals for Families", snapshot.Sitelinks[1].campaignName);
            Assert.Equal(EntityStatus.Paused, snapshot.Sitelinks[2].status);
        }

        /// <summary>
        /// Proves a keyword report with two title rows above the header and a totals row below the data loads only the
        /// data rows.
        /// </summary>
        [Fact]
        public void FromReports_TitleAndTotalsRows_Skipped()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(ReportType.AdGroup, "Campaign,Ad group,Ad group status\nMeals for Families,Weeknight Meals,Enabled\n");
            reports.Add(ReportType.Keyword, Read("keyword-with-title-and-totals.csv"));

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Equal(2, snapshot.Campaigns[0].AdGroups[0].Keywords.Count);
            Assert.Equal("food pantry near me", snapshot.Campaigns[0].AdGroups[0].Keywords[0].Text);
        }

        /// <summary>Proves <c>--</c> in a keyword impressions column is null, not zero.</summary>
        [Fact]
        public void FromReports_CtrDoubleDash_ImpressionsNull()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, Read("campaigns.csv"));
            reports.Add(ReportType.AdGroup, Read("ad-groups.csv"));
            reports.Add(ReportType.Keyword, Read("keywords.csv"));

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);
            KeywordData keyword = snapshot.Campaigns[0].AdGroups[1].Keywords[0];

            Assert.Equal("weekend food pantry", keyword.Text);
            Assert.Null(keyword.impressions);
            Assert.Null(keyword.clicks);
        }

        /// <summary>Proves a keyword report without a Quality Score column fails and names the report and the column.</summary>
        [Fact]
        public void FromReports_MissingQualityScore_ThrowsNamingReportAndColumn()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(ReportType.Keyword, Read("keyword-missing-quality-score.csv"));

            AdGrantsCsvException error = Assert.Throws<AdGrantsCsvException>(
                () => SnapshotBuilder.FromReports(reports));

            Assert.Equal(ReportType.Keyword, error.Report);
            Assert.Equal("Quality Score", error.Column);
            Assert.Contains("Keyword", error.Message, StringComparison.Ordinal);
            Assert.Contains("Quality Score", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a caller override reads a keyword impressions column under another header.</summary>
        [Fact]
        public void FromReports_OverrideHeader_Used()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(ReportType.AdGroup, "Campaign,Ad group,Ad group status\nMeals for Families,Weeknight Meals,Enabled\n");
            reports.Add(
                ReportType.Keyword,
                "Campaign,Ad group,Keyword,Match type,Keyword status,Quality Score,Impressions,Clicks\n"
                + "Meals for Families,Weeknight Meals,mentoring,Phrase,Enabled,7,850,47\n");
            ColumnOverrides overrides = new ColumnOverrides();
            overrides.Set(ReportType.Keyword, "Impr.", "Impressions");

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports, overrides);
            KeywordData keyword = snapshot.Campaigns[0].AdGroups[0].Keywords[0];

            Assert.Equal(850L, keyword.impressions);
            Assert.Equal("7", keyword.qualityScore.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Proves rows of one month that name different campaigns are summed into that one month.</summary>
        [Fact]
        public void FromReports_MonthlyPerCampaign_SummedPerMonth()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(ReportType.MonthlyAccountStats, Read("monthly-account-stats.csv"));

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Equal(2, snapshot.Months.Count);
            Assert.Equal(new DateOnly(2026, 11, 1), snapshot.Months[0].Month);
            Assert.Equal(3500L, snapshot.Months[0].impressions);
            Assert.Equal(170L, snapshot.Months[0].clicks);
            Assert.Equal(9m, snapshot.Months[0].conversions);
            Assert.Equal(2030L, snapshot.Months[1].impressions);
        }

        /// <summary>Proves a fractional conversions cell, which an attribution model gives, loads as 7.50.</summary>
        [Fact]
        public void FromReports_FractionalConversions_Loads()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(
                ReportType.MonthlyAccountStats,
                "Month,Impr.,Clicks,Conversions\nDecember 2026,100,10,7.50\n");

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Equal(7.50m, snapshot.Months[0].conversions);
        }

        /// <summary>
        /// Proves the geo rule reads an imported snapshot without a false finding: the export states no location setting,
        /// and the location rows name no target kind, so both are no data.
        /// </summary>
        [Fact]
        public void FromReports_ImportedSnapshot_HasNoFalseGeoFindings()
        {
            AccountSnapshot snapshot = SnapshotBuilder.FromReports(AllReports());

            IReadOnlyList<AdGrantsFinding> findings = new GeoTargetingRule().Evaluate(snapshot);

            Assert.Empty(findings);
        }

        /// <summary>Proves a status the policy does not name fails instead of being guessed as enabled.</summary>
        [Fact]
        public void FromReports_UnknownStatus_Throws()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Archived,Search\n");

            AdGrantsCsvException error = Assert.Throws<AdGrantsCsvException>(
                () => SnapshotBuilder.FromReports(reports));

            Assert.Equal("Campaign status", error.Column);
            Assert.Contains("Archived", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves both month shapes Google Ads writes name the same month and sum into it.</summary>
        [Fact]
        public void FromReports_MonthFormats_BothParse()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(
                ReportType.MonthlyAccountStats,
                "Month,Impr.,Clicks,Conversions\nDecember 2026,100,10,1\n2026-12-01,50,5,1\n");

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Single(snapshot.Months);
            Assert.Equal(new DateOnly(2026, 12, 1), snapshot.Months[0].Month);
            Assert.Equal(150L, snapshot.Months[0].impressions);
        }

        /// <summary>Proves a column the map does not name is ignored, so an export with extra columns still loads.</summary>
        [Fact]
        public void FromReports_UnknownColumn_Ignored()
        {
            ReportSet reports = new ReportSet();
            reports.Add(
                ReportType.Campaign,
                "Campaign,Campaign status,Campaign type,Cost\nMeals for Families,Enabled,Search,120.50\n");

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Single(snapshot.Campaigns);
            Assert.Equal("Meals for Families", snapshot.Campaigns[0].Name);
            Assert.Equal(CampaignType.Search, snapshot.Campaigns[0].type);
        }

        /// <summary>Proves a campaign report saved with a UTF-8 byte order mark loads, and the reports are recorded.</summary>
        [Fact]
        public void FromReports_CampaignBomFixture_Loads()
        {
            ReportSet reports = new ReportSet();
            using (FileStream stream = File.OpenRead(Path.Combine(Folder, "campaign-bom.csv")))
            {
                reports.Add(ReportType.Campaign, stream);
            }

            AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

            Assert.Single(snapshot.Campaigns);
            Assert.Equal("Meals for Families", snapshot.Campaigns[0].Name);
            Assert.Single(snapshot.loadedReports);
            Assert.Equal(ReportType.Campaign, snapshot.loadedReports[0]);
        }

        /// <summary>Proves a sitelink final URL that is not an absolute web address is refused with the report and row.</summary>
        [Fact]
        public void FromReports_InvalidSitelinkUrl_Throws()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\nMeals for Families,Enabled,Search\n");
            reports.Add(
                ReportType.SitelinkAsset,
                "Sitelink text,Final URL,Status,Campaign\nDonate,not a web address,Enabled,Meals for Families\n");

            AdGrantsCsvException error = Assert.Throws<AdGrantsCsvException>(() => SnapshotBuilder.FromReports(reports));

            Assert.Equal(ReportType.SitelinkAsset, error.Report);
            Assert.Equal("Final URL", error.Column);
            Assert.Equal(2, error.Row);
        }
    }
}
