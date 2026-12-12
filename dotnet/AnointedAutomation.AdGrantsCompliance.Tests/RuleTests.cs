// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class RuleTests
    {
        /// <summary>One month below the 5 percent line is a warning, because the account is not yet at risk.</summary>
        [Fact]
        public void AccountCtr_SingleMonthBelow_IsAWarning()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 20, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new AccountCtrRule(5m).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal("2026-01", findings[0].Subject);
        }

        /// <summary>Two months in a row below the line is an error, because the account can be deactivated.</summary>
        [Fact]
        public void AccountCtr_SecondConsecutiveMonthBelow_IsAnError()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 20, 2),
                SampleAccount.Month(2026, 2, 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new AccountCtrRule(5m).Evaluate(snapshot);

            Assert.Equal(2, findings.Count);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal(AdGrantSeverity.Error, findings[1].severity);
        }

        /// <summary>A gap in the export breaks the run, so two low months that are not neighbours stay warnings.</summary>
        [Fact]
        public void AccountCtr_MonthMissingBetween_IsNotConsecutive()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 20, 2),
                SampleAccount.Month(2026, 3, 1000, 10, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new AccountCtrRule(5m).Evaluate(snapshot);

            Assert.Equal(2, findings.Count);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal(AdGrantSeverity.Warning, findings[1].severity);
        }

        /// <summary>A month above the line produces no finding.</summary>
        [Fact]
        public void AccountCtr_CompliantMonth_ProducesNoFinding()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 100, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new AccountCtrRule(5m).Evaluate(snapshot));
        }

        /// <summary>The CTR finding cites the account management policy page.</summary>
        [Fact]
        public void AccountCtr_Finding_CitesTheAccountManagementPolicy()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 20, 2),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new AccountCtrRule(5m).Evaluate(snapshot);

            Assert.Equal(PolicySources.AccountManagement.Url, findings[0].SourceUrl);
            Assert.Equal(PolicySources.AccountManagement.verifiedOn, findings[0].verifiedOn);
        }

        /// <summary>A keyword with Quality Score 2 is reported, and the rule is marked unconfirmed.</summary>
        [Fact]
        public void QualityScore_ScoreTwo_IsReportedAsUnconfirmed()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2, SampleAccount.Keyword("mentoring for teens", 2))));

            IReadOnlyList<AdGrantsFinding> findings = new QualityScoreRule(2).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(FindingConfidence.Unconfirmed, findings[0].confidence);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>A keyword the export gives no score is not reported, because the score is unknown.</summary>
        [Fact]
        public void QualityScore_UnknownScore_IsNotReported()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2, SampleAccount.Keyword("mentoring for teens", 0))));

            Assert.Empty(new QualityScoreRule(2).Evaluate(snapshot));
        }

        /// <summary>A single-word keyword on the documented list is allowed.</summary>
        [Fact]
        public void SingleWord_DocumentedException_IsNotReported()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("donations", 2, SampleAccount.Keyword("donate", 9))));

            Assert.Empty(new SingleWordKeywordRule(Array.Empty<string>(), Array.Empty<string>()).Evaluate(snapshot));
        }

        /// <summary>An owned brand term is allowed as a single-word keyword.</summary>
        [Fact]
        public void SingleWord_BrandTerm_IsNotReported()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("brand", 2, SampleAccount.Keyword("HopeWorks", 9))));

            SingleWordKeywordRule rule = new SingleWordKeywordRule(new[] { "hopeworks" }, Array.Empty<string>());

            Assert.Empty(rule.Evaluate(snapshot));
        }

        /// <summary>A single word that is not an exception is an error.</summary>
        [Fact]
        public void SingleWord_OtherWord_IsReported()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2, SampleAccount.Keyword("mentor", 9))));

            IReadOnlyList<AdGrantsFinding> findings =
                new SingleWordKeywordRule(Array.Empty<string>(), Array.Empty<string>()).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("mentor", findings[0].Subject);
        }

        /// <summary>The presence or interest setting breaks the account management policy.</summary>
        [Fact]
        public void GeoTargeting_PresenceOrInterest_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.PresenceOrInterest, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new GeoTargetingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>A country target is too broad, so the rule warns.</summary>
        [Fact]
        public void GeoTargeting_CountryTarget_IsAWarning()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.Country("United States")));

            IReadOnlyList<AdGrantsFinding> findings = new GeoTargetingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
        }

        /// <summary>
        /// Proves a campaign an export gives no location setting for is not called presence or interest, because an
        /// imported account would otherwise always fail geo on false data.
        /// </summary>
        [Fact]
        public void GeoTargeting_UnknownSetting_IsNotReported()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Unknown,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            Assert.Empty(new GeoTargetingRule().Evaluate(snapshot));
        }

        /// <summary>Proves an excluded location is not called too broad, because the ads never show there.</summary>
        [Fact]
        public void GeoTargeting_ExcludedCountry_IsNotReported()
        {
            List<GeoTarget> targets = new List<GeoTarget>
            {
                SampleAccount.City("Denver"),
                new GeoTarget("United States", GeoSpecificity.Country, true),
            };
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    targets.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            Assert.Empty(new GeoTargetingRule().Evaluate(snapshot));
        }

        /// <summary>
        /// Proves a campaign whose only target is an exclusion is an error, because it shows its ads everywhere and
        /// the excluded row must not stand in for a target.
        /// </summary>
        [Fact]
        public void GeoTargeting_OnlyExcludedTargets_IsAnError()
        {
            List<GeoTarget> targets = new List<GeoTarget>
            {
                new GeoTarget("United States", GeoSpecificity.Country, true),
            };
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    targets.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new GeoTargetingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>A campaign with no target at all is an error.</summary>
        [Fact]
        public void GeoTargeting_NoTarget_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget>().AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new GeoTargetingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>One ad group in a campaign is an error.</summary>
        [Fact]
        public void AdGroupsPerCampaign_OneAdGroup_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new AdGroupsPerCampaignRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>One enabled ad in an ad group is a warning, and the rule says its wording is unconfirmed.</summary>
        [Fact]
        public void AdsPerAdGroup_OneEnabledAd_IsAnUnconfirmedWarning()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("first", 2),
                    SampleAccount.AdGroup("second", 1)));

            IReadOnlyList<AdGrantsFinding> findings = new AdsPerAdGroupRule(true, true).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal(FindingConfidence.Unconfirmed, findings[0].confidence);
        }

        /// <summary>An ad group with an enabled responsive search ad is skipped when the exemption is on.</summary>
        [Fact]
        public void AdsPerAdGroup_ResponsiveSearchExemption_SkipsTheAdGroup()
        {
            List<AdData> ads = new List<AdData>
            {
                new AdData("rsa", AdType.ResponsiveSearch, AdStatus.Enabled),
            };
            AdGroupData adGroup = new AdGroupData(
                "second",
                "Second",
                ads.AsReadOnly(),
                new List<KeywordData>().AsReadOnly(),
                EntityStatus.Enabled);
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("first", 2),
                    adGroup));

            Assert.Empty(new AdsPerAdGroupRule(true, true).Evaluate(snapshot));
            Assert.Single(new AdsPerAdGroupRule(true, false).Evaluate(snapshot));
            Assert.Empty(new AdsPerAdGroupRule(false, true).Evaluate(snapshot));
        }

        /// <summary>One sitelink asset is an error, because the policy asks for two.</summary>
        [Fact]
        public void Sitelink_OneAsset_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                1,
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new SitelinkRule(2).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>An account without conversion tracking is an error.</summary>
        [Fact]
        public void ConversionTracking_TrackingOff_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                new ConversionTracking(false, ConversionCategory.Other),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new ConversionTrackingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>A conversion category other than Other does not qualify.</summary>
        [Fact]
        public void ConversionTracking_WrongCategory_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                new ConversionTracking(true, ConversionCategory.None),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new ConversionTrackingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>A month with no conversion is a warning, because the program asks for one a month.</summary>
        [Fact]
        public void ConversionTracking_MonthWithoutConversion_IsAWarning()
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                SampleAccount.Month(2026, 1, 1000, 100, 0),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotOf(
                months.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new ConversionTrackingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal("2026-01", findings[0].Subject);
        }
    }
}
