// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class RuleTests
    {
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
        /// Proves an enabled campaign whose only target is an exclusion is reported once, by GeoMissingRule, because
        /// GeoTargetingRule defers to it.
        /// </summary>
        [Fact]
        public void GeoTargeting_OnlyExcludedTargets_DefersToGeoMissingRule()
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

            Assert.Empty(new GeoTargetingRule().Evaluate(snapshot));
            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("geo.missing", findings[0].RuleId);
        }

        /// <summary>An enabled campaign with no target is reported once, by GeoMissingRule, because GeoTargetingRule defers to it.</summary>
        [Fact]
        public void GeoTargeting_NoTarget_DefersToGeoMissingRule()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget>().AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            Assert.Empty(new GeoTargetingRule().Evaluate(snapshot));
            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>
        /// Proves an enabled campaign that targets every country is reported once, by GeoMissingRule, because
        /// GeoTargetingRule defers its all-countries target to it.
        /// </summary>
        [Fact]
        public void GeoTargeting_AllCountries_DefersToGeoMissingRule()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.AllCountries()));

            Assert.Empty(new GeoTargetingRule().Evaluate(snapshot));
            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Equal("geo.missing", finding.RuleId);
        }

        /// <summary>A paused campaign with no target is still an error of the old rule, because GeoMissingRule skips paused campaigns.</summary>
        [Fact]
        public void GeoTargeting_PausedCampaignNoTarget_IsAnError()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOfStatus(
                    "Community Outreach",
                    EntityStatus.Paused,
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

        /// <summary>One sitelink asset gives one error, from SitelinksMinimumRule, because SitelinkRule defers to it.</summary>
        [Fact]
        public void Sitelink_OneAsset_DefersToSitelinksMinimumRule()
        {
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                new List<SitelinkAsset>
                {
                    SampleAccount.Sitelink("Donate", "https://example.org/donate"),
                }.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new SitelinkRule(2).Evaluate(snapshot));
            IReadOnlyList<AdGrantsFinding> findings = new SitelinksMinimumRule(false).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("sitelinks.minimum", findings[0].RuleId);
        }

        /// <summary>A minimum above the new rule's two still reports when the new rule passes, so minimumSitelinks keeps working.</summary>
        [Fact]
        public void Sitelink_MinimumAboveNewRule_ReportsShortfall()
        {
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                SampleAccount.TwoSitelinks(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new SitelinksMinimumRule(false).Evaluate(snapshot));
            IReadOnlyList<AdGrantsFinding> findings = new SitelinkRule(3).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }
    }
}
