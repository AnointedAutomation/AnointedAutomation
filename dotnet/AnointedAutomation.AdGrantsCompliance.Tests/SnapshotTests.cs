// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class SnapshotTests
    {
        /// <summary>A missing column fails the import and names the column and the export.</summary>
        [Fact]
        public void Builder_MissingColumn_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder().AddCampaignsCsv("Campaign ID\n100\n"));

            Assert.Contains("Campaign", error.Message, StringComparison.Ordinal);
            Assert.Equal("campaigns", error.Export);
        }

        /// <summary>A row that names a campaign the earlier export did not include is refused, not guessed.</summary>
        [Fact]
        public void Builder_UnknownCampaign_Throws()
        {
            AccountSnapshotBuilder builder = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n");

            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => builder.AddAdGroupsCsv("Campaign ID,Ad group ID,Ad group\n999,200,Mentoring\n"));

            Assert.Contains("999", error.Message, StringComparison.Ordinal);
            Assert.Equal(2, error.line);
        }

        /// <summary>An unclosed quote is refused with the line, so the file can be fixed.</summary>
        [Fact]
        public void Builder_UnclosedQuote_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder().AddCampaignsCsv("Campaign ID,Campaign,Status\n100,\"One\n"));

            Assert.Contains("not closed", error.Message, StringComparison.Ordinal);
            Assert.Equal(2, error.line);
        }

        /// <summary>A quoted field keeps its comma instead of splitting into two columns.</summary>
        [Fact]
        public void Builder_QuotedFieldWithComma_KeepsTheComma()
        {
            AccountSnapshot snapshot = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,\"Outreach, Denver\",enabled\n")
                .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,false\n")
                .AddPerformanceCsv(
                    "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                    + "2026-01,10,1,1,enabled,other\n")
                .Build();

            Assert.Equal("Outreach, Denver", snapshot.Campaigns[0].Name);
        }

        /// <summary>The months come out oldest first even when the export lists them in another order.</summary>
        [Fact]
        public void Builder_MonthsInAnyOrder_AreSortedOldestFirst()
        {
            AccountSnapshot snapshot = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,false\n")
                .AddPerformanceCsv(
                    "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                    + "2026-03,10,1,1,enabled,other\n"
                    + "2026-01,10,1,1,enabled,other\n")
                .Build();

            Assert.Equal(new DateOnly(2026, 1, 1), snapshot.Months[0].Month);
            Assert.Equal(new DateOnly(2026, 3, 1), snapshot.Months[1].Month);
        }

        /// <summary>A month listed twice is refused, because two counts of one month would be ambiguous.</summary>
        [Fact]
        public void Builder_DuplicateMonth_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder()
                    .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                    .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,false\n")
                    .AddPerformanceCsv(
                        "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                        + "2026-01,10,1,1,enabled,other\n"
                        + "2026-01-01,10,1,1,enabled,other\n"));

            Assert.Contains("twice", error.Message, StringComparison.Ordinal);
            Assert.Equal(3, error.line);
        }

        /// <summary>A campaign with no location row is refused, because the geo rule would have nothing to read.</summary>
        [Fact]
        public void Builder_CampaignWithoutLocationRow_Throws()
        {
            AccountSnapshotBuilder builder = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                .AddPerformanceCsv(
                    "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                    + "2026-01,10,1,1,enabled,other\n");

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => builder.Build());

            Assert.Contains("location", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A Quality Score of <c>--</c> means the export has none, and the keyword keeps score zero.</summary>
        [Fact]
        public void Builder_DashQualityScore_IsUnknown()
        {
            AccountSnapshot snapshot = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                .AddAdGroupsCsv("Campaign ID,Ad group ID,Ad group\n100,200,Mentoring\n")
                .AddKeywordsCsv("Campaign ID,Ad group ID,Keyword,Quality Score\n100,200,mentoring for teens,--\n")
                .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,false\n")
                .AddPerformanceCsv(
                    "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                    + "2026-01,10,1,1,enabled,other\n")
                .Build();

            Assert.Equal(0, snapshot.Campaigns[0].AdGroups[0].Keywords[0].qualityScore);
        }

        /// <summary>A status the export does not know is refused with the line, so no campaign is guessed to be enabled.</summary>
        [Fact]
        public void Builder_UnknownCampaignStatus_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder().AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,on\n"));

            Assert.Contains("not enabled, paused or removed", error.Message, StringComparison.Ordinal);
            Assert.Equal("campaigns", error.Export);
            Assert.Equal(2, error.line);
        }

        /// <summary>An <c>Excluded</c> value other than true or false is refused with the line.</summary>
        [Fact]
        public void Builder_UnknownExcludedValue_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder()
                    .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                    .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,no\n"));

            Assert.Contains("is not true or false", error.Message, StringComparison.Ordinal);
            Assert.Equal("locations", error.Export);
            Assert.Equal(2, error.line);
        }

        /// <summary>A sitelink row that names a campaign the export does not hold is refused.</summary>
        [Fact]
        public void Builder_SitelinkOfUnknownCampaign_Throws()
        {
            AdGrantsFormatException error = Assert.Throws<AdGrantsFormatException>(
                () => new AccountSnapshotBuilder()
                    .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,enabled\n")
                    .AddSitelinksCsv(
                        "Asset,Final URL,Status,Campaign\nDonate,https://example.org/donate,enabled,Missing\n"));

            Assert.Contains("Missing", error.Message, StringComparison.Ordinal);
            Assert.Equal("sitelinks", error.Export);
            Assert.Equal(2, error.line);
        }

        /// <summary>A campaign status, an excluded location and a campaign level sitelink reach the snapshot as written.</summary>
        [Fact]
        public void Builder_StatusExcludedAndSitelinks_AreRead()
        {
            AccountSnapshot snapshot = new AccountSnapshotBuilder()
                .AddCampaignsCsv("Campaign ID,Campaign,Status\n100,One,paused\n")
                .AddLocationsCsv("Campaign ID,Location setting,Location,Location type,Excluded\n100,presence,Denver,city,true\n")
                .AddSitelinksCsv(
                    "Asset,Final URL,Status,Campaign\n"
                    + "Donate,https://example.org/donate,enabled,One\n"
                    + "Volunteer,https://example.org/volunteer,paused,\n")
                .AddPerformanceCsv(
                    "Month,Impressions,Clicks,Conversions,Conversion tracking,Conversion category\n"
                    + "2026-01,10,1,1,enabled,other\n")
                .Build();

            Assert.Equal(CampaignStatus.Paused, snapshot.Campaigns[0].status);
            Assert.True(snapshot.Campaigns[0].GeoTargets[0].excluded);
            Assert.Equal(2, snapshot.Sitelinks.Count);
            Assert.Equal("One", snapshot.Sitelinks[0].campaignName);
            Assert.Null(snapshot.Sitelinks[1].campaignName);
            Assert.Equal(AssetStatus.Paused, snapshot.Sitelinks[1].status);
        }

        /// <summary>The committed fixture folder reads into one campaign, two ad groups, one sitelink and two months.</summary>
        [Fact]
        public void Builder_FixtureFolder_ReadsEveryExport()
        {
            AccountSnapshot snapshot = Fixtures.Snapshot();

            Assert.Single(snapshot.Campaigns);
            Assert.Equal(2, snapshot.Campaigns[0].AdGroups.Count);
            Assert.Single(snapshot.Sitelinks);
            Assert.Equal(2, snapshot.Months.Count);
            Assert.Equal(GeoSpecificity.Region, snapshot.Campaigns[0].GeoTargets[0].specificity);
        }
    }
}
