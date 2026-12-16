// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class StructureRulesTests
    {
        /// <summary>Builds a snapshot that holds one campaign and one compliant month.</summary>
        /// <param name="campaign">The campaign.</param>
        /// <returns>The snapshot.</returns>
        private static AccountSnapshot Snapshot(CampaignData campaign)
        {
            List<CampaignData> campaigns = new List<CampaignData> { campaign };
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                new MonthlyPerformance(new DateOnly(2026, 1, 1), 1000, 100, 2m),
            };

            return new AccountSnapshot(
                campaigns.AsReadOnly(),
                months.AsReadOnly(),
                SampleAccount.TwoSitelinks(),
                new ConversionTracking(true, ConversionCategory.Other));
        }

        /// <summary>Builds a campaign of the given state and type.</summary>
        /// <param name="name">The campaign name.</param>
        /// <param name="status">The served state.</param>
        /// <param name="type">The campaign type.</param>
        /// <param name="adGroups">The ad groups.</param>
        /// <returns>The campaign.</returns>
        private static CampaignData Campaign(
            string name,
            EntityStatus status,
            CampaignType type,
            params AdGroupData[] adGroups)
        {
            return new CampaignData(
                name,
                name,
                GeoSetting.Unknown,
                new List<GeoTarget>().AsReadOnly(),
                new List<AdGroupData>(adGroups).AsReadOnly(),
                status,
                type);
        }

        /// <summary>Builds an ad group of the given state with its ads.</summary>
        /// <param name="campaign">The campaign name.</param>
        /// <param name="name">The ad group name.</param>
        /// <param name="status">The served state.</param>
        /// <param name="ads">The ads.</param>
        /// <returns>The ad group.</returns>
        private static AdGroupData AdGroup(
            string campaign,
            string name,
            EntityStatus status,
            params AdData[] ads)
        {
            return new AdGroupData(
                campaign + " / " + name,
                name,
                new List<AdData>(ads).AsReadOnly(),
                new List<KeywordData>().AsReadOnly(),
                status);
        }

        /// <summary>Builds an ad.</summary>
        /// <param name="id">The ad id.</param>
        /// <param name="type">The ad type.</param>
        /// <param name="status">The served state.</param>
        /// <returns>The ad.</returns>
        private static AdData Ad(string id, AdType type, AdStatus status)
        {
            return new AdData(id, type, status);
        }

        /// <summary>Proves a campaign with one enabled ad group is an error that names the campaign.</summary>
        [Fact]
        public void OneEnabledAdGroup_Error()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled)));

            IReadOnlyList<AdGrantsFinding> findings = new AdGroupsPerCampaignRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("Community Outreach", findings[0].Subject);
        }

        /// <summary>Proves a second ad group that is paused does not count, so the campaign is still an error.</summary>
        [Fact]
        public void OneEnabledPlusOnePaused_StillError()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled),
                    AdGroup("Community Outreach", "Donations", EntityStatus.Paused)));

            IReadOnlyList<AdGrantsFinding> findings = new AdGroupsPerCampaignRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Contains("1 enabled ad group(s)", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves an ad group whose status the export does not state is not counted, so a missing status can never hide
        /// a real violation.
        /// </summary>
        [Fact]
        public void UnknownStatusAdGroup_DoesNotCount()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled),
                    AdGroup("Community Outreach", "Donations", EntityStatus.Unknown)));

            IReadOnlyList<AdGrantsFinding> findings = new AdGroupsPerCampaignRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Contains("1 enabled ad group(s)", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a campaign with two enabled ad groups passes the structure rule.</summary>
        [Fact]
        public void TwoEnabledAdGroups_Passes()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled),
                    AdGroup("Community Outreach", "Donations", EntityStatus.Enabled)));

            Assert.Empty(new AdGroupsPerCampaignRule().Evaluate(snapshot));
        }

        /// <summary>Proves a paused campaign is not checked for its ad group count.</summary>
        [Fact]
        public void PausedCampaign_NotChecked()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Paused,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled)));

            Assert.Empty(new AdGroupsPerCampaignRule().Evaluate(snapshot));
        }

        /// <summary>Proves a Smart campaign is not checked, because the account does not build its ad groups.</summary>
        [Fact]
        public void SmartCampaign_NotChecked()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Smart,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled)));

            Assert.Empty(new AdGroupsPerCampaignRule().Evaluate(snapshot));
        }

        /// <summary>Proves an ad group with one enabled text ad is a warning.</summary>
        [Fact]
        public void OneTextAd_Warning()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup(
                        "Community Outreach",
                        "Mentoring",
                        EntityStatus.Enabled,
                        Ad("ad-1", AdType.Text, AdStatus.Enabled))));

            IReadOnlyList<AdGrantsFinding> findings = new AdsPerAdGroupRule(true, true).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal("Community Outreach / Mentoring", findings[0].Subject);
        }

        /// <summary>Proves one enabled responsive search ad satisfies the rule by default.</summary>
        [Fact]
        public void OneRsa_PassesByDefault()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup(
                        "Community Outreach",
                        "Mentoring",
                        EntityStatus.Enabled,
                        Ad("ad-1", AdType.ResponsiveSearch, AdStatus.Enabled))));

            Assert.Empty(new AdsPerAdGroupRule(true, true).Evaluate(snapshot));
        }

        /// <summary>Proves one responsive search ad warns when the response search exemption is switched off.</summary>
        [Fact]
        public void OneRsa_OptionOff_Warning()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup(
                        "Community Outreach",
                        "Mentoring",
                        EntityStatus.Enabled,
                        Ad("ad-1", AdType.ResponsiveSearch, AdStatus.Enabled))));

            IReadOnlyList<AdGrantsFinding> findings = new AdsPerAdGroupRule(true, false).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
        }

        /// <summary>Proves the ads per group finding is marked unconfirmed, because the guide does not state the minimum.</summary>
        [Fact]
        public void AdsPerGroupFinding_IsUnconfirmed()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup(
                        "Community Outreach",
                        "Mentoring",
                        EntityStatus.Enabled,
                        Ad("ad-1", AdType.Text, AdStatus.Enabled))));

            IReadOnlyList<AdGrantsFinding> findings = new AdsPerAdGroupRule(true, true).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(FindingConfidence.Unconfirmed, findings[0].confidence);
            Assert.Contains("does not list it", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves the ad groups per campaign finding is confirmed, because the guide states the minimum.</summary>
        [Fact]
        public void AdGroupsRuleFinding_IsConfirmed()
        {
            AccountSnapshot snapshot = Snapshot(
                Campaign(
                    "Community Outreach",
                    EntityStatus.Enabled,
                    CampaignType.Search,
                    AdGroup("Community Outreach", "Mentoring", EntityStatus.Enabled)));

            IReadOnlyList<AdGrantsFinding> findings = new AdGroupsPerCampaignRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(FindingConfidence.Confirmed, findings[0].confidence);
            Assert.Equal("structure.ad-groups-per-campaign", findings[0].RuleId);
        }
    }
}
