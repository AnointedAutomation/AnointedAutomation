// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>How a campaign targets locations. The policy requires the presence setting.</summary>
    public enum GeoSetting
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>People in, or regularly in, the targeted locations.</summary>
        Presence = 1,

        /// <summary>People in, regularly in, or who showed interest in the targeted locations.</summary>
        PresenceOrInterest = 2
    }

    /// <summary>How specific a location target is.</summary>
    public enum GeoSpecificity
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>Everywhere.</summary>
        Worldwide = 1,

        /// <summary>A whole country.</summary>
        Country = 2,

        /// <summary>A state, province or region.</summary>
        Region = 3,

        /// <summary>A city or a smaller area.</summary>
        City = 4
    }

    /// <summary>The kind of ad, as the export names it.</summary>
    public enum AdType
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>A text ad.</summary>
        Text = 1,

        /// <summary>A responsive search ad.</summary>
        ResponsiveSearch = 2,

        /// <summary>A responsive display ad.</summary>
        ResponsiveDisplay = 3,

        /// <summary>Any other ad type.</summary>
        Other = 4
    }

    /// <summary>The served state of an ad.</summary>
    public enum AdStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The ad can serve.</summary>
        Enabled = 1,

        /// <summary>The ad is paused.</summary>
        Paused = 2,

        /// <summary>The ad is removed.</summary>
        Removed = 3
    }

    /// <summary>The served state of a campaign, so a rule reads only the campaigns that can serve.</summary>
    public enum CampaignStatus
    {
        /// <summary>Not determined: the export did not say. A campaign is never built with it.</summary>
        Unknown = 0,

        /// <summary>The campaign can serve.</summary>
        Enabled = 1,

        /// <summary>The campaign is paused.</summary>
        Paused = 2,

        /// <summary>The campaign is removed.</summary>
        Removed = 3
    }

    /// <summary>The served state of a sitelink asset.</summary>
    public enum AssetStatus
    {
        /// <summary>Not determined: the export did not say. An asset is never built with it.</summary>
        Unknown = 0,

        /// <summary>The asset can serve.</summary>
        Enabled = 1,

        /// <summary>The asset is paused.</summary>
        Paused = 2,

        /// <summary>The asset is removed.</summary>
        Removed = 3
    }

    /// <summary>The conversion action category the account records.</summary>
    public enum ConversionCategory
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The <c>Other</c> category the policy asks for.</summary>
        Other = 1,

        /// <summary>Any other category, which does not qualify.</summary>
        None = 2
    }

    /// <summary>One location target of a campaign.</summary>
    public sealed class GeoTarget
    {
        /// <summary>Creates a location target.</summary>
        /// <param name="Name">The target as the export names it, for example <c>Denver</c>. Not null or blank.</param>
        /// <param name="specificity">How specific the target is. <see cref="GeoSpecificity.Unknown"/> is rejected.</param>
        /// <param name="excluded">True when the row excludes the location instead of targeting it.</param>
        /// <exception cref="ArgumentException">The name is null or blank, or the specificity is Unknown.</exception>
        public GeoTarget(string Name, GeoSpecificity specificity, bool excluded)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A location target needs a name.", nameof(Name));
            }
            if (specificity == GeoSpecificity.Unknown)
            {
                throw new ArgumentException("A location target needs a specificity.", nameof(specificity));
            }

            this.Name = Name;
            this.specificity = specificity;
            this.excluded = excluded;
        }

        /// <summary>The target as the export names it.</summary>
        public string Name { get; }

        /// <summary>How specific the target is.</summary>
        public GeoSpecificity specificity { get; }

        /// <summary>True when the row excludes the location instead of targeting it.</summary>
        public bool excluded { get; }
    }

    /// <summary>One ad of an ad group.</summary>
    public sealed class AdData
    {
        /// <summary>Creates an ad.</summary>
        /// <param name="Id">The ad id from the export. Not null or blank.</param>
        /// <param name="type">The kind of ad. <see cref="AdType.Unknown"/> is rejected.</param>
        /// <param name="status">The served state. <see cref="AdStatus.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">The id is null or blank, or an enum is Unknown.</exception>
        public AdData(string Id, AdType type, AdStatus status)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("An ad needs an id.", nameof(Id));
            }
            if (type == AdType.Unknown)
            {
                throw new ArgumentException("An ad needs a type.", nameof(type));
            }
            if (status == AdStatus.Unknown)
            {
                throw new ArgumentException("An ad needs a status.", nameof(status));
            }

            this.Id = Id;
            this.type = type;
            this.status = status;
        }

        /// <summary>The ad id from the export.</summary>
        public string Id { get; }

        /// <summary>The kind of ad.</summary>
        public AdType type { get; }

        /// <summary>The served state.</summary>
        public AdStatus status { get; }
    }

    /// <summary>One keyword of an ad group, with the Quality Score the export reports.</summary>
    public sealed class KeywordData
    {
        /// <summary>Creates a keyword.</summary>
        /// <param name="Text">The keyword text. Not null or blank.</param>
        /// <param name="qualityScore">The Quality Score from 1 to 10, or 0 when the export has none. Above 10 is rejected.</param>
        /// <exception cref="ArgumentException">The text is null or blank, or the score is outside 0 to 10.</exception>
        public KeywordData(string Text, int qualityScore)
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("A keyword needs text.", nameof(Text));
            }
            if (qualityScore < 0 || qualityScore > 10)
            {
                throw new ArgumentException("A Quality Score is 1 to 10, or 0 when unknown.", nameof(qualityScore));
            }

            this.Text = Text;
            this.qualityScore = qualityScore;
        }

        /// <summary>The keyword text.</summary>
        public string Text { get; }

        /// <summary>The Quality Score from 1 to 10, or 0 when the export has none.</summary>
        public int qualityScore { get; }
    }

    /// <summary>One ad group with its ads and keywords.</summary>
    public sealed class AdGroupData
    {
        /// <summary>Creates an ad group.</summary>
        /// <param name="Id">The ad group id from the export. Not null or blank.</param>
        /// <param name="Name">The ad group name. Not null or blank.</param>
        /// <param name="Ads">The ads of the ad group. Not null.</param>
        /// <param name="Keywords">The keywords of the ad group. Not null.</param>
        /// <exception cref="ArgumentException">A string is null or blank.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public AdGroupData(string Id, string Name, IReadOnlyList<AdData> Ads, IReadOnlyList<KeywordData> Keywords)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("An ad group needs an id.", nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("An ad group needs a name.", nameof(Name));
            }
            if (Ads == null)
            {
                throw new ArgumentNullException(nameof(Ads));
            }
            if (Keywords == null)
            {
                throw new ArgumentNullException(nameof(Keywords));
            }

            this.Id = Id;
            this.Name = Name;
            this.Ads = Ads;
            this.Keywords = Keywords;
        }

        /// <summary>The ad group id from the export.</summary>
        public string Id { get; }

        /// <summary>The ad group name.</summary>
        public string Name { get; }

        /// <summary>The ads of the ad group.</summary>
        public IReadOnlyList<AdData> Ads { get; }

        /// <summary>The keywords of the ad group.</summary>
        public IReadOnlyList<KeywordData> Keywords { get; }

        /// <summary>True when the ad group holds an enabled responsive search ad.</summary>
        public bool HasEnabledResponsiveSearchAd
        {
            get
            {
                for (int i = 0; i < this.Ads.Count; i++)
                {
                    if (this.Ads[i].type == AdType.ResponsiveSearch && this.Ads[i].status == AdStatus.Enabled)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Counts the ads that can serve.</summary>
        /// <returns>The number of enabled ads.</returns>
        public int EnabledAdCount()
        {
            int count = 0;
            for (int i = 0; i < this.Ads.Count; i++)
            {
                if (this.Ads[i].status == AdStatus.Enabled)
                {
                    count++;
                }
            }
            return count;
        }
    }

    /// <summary>One campaign with its location targeting and ad groups.</summary>
    public sealed class CampaignData
    {
        /// <summary>Creates a campaign.</summary>
        /// <param name="Id">The campaign id from the export. Not null or blank.</param>
        /// <param name="Name">The campaign name. Not null or blank.</param>
        /// <param name="geoSetting">How the campaign targets locations. <see cref="GeoSetting.Unknown"/> is rejected.</param>
        /// <param name="GeoTargets">The location targets. Not null.</param>
        /// <param name="AdGroups">The ad groups. Not null.</param>
        /// <param name="status">The served state. <see cref="CampaignStatus.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">A string is null or blank, or the setting or the status is Unknown.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public CampaignData(
            string Id,
            string Name,
            GeoSetting geoSetting,
            IReadOnlyList<GeoTarget> GeoTargets,
            IReadOnlyList<AdGroupData> AdGroups,
            CampaignStatus status)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("A campaign needs an id.", nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A campaign needs a name.", nameof(Name));
            }
            if (geoSetting == GeoSetting.Unknown)
            {
                throw new ArgumentException("A campaign needs a location setting.", nameof(geoSetting));
            }
            if (status == CampaignStatus.Unknown)
            {
                throw new ArgumentException("A campaign needs a status.", nameof(status));
            }
            if (GeoTargets == null)
            {
                throw new ArgumentNullException(nameof(GeoTargets));
            }
            if (AdGroups == null)
            {
                throw new ArgumentNullException(nameof(AdGroups));
            }

            this.Id = Id;
            this.Name = Name;
            this.geoSetting = geoSetting;
            this.GeoTargets = GeoTargets;
            this.AdGroups = AdGroups;
            this.status = status;
        }

        /// <summary>The campaign id from the export.</summary>
        public string Id { get; }

        /// <summary>The campaign name.</summary>
        public string Name { get; }

        /// <summary>How the campaign targets locations.</summary>
        public GeoSetting geoSetting { get; }

        /// <summary>The location targets.</summary>
        public IReadOnlyList<GeoTarget> GeoTargets { get; }

        /// <summary>The ad groups.</summary>
        public IReadOnlyList<AdGroupData> AdGroups { get; }

        /// <summary>The served state.</summary>
        public CampaignStatus status { get; }
    }

    /// <summary>
    /// One sitelink asset, at account level or in one campaign. Two assets are the same when their text and their final
    /// URL match after the text is trimmed and lowercased and the URL is trimmed.
    /// </summary>
    public sealed class SitelinkAsset
    {
        /// <summary>Creates a sitelink asset.</summary>
        /// <param name="Text">The asset text, for example <c>Donate today</c>. Not null or blank.</param>
        /// <param name="FinalUrl">The landing page, starting with <c>http://</c> or <c>https://</c>. Not null or blank.</param>
        /// <param name="status">The served state. <see cref="AssetStatus.Unknown"/> is rejected.</param>
        /// <param name="campaignName">The campaign the asset belongs to, or null for an account level asset.</param>
        /// <exception cref="ArgumentException">A string is null or blank, the URL is not http, or the status is Unknown.</exception>
        public SitelinkAsset(string Text, string FinalUrl, AssetStatus status, string? campaignName)
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("A sitelink asset needs text.", nameof(Text));
            }
            if (string.IsNullOrWhiteSpace(FinalUrl))
            {
                throw new ArgumentException("A sitelink asset needs a final URL.", nameof(FinalUrl));
            }
            if (!FinalUrl.StartsWith("https://", StringComparison.Ordinal)
                && !FinalUrl.StartsWith("http://", StringComparison.Ordinal))
            {
                throw new ArgumentException("A sitelink final URL starts with http:// or https://.", nameof(FinalUrl));
            }
            if (status == AssetStatus.Unknown)
            {
                throw new ArgumentException("A sitelink asset needs a status.", nameof(status));
            }

            this.Text = Text;
            this.FinalUrl = FinalUrl;
            this.status = status;
            this.campaignName = string.IsNullOrWhiteSpace(campaignName) ? null : campaignName;
        }

        /// <summary>The asset text.</summary>
        public string Text { get; }

        /// <summary>The landing page.</summary>
        public string FinalUrl { get; }

        /// <summary>The served state.</summary>
        public AssetStatus status { get; }

        /// <summary>The campaign the asset belongs to, or null for an account level asset.</summary>
        public string? campaignName { get; }
    }

    /// <summary>One month of account performance.</summary>
    public sealed class MonthlyPerformance
    {
        /// <summary>Creates a month.</summary>
        /// <param name="Month">The first day of the month.</param>
        /// <param name="impressions">The impressions of the month. Not negative.</param>
        /// <param name="clicks">The clicks of the month. Not negative and not above the impressions.</param>
        /// <param name="conversions">The conversions of the month. Not negative.</param>
        /// <exception cref="ArgumentException">The month is default, or a count is negative or above its cap.</exception>
        public MonthlyPerformance(DateOnly Month, long impressions, long clicks, long conversions)
        {
            if (Month == default)
            {
                throw new ArgumentException("A month row needs a month.", nameof(Month));
            }
            if (impressions < 0)
            {
                throw new ArgumentException("Impressions are not negative.", nameof(impressions));
            }
            if (clicks < 0)
            {
                throw new ArgumentException("Clicks are not negative.", nameof(clicks));
            }
            if (clicks > impressions)
            {
                throw new ArgumentException("Clicks cannot exceed impressions.", nameof(clicks));
            }
            if (conversions < 0)
            {
                throw new ArgumentException("Conversions are not negative.", nameof(conversions));
            }

            this.Month = Month;
            this.impressions = impressions;
            this.clicks = clicks;
            this.conversions = conversions;
        }

        /// <summary>The first day of the month.</summary>
        public DateOnly Month { get; }

        /// <summary>The impressions of the month.</summary>
        public long impressions { get; }

        /// <summary>The clicks of the month.</summary>
        public long clicks { get; }

        /// <summary>The conversions of the month.</summary>
        public long conversions { get; }

        /// <summary>The account click-through rate of the month, in percent.</summary>
        public decimal ClickThroughRatePercent
        {
            get
            {
                if (this.impressions == 0)
                {
                    return 0m;
                }
                return (decimal)this.clicks * 100m / (decimal)this.impressions;
            }
        }
    }

    /// <summary>Whether the account tracks conversions and in which category it records them.</summary>
    public sealed class ConversionTracking
    {
        /// <summary>Creates a conversion tracking record.</summary>
        /// <param name="trackingEnabled">True when the account has conversion tracking.</param>
        /// <param name="metricCategory">The conversion category. <see cref="ConversionCategory.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">The category is Unknown.</exception>
        public ConversionTracking(bool trackingEnabled, ConversionCategory metricCategory)
        {
            if (metricCategory == ConversionCategory.Unknown)
            {
                throw new ArgumentException("A conversion record needs a category.", nameof(metricCategory));
            }

            this.trackingEnabled = trackingEnabled;
            this.metricCategory = metricCategory;
        }

        /// <summary>True when the account has conversion tracking.</summary>
        public bool trackingEnabled { get; }

        /// <summary>The conversion category.</summary>
        public ConversionCategory metricCategory { get; }
    }

    /// <summary>
    /// The exported account at one point in time: its campaigns with ad groups, ads and keywords, the monthly account
    /// performance, the sitelink assets and the conversion tracking setup. The rules read only this.
    /// </summary>
    public sealed class AccountSnapshot
    {
        /// <summary>Creates a snapshot.</summary>
        /// <param name="Campaigns">The campaigns, in export order. Not null and not empty.</param>
        /// <param name="Months">The monthly performance, oldest first. Not null.</param>
        /// <param name="Sitelinks">The sitelink assets, account level and campaign level. Not null.</param>
        /// <param name="Conversion">The conversion tracking setup. Not null.</param>
        /// <exception cref="ArgumentException">The campaign list is empty.</exception>
        /// <exception cref="ArgumentNullException">A list or the conversion record is null.</exception>
        public AccountSnapshot(
            IReadOnlyList<CampaignData> Campaigns,
            IReadOnlyList<MonthlyPerformance> Months,
            IReadOnlyList<SitelinkAsset> Sitelinks,
            ConversionTracking Conversion)
        {
            if (Campaigns == null)
            {
                throw new ArgumentNullException(nameof(Campaigns));
            }
            if (Campaigns.Count == 0)
            {
                throw new ArgumentException("A snapshot needs at least one campaign.", nameof(Campaigns));
            }
            if (Months == null)
            {
                throw new ArgumentNullException(nameof(Months));
            }
            if (Sitelinks == null)
            {
                throw new ArgumentNullException(nameof(Sitelinks));
            }
            if (Conversion == null)
            {
                throw new ArgumentNullException(nameof(Conversion));
            }

            this.Campaigns = Campaigns;
            this.Months = Months;
            this.Sitelinks = Sitelinks;
            this.Conversion = Conversion;
        }

        /// <summary>The campaigns, in export order.</summary>
        public IReadOnlyList<CampaignData> Campaigns { get; }

        /// <summary>The monthly performance, oldest first.</summary>
        public IReadOnlyList<MonthlyPerformance> Months { get; }

        /// <summary>The sitelink assets, account level and campaign level.</summary>
        public IReadOnlyList<SitelinkAsset> Sitelinks { get; }

        /// <summary>The conversion tracking setup.</summary>
        public ConversionTracking Conversion { get; }
    }
}
