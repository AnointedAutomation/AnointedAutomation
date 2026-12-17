// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class ModelTests
    {
        /// <summary>A finding without a rule id is refused, because a report could not group it.</summary>
        [Fact]
        public void Finding_BlankRuleId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new AdGrantsFinding(" ", AdGrantSeverity.Error, "Message.", PolicySources.ComplianceGuide, FindingConfidence.Confirmed));
        }

        /// <summary>A finding with the undetermined severity is refused, so every finding matters to the counts.</summary>
        [Fact]
        public void Finding_SeverityNone_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new AdGrantsFinding("account-ctr", AdGrantSeverity.None, "Message.", PolicySources.ComplianceGuide, FindingConfidence.Confirmed));
        }

        /// <summary>A finding carries the policy URL and the verified date on its own.</summary>
        [Fact]
        public void Finding_CarriesSourceUrlAndVerifiedDate()
        {
            AdGrantsFinding finding = new AdGrantsFinding(
                "account-ctr",
                AdGrantSeverity.Warning,
                "Message.",
                PolicySources.AccountManagement,
                FindingConfidence.Unconfirmed,
                "2026-01");

            Assert.Equal("https://support.google.com/nonprofits/answer/117827", finding.SourceUrl);
            Assert.Equal(new DateOnly(2026, 12, 9), finding.verifiedOn);
            Assert.Equal(FindingConfidence.Unconfirmed, finding.confidence);
        }

        /// <summary>The finding line names the severity, the rule, the message and the subject.</summary>
        [Fact]
        public void Finding_ToString_NamesSeverityRuleAndSubject()
        {
            AdGrantsFinding finding = new AdGrantsFinding(
                "sitelinks",
                AdGrantSeverity.Error,
                "Add sitelinks.",
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed);

            Assert.Equal("[Error] sitelinks: Add sitelinks.", finding.ToString());
        }

        /// <summary>Every policy source is an https page with a verified date.</summary>
        [Fact]
        public void PolicySources_All_CiteHttpsPagesOnTheVerifiedDate()
        {
            Assert.Equal(3, PolicySources.All.Count);
            for (int i = 0; i < PolicySources.All.Count; i++)
            {
                Assert.StartsWith("https://support.google.com/nonprofits/answer/", PolicySources.All[i].Url, StringComparison.Ordinal);
                Assert.Equal(PolicySources.VerifiedOn, PolicySources.All[i].verifiedOn);
            }
        }

        /// <summary>A policy source lookup with an unknown id names the id, so a typo is easy to fix.</summary>
        [Fact]
        public void PolicySource_FindUnknownId_Throws()
        {
            KeyNotFoundException error = Assert.Throws<KeyNotFoundException>(() => PolicySources.Find("no-such-page"));

            Assert.Contains("no-such-page", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A Quality Score above 10 is refused, because the export cannot report one.</summary>
        [Fact]
        public void Keyword_ScoreAboveTen_Throws()
        {
            Assert.Throws<ArgumentException>(() => new KeywordData("mentoring", 11, null, null));
        }

        /// <summary>An account snapshot needs a campaign, so an empty export is never a silent pass.</summary>
        [Fact]
        public void Snapshot_NoCampaigns_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new AccountSnapshot(
                    new List<CampaignData>().AsReadOnly(),
                    new List<MonthlyPerformance>().AsReadOnly(),
                    SampleAccount.TwoSitelinks(),
                    new ConversionTracking(true, ConversionCategory.Other)));
        }

        /// <summary>Clicks above impressions are refused, so a CTR cannot be above 100 percent.</summary>
        [Fact]
        public void MonthlyPerformance_ClicksAboveImpressions_Throws()
        {
            Assert.Throws<ArgumentException>(() => SampleAccount.Month((2026, 1), 10, 20, 0));
        }

        /// <summary>A month with no impressions has a CTR of zero, which the CTR rule counts as a miss.</summary>
        [Fact]
        public void MonthlyPerformance_NoImpressions_HasZeroCtr()
        {
            MonthlyPerformance month = SampleAccount.Month((2026, 1), 0, 0, 0);

            Assert.True(month.ClickThroughRatePercent.HasValue);
            Assert.Equal(0m, month.ClickThroughRatePercent.Value);
        }

        /// <summary>A sitelink asset without text is refused, because the uniqueness key needs it.</summary>
        [Fact]
        public void SitelinkAsset_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new SitelinkAsset(" ", "https://example.org/donate", EntityStatus.Enabled, null));
        }

        /// <summary>A sitelink asset whose final URL is not an absolute web address is refused.</summary>
        [Fact]
        public void SitelinkAsset_InvalidUrl_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new SitelinkAsset("Donate", "not a web address", EntityStatus.Enabled, null));
        }

        /// <summary>A sitelink asset with an unknown status is refused, so a missing status is never guessed.</summary>
        [Fact]
        public void SitelinkAsset_UnknownStatus_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new SitelinkAsset("Donate", "https://example.org/donate", EntityStatus.Unknown, null));
        }

        /// <summary>A blank campaign cell makes an account level asset, not a campaign asset.</summary>
        [Fact]
        public void SitelinkAsset_BlankCampaign_IsAccountLevel()
        {
            SitelinkAsset asset = new SitelinkAsset("Donate", "https://example.org/donate", EntityStatus.Enabled, " ");

            Assert.Null(asset.campaignName);
        }
    }
}
