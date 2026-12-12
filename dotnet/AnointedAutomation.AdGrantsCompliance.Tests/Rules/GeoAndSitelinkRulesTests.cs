// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Proves the three account management rules of issue #887: an enabled campaign needs specific location targeting, a
    /// declared service area bounds the targets, and the account needs two unique enabled sitelink assets.
    /// </summary>
    public sealed class GeoAndSitelinkRulesTests
    {
        /// <summary>
        /// A campaign whose only target is <c>All countries and territories</c> is an Error that names the all-countries
        /// reason, because the policy asks for proper location settings.
        /// </summary>
        [Fact]
        public void AllCountries_Error()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.AllCountries() }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Equal("geo.missing", finding.RuleId);
            Assert.Equal("Community Outreach", finding.Subject);
            Assert.Contains("(targets all countries and territories)", finding.Message, System.StringComparison.Ordinal);
            Assert.Contains(GeoMissingRule.Fix, finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>An enabled campaign with no location row at all is an Error that names the no-target reason.</summary>
        [Fact]
        public void NoTargetedLocations_Error()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget>().AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Contains("(no targeted locations)", finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>A campaign that only excludes locations targets none, so it is an Error, not a pass.</summary>
        [Fact]
        public void OnlyExcludedLocations_Error()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.ExcludedCity("Denver") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));

            IReadOnlyList<AdGrantsFinding> findings = new GeoMissingRule().Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Contains("(no targeted locations)", finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>A campaign with a city target has specific targeting, so the rule passes it.</summary>
        [Fact]
        public void CityTarget_Passes()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new GeoMissingRule().Evaluate(snapshot));
        }

        /// <summary>A paused campaign serves no ads, so its missing location is not reported.</summary>
        [Fact]
        public void PausedCampaignNoLocations_NoFinding()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOfStatus(
                    "Holiday",
                    CampaignStatus.Paused,
                    GeoSetting.Presence,
                    new List<GeoTarget>().AsReadOnly(),
                    SampleAccount.AdGroup("holiday", 2)));

            Assert.Empty(new GeoMissingRule().Evaluate(snapshot));
        }

        /// <summary>
        /// Without a declared service area the breadth rule judges nothing and gives exactly one Info finding, so a
        /// service area is never invented.
        /// </summary>
        [Fact]
        public void NoServiceArea_OnlyInfoSkip()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings =
                new GeoServiceAreaRule(new List<string>().AsReadOnly()).Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Info, finding.severity);
            Assert.Equal("geo.broader-than-service-area", finding.RuleId);
            Assert.Null(finding.Subject);
            Assert.Equal(GeoServiceAreaRule.SkipMessage, finding.Message);
        }

        /// <summary>A target outside the declared service area is a Warning that names the campaign and the location.</summary>
        [Fact]
        public void LocationOutsideServiceArea_Warning()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver"), SampleAccount.City("Boulder") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));
            GeoServiceAreaRule rule = new GeoServiceAreaRule(new List<string> { "Denver" }.AsReadOnly());

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, finding.severity);
            Assert.Equal("Community Outreach / Boulder", finding.Subject);
            Assert.Contains("targets 'Boulder', which is not in your declared service area", finding.Message, System.StringComparison.Ordinal);
            Assert.Contains(GeoServiceAreaRule.Fix, finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>The service area match ignores case and the ends of the text, so a Denver target passes a DENVER area.</summary>
        [Fact]
        public void LocationInServiceAreaCaseInsensitive_Passes()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City(" Denver ") }.AsReadOnly(),
                    SampleAccount.AdGroup("mentoring", 2)));
            GeoServiceAreaRule rule = new GeoServiceAreaRule(new List<string> { "DENVER" }.AsReadOnly());

            Assert.Empty(rule.Evaluate(snapshot));
        }

        /// <summary>
        /// Two enabled assets with the same text and URL are one asset, so they leave the account under the minimum and
        /// the Error reports one unique asset.
        /// </summary>
        [Fact]
        public void DuplicateSitelinkTextAndUrl_CountsOnce()
        {
            List<SitelinkAsset> assets = new List<SitelinkAsset>
            {
                SampleAccount.Sitelink("Donate today", "https://example.org/donate"),
                SampleAccount.Sitelink(" Donate Today ", "https://example.org/donate"),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                assets.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new SitelinksMinimumRule(false).Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Null(finding.Subject);
            Assert.Contains("The account has 1 unique enabled sitelink asset(s)", finding.Message, System.StringComparison.Ordinal);
            Assert.Contains(SitelinksMinimumRule.Fix, finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>Two assets with different text and URL meet the policy minimum, so the rule reports nothing.</summary>
        [Fact]
        public void TwoUniqueSitelinks_Passes()
        {
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                SampleAccount.TwoSitelinks(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new SitelinksMinimumRule(false).Evaluate(snapshot));
        }

        /// <summary>A paused asset does not serve, so it is not counted and the account stays under the minimum.</summary>
        [Fact]
        public void PausedSitelink_NotCounted()
        {
            List<SitelinkAsset> assets = new List<SitelinkAsset>
            {
                SampleAccount.Sitelink("Donate", "https://example.org/donate"),
                SampleAccount.Sitelink("Volunteer", "https://example.org/volunteer", AssetStatus.Paused, null),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                assets.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new SitelinksMinimumRule(false).Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Contains("The account has 1 unique enabled sitelink asset(s)", finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// In per-campaign mode a campaign with one own asset and no account level asset is an Error that names the
        /// campaign, because that campaign cannot show two sitelinks.
        /// </summary>
        [Fact]
        public void PerCampaign_CampaignWithOneOwnAndNoAccountLevel_Error()
        {
            List<SitelinkAsset> assets = new List<SitelinkAsset>
            {
                SampleAccount.Sitelink("Donate", "https://example.org/donate", AssetStatus.Enabled, "Community"),
            };
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                assets.AsReadOnly(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            IReadOnlyList<AdGrantsFinding> findings = new SitelinksMinimumRule(true).Evaluate(snapshot);

            AdGrantsFinding finding = Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, finding.severity);
            Assert.Equal("Community", finding.Subject);
            Assert.Contains("Campaign 'Community' has 1 unique enabled sitelink asset(s)", finding.Message, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// In per-campaign mode the account level assets belong to every campaign, so two of them pass a campaign that has
        /// none of its own.
        /// </summary>
        [Fact]
        public void PerCampaign_AccountLevelCountsForEveryCampaign_Passes()
        {
            AccountSnapshot snapshot = SampleAccount.SnapshotWithSitelinks(
                SampleAccount.TwoSitelinks(),
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            Assert.Empty(new SitelinksMinimumRule(true).Evaluate(snapshot));
        }
    }
}
