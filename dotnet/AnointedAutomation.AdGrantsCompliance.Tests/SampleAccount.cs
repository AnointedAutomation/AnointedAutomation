// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>Builds small snapshots for the rule tests, so each test names only what it changes.</summary>
    internal static class SampleAccount
    {
        /// <summary>A city target.</summary>
        /// <param name="name">The city name.</param>
        /// <returns>The target.</returns>
        internal static GeoTarget City(string name)
        {
            return new GeoTarget(name, GeoSpecificity.City, false);
        }

        /// <summary>A country target.</summary>
        /// <param name="name">The country name.</param>
        /// <returns>The target.</returns>
        internal static GeoTarget Country(string name)
        {
            return new GeoTarget(name, GeoSpecificity.Country, false);
        }

        /// <summary>A city the campaign excludes instead of targeting.</summary>
        /// <param name="name">The city name.</param>
        /// <returns>The excluded row.</returns>
        internal static GeoTarget ExcludedCity(string name)
        {
            return new GeoTarget(name, GeoSpecificity.City, true);
        }

        /// <summary>The row Google Ads writes for a campaign that targets every country.</summary>
        /// <returns>The all-countries target.</returns>
        internal static GeoTarget AllCountries()
        {
            return new GeoTarget("All countries and territories", GeoSpecificity.Worldwide, false);
        }

        /// <summary>A keyword with a Quality Score.</summary>
        /// <param name="text">The keyword text.</param>
        /// <param name="score">The Quality Score, 0 for none.</param>
        /// <returns>The keyword.</returns>
        internal static KeywordData Keyword(string text, int score)
        {
            return new KeywordData(text, score);
        }

        /// <summary>An ad group with a number of enabled text ads.</summary>
        /// <param name="id">The ad group id.</param>
        /// <param name="enabledAds">How many enabled text ads to add.</param>
        /// <param name="keywords">The keywords.</param>
        /// <returns>The ad group.</returns>
        internal static AdGroupData AdGroup(string id, int enabledAds, params KeywordData[] keywords)
        {
            List<AdData> ads = new List<AdData>();
            for (int i = 0; i < enabledAds; i++)
            {
                ads.Add(new AdData(id + "-ad-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), AdType.Text, AdStatus.Enabled));
            }

            return new AdGroupData(id, id, ads.AsReadOnly(), new List<KeywordData>(keywords).AsReadOnly());
        }

        /// <summary>An enabled account level sitelink asset.</summary>
        /// <param name="text">The asset text.</param>
        /// <param name="url">The landing page.</param>
        /// <returns>The asset.</returns>
        internal static SitelinkAsset Sitelink(string text, string url)
        {
            return new SitelinkAsset(text, url, AssetStatus.Enabled, null);
        }

        /// <summary>A sitelink asset with a state and a campaign.</summary>
        /// <param name="text">The asset text.</param>
        /// <param name="url">The landing page.</param>
        /// <param name="status">The served state.</param>
        /// <param name="campaignName">The campaign name, or null for an account level asset.</param>
        /// <returns>The asset.</returns>
        internal static SitelinkAsset Sitelink(string text, string url, AssetStatus status, string? campaignName)
        {
            return new SitelinkAsset(text, url, status, campaignName);
        }

        /// <summary>Two different account level sitelink assets, so a compliant snapshot holds the policy minimum.</summary>
        /// <returns>The assets.</returns>
        internal static IReadOnlyList<SitelinkAsset> TwoSitelinks()
        {
            List<SitelinkAsset> assets = new List<SitelinkAsset>
            {
                Sitelink("Donate", "https://example.org/donate"),
                Sitelink("Volunteer", "https://example.org/volunteer"),
            };

            return assets.AsReadOnly();
        }

        /// <summary>A compliant enabled campaign with two ad groups and a city target.</summary>
        /// <param name="name">The campaign name.</param>
        /// <param name="setting">The location setting.</param>
        /// <param name="target">The location target.</param>
        /// <returns>The campaign.</returns>
        internal static CampaignData Campaign(string name, GeoSetting setting, GeoTarget target)
        {
            List<AdGroupData> adGroups = new List<AdGroupData>
            {
                AdGroup(name + "-1", 2),
                AdGroup(name + "-2", 2),
            };

            return new CampaignData(
                name,
                name,
                setting,
                new List<GeoTarget> { target }.AsReadOnly(),
                adGroups.AsReadOnly(),
                CampaignStatus.Enabled);
        }

        /// <summary>One month of performance.</summary>
        /// <param name="year">The year.</param>
        /// <param name="month">The month.</param>
        /// <param name="impressions">The impressions.</param>
        /// <param name="clicks">The clicks.</param>
        /// <param name="conversions">The conversions.</param>
        /// <returns>The month.</returns>
        internal static MonthlyPerformance Month(int year, int month, long impressions, long clicks, long conversions)
        {
            return new MonthlyPerformance(new DateOnly(year, month, 1), impressions, clicks, conversions);
        }

        /// <summary>A snapshot with the given campaigns, two compliant months, two sitelinks and tracking on.</summary>
        /// <param name="campaigns">The campaigns.</param>
        /// <returns>The snapshot.</returns>
        internal static AccountSnapshot Snapshot(params CampaignData[] campaigns)
        {
            return Snapshot(new ConversionTracking(true, ConversionCategory.Other), campaigns);
        }

        /// <summary>An enabled campaign with the given setting, targets and ad groups.</summary>
        /// <param name="setting">The location setting.</param>
        /// <param name="targets">The location targets.</param>
        /// <param name="adGroups">The ad groups.</param>
        /// <returns>The campaign.</returns>
        internal static CampaignData CampaignOf(GeoSetting setting, IReadOnlyList<GeoTarget> targets, params AdGroupData[] adGroups)
        {
            return CampaignOfStatus("Community Outreach", CampaignStatus.Enabled, setting, targets, adGroups);
        }

        /// <summary>A campaign with the given name, state, setting, targets and ad groups.</summary>
        /// <param name="name">The campaign name.</param>
        /// <param name="status">The served state.</param>
        /// <param name="setting">The location setting.</param>
        /// <param name="targets">The location targets.</param>
        /// <param name="adGroups">The ad groups.</param>
        /// <returns>The campaign.</returns>
        internal static CampaignData CampaignOfStatus(
            string name,
            CampaignStatus status,
            GeoSetting setting,
            IReadOnlyList<GeoTarget> targets,
            params AdGroupData[] adGroups)
        {
            return new CampaignData(
                name,
                name,
                setting,
                targets,
                new List<AdGroupData>(adGroups).AsReadOnly(),
                status);
        }

        /// <summary>A snapshot with the given months and campaigns.</summary>
        /// <param name="months">The monthly performance.</param>
        /// <param name="campaigns">The campaigns.</param>
        /// <returns>The snapshot.</returns>
        internal static AccountSnapshot SnapshotOf(IReadOnlyList<MonthlyPerformance> months, params CampaignData[] campaigns)
        {
            return new AccountSnapshot(
                new List<CampaignData>(campaigns).AsReadOnly(),
                months,
                TwoSitelinks(),
                new ConversionTracking(true, ConversionCategory.Other));
        }

        /// <summary>A snapshot with the given sitelink assets and campaigns.</summary>
        /// <param name="sitelinks">The sitelink assets.</param>
        /// <param name="campaigns">The campaigns.</param>
        /// <returns>The snapshot.</returns>
        internal static AccountSnapshot SnapshotWithSitelinks(IReadOnlyList<SitelinkAsset> sitelinks, params CampaignData[] campaigns)
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                Month(2026, 1, 1000, 100, 2),
            };

            return new AccountSnapshot(
                new List<CampaignData>(campaigns).AsReadOnly(),
                months.AsReadOnly(),
                sitelinks,
                new ConversionTracking(true, ConversionCategory.Other));
        }

        /// <summary>A snapshot with the given conversion setup and campaigns.</summary>
        /// <param name="conversion">The conversion setup.</param>
        /// <param name="campaigns">The campaigns.</param>
        /// <returns>The snapshot.</returns>
        internal static AccountSnapshot Snapshot(ConversionTracking conversion, params CampaignData[] campaigns)
        {
            List<MonthlyPerformance> months = new List<MonthlyPerformance>
            {
                Month(2026, 1, 1000, 100, 2),
            };

            return new AccountSnapshot(
                new List<CampaignData>(campaigns).AsReadOnly(),
                months.AsReadOnly(),
                TwoSitelinks(),
                conversion);
        }
    }
}
