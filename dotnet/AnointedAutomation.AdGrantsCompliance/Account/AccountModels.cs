// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>One CSV report a person downloads from Google Ads.</summary>
    public enum ReportType
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The campaign report.</summary>
        Campaign = 1,

        /// <summary>The ad group report.</summary>
        AdGroup = 2,

        /// <summary>The ad report.</summary>
        Ad = 3,

        /// <summary>The keyword report, which carries the Quality Score.</summary>
        Keyword = 4,

        /// <summary>The sitelink asset report.</summary>
        SitelinkAsset = 5,

        /// <summary>The conversion action report.</summary>
        Conversion = 6,

        /// <summary>The monthly account performance report, which may hold one row per campaign per month.</summary>
        MonthlyAccountStats = 7,

        /// <summary>The campaign location report.</summary>
        Location = 8
    }

    /// <summary>The served state of a campaign, an ad group or a keyword, as the export names it.</summary>
    public enum EntityStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The entity can serve.</summary>
        Enabled = 1,

        /// <summary>The entity is paused.</summary>
        Paused = 2,

        /// <summary>The entity is removed.</summary>
        Removed = 3
    }

    /// <summary>The campaign type, as the export names it.</summary>
    public enum CampaignType
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>A Search campaign.</summary>
        Search = 1,

        /// <summary>A Smart campaign.</summary>
        Smart = 2,

        /// <summary>A Display campaign.</summary>
        Display = 3,

        /// <summary>A Performance Max campaign.</summary>
        PerformanceMax = 4,

        /// <summary>A Video campaign.</summary>
        Video = 5,

        /// <summary>A Shopping campaign.</summary>
        Shopping = 6,

        /// <summary>A Demand Gen campaign.</summary>
        DemandGen = 7,

        /// <summary>An App campaign.</summary>
        App = 8
    }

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
        /// <param name="specificity">How specific the target is. <see cref="GeoSpecificity.Unknown"/> means the export does not say.</param>
        /// <param name="excluded">True when the campaign excludes the location instead of targeting it.</param>
        /// <exception cref="ArgumentException">The name is null or blank.</exception>
        public GeoTarget(string Name, GeoSpecificity specificity, bool excluded = false)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A location target needs a name.", nameof(Name));
            }

            this.Name = Name;
            this.specificity = specificity;
            this.excluded = excluded;
        }

        /// <summary>True when the campaign excludes the location instead of targeting it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool excluded { get; }

        /// <summary>The target as the export names it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>How specific the target is, or <see cref="GeoSpecificity.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public GeoSpecificity specificity { get; }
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
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>The served state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public AdStatus status { get; }

        /// <summary>The kind of ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public AdType type { get; }
    }

    /// <summary>One keyword of an ad group, with the Quality Score the export reports and how it matches.</summary>
    public sealed class KeywordData
    {
        /// <summary>Creates a keyword.</summary>
        /// <param name="Text">The keyword text. Not null or blank.</param>
        /// <param name="qualityScore">The Quality Score from 1 to 10, or 0 when the export has none. Above 10 is rejected.</param>
        /// <param name="impressions">The impressions of the keyword, or null when the export has none.</param>
        /// <param name="clicks">The clicks of the keyword, or null when the export has none.</param>
        /// <param name="MatchType">The match type as the export names it, or null when the export does not say.</param>
        /// <param name="status">The served state. A keyword the export reports as enabled is the default.</param>
        /// <exception cref="ArgumentException">The text is null or blank, or the score is outside 0 to 10.</exception>
        public KeywordData(
            string Text,
            int qualityScore,
            long? impressions,
            long? clicks,
            string? MatchType = null,
            EntityStatus status = EntityStatus.Enabled)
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
            this.impressions = impressions;
            this.clicks = clicks;
            this.MatchType = string.IsNullOrWhiteSpace(MatchType) ? null : MatchType.Trim();
            this.status = status;
        }

        /// <summary>The clicks of the keyword, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long? clicks { get; }

        /// <summary>The keyword click-through rate as a ratio, or null when the export gives no impressions or no clicks.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public decimal? ClickThroughRate
        {
            get
            {
                if (this.impressions == null || this.clicks == null || this.impressions == 0)
                {
                    return null;
                }

                return (decimal)this.clicks.Value / (decimal)this.impressions.Value;
            }
        }

        /// <summary>The impressions of the keyword, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? impressions { get; }

        /// <summary>True when the export reports the keyword as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>True when the match type names a negative keyword, which serves no ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public bool IsNegativeMatchType
        {
            get
            {
                if (this.MatchType == null)
                {
                    return false;
                }

                return this.MatchType.IndexOf("Negative", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        /// <summary>The match type as the export names it, or null when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? MatchType { get; }

        /// <summary>The Quality Score from 1 to 10, or 0 when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int qualityScore { get; }

        /// <summary>The served state. The constructor defaults to <see cref="EntityStatus.Enabled"/>, and the importer sets Enabled, Paused or Removed from the status cell.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public EntityStatus status { get; }

        /// <summary>The keyword text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Text { get; }
    }

    /// <summary>One ad group with its ads and keywords.</summary>
    public sealed class AdGroupData
    {
        /// <summary>Creates an ad group.</summary>
        /// <param name="Id">The ad group id from the export. Not null or blank.</param>
        /// <param name="Name">The ad group name. Not null or blank.</param>
        /// <param name="Ads">The ads of the ad group. Not null.</param>
        /// <param name="Keywords">The keywords of the ad group. Not null.</param>
        /// <param name="status">The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</param>
        /// <exception cref="ArgumentException">A string is null or blank.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public AdGroupData(
            string Id,
            string Name,
            IReadOnlyList<AdData> Ads,
            IReadOnlyList<KeywordData> Keywords,
            EntityStatus status = EntityStatus.Unknown)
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
            this.status = status;
        }

        /// <summary>The ads of the ad group.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<AdData> Ads { get; }

        /// <summary>True when the ad group holds an enabled responsive search ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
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

        /// <summary>The ad group id from the export.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Id { get; }

        /// <summary>True when the export reports the ad group as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>The keywords of the ad group.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<KeywordData> Keywords { get; }

        /// <summary>The ad group name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Name { get; }

        /// <summary>The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public EntityStatus status { get; }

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
        /// <param name="geoSetting">How the campaign targets locations. <see cref="GeoSetting.Unknown"/> means the export does not say.</param>
        /// <param name="GeoTargets">The location targets. Not null.</param>
        /// <param name="AdGroups">The ad groups. Not null.</param>
        /// <param name="status">The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</param>
        /// <param name="type">The campaign type, or <see cref="CampaignType.Unknown"/> when the export does not say.</param>
        /// <exception cref="ArgumentException">A string is null or blank.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public CampaignData(
            string Id,
            string Name,
            GeoSetting geoSetting,
            IReadOnlyList<GeoTarget> GeoTargets,
            IReadOnlyList<AdGroupData> AdGroups,
            EntityStatus status,
            CampaignType type)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("A campaign needs an id.", nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A campaign needs a name.", nameof(Name));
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
            this.type = type;
        }

        /// <summary>The ad groups.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<AdGroupData> AdGroups { get; }

        /// <summary>How the campaign targets locations.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public GeoSetting geoSetting { get; }

        /// <summary>The location targets.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<GeoTarget> GeoTargets { get; }

        /// <summary>The campaign id from the export.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Id { get; }

        /// <summary>True when the export reports the campaign as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>The campaign name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Name { get; }

        /// <summary>The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public EntityStatus status { get; }

        /// <summary>The campaign type, or <see cref="CampaignType.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public CampaignType type { get; }
    }

    /// <summary>
    /// One sitelink asset, at account level or in one campaign. Two assets are the same when their text and their final
    /// URL match after the text is trimmed and lowercased and the URL is trimmed.
    /// </summary>
    public sealed class SitelinkAsset
    {
        /// <summary>Creates a sitelink asset.</summary>
        /// <param name="Text">The asset text, for example <c>Donate today</c>. Not null or blank.</param>
        /// <param name="FinalUrl">The landing page as an absolute web address. Not null or blank.</param>
        /// <param name="status">The served state. <see cref="EntityStatus.Unknown"/> is rejected.</param>
        /// <param name="campaignName">The campaign the asset belongs to, or null for an account level asset.</param>
        /// <exception cref="ArgumentException">A string is null or blank, the URL is not an absolute web address, or the status is Unknown.</exception>
        public SitelinkAsset(string Text, string FinalUrl, EntityStatus status, string? campaignName)
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("A sitelink asset needs text.", nameof(Text));
            }
            if (string.IsNullOrWhiteSpace(FinalUrl))
            {
                throw new ArgumentException("A sitelink asset needs a final URL.", nameof(FinalUrl));
            }
            if (!IsWebAddress(FinalUrl))
            {
                throw new ArgumentException("A sitelink final URL is an absolute web address.", nameof(FinalUrl));
            }
            if (status == EntityStatus.Unknown)
            {
                throw new ArgumentException("A sitelink asset needs a status.", nameof(status));
            }

            this.Text = Text;
            this.FinalUrl = FinalUrl;
            this.status = status;
            this.campaignName = string.IsNullOrWhiteSpace(campaignName) ? null : campaignName;
        }

        /// <summary>The campaign the asset belongs to, or null for an account level asset.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? campaignName { get; }

        /// <summary>The landing page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FinalUrl { get; }

        /// <summary>The served state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public EntityStatus status { get; }

        /// <summary>The asset text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Text { get; }

        /// <summary>Tells whether a text is an absolute web address with the http or https scheme.</summary>
        /// <param name="text">The URL text.</param>
        /// <returns>True when the text parses as an absolute web address.</returns>
        internal static bool IsWebAddress(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            Uri? uri;
            if (!Uri.TryCreate(text, UriKind.Absolute, out uri) || uri == null)
            {
                return false;
            }

            return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>One month of account performance.</summary>
    public sealed class MonthlyPerformance
    {
        /// <summary>Creates a month.</summary>
        /// <param name="Month">The first day of the month.</param>
        /// <param name="impressions">The impressions of the month, or null when the export has none. Not negative.</param>
        /// <param name="clicks">The clicks of the month, or null when the export has none. Not negative and not above the impressions.</param>
        /// <param name="conversions">The conversions of the month, or null when the export has none. Not negative.</param>
        /// <exception cref="ArgumentException">The month is default, or a count is negative or above its cap.</exception>
        public MonthlyPerformance(DateOnly Month, long? impressions, long? clicks, decimal? conversions)
        {
            if (Month == default)
            {
                throw new ArgumentException("A month row needs a month.", nameof(Month));
            }
            ValidateClicks(impressions, clicks);
            if (conversions.HasValue && conversions.Value < 0)
            {
                throw new ArgumentException("Conversions are not negative.", nameof(conversions));
            }

            this.Month = Month;
            this.impressions = impressions;
            this.clicks = clicks;
            this.conversions = conversions;
        }

        /// <summary>The clicks of the month, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? clicks { get; }

        /// <summary>
        /// The account click-through rate of the month, in percent, or null when the export has no impressions or no
        /// clicks. A month with zero impressions has a rate of zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public decimal? ClickThroughRatePercent
        {
            get
            {
                if (!this.impressions.HasValue || !this.clicks.HasValue)
                {
                    return null;
                }
                if (this.impressions.Value == 0)
                {
                    return 0m;
                }
                return (decimal)this.clicks.Value * 100m / (decimal)this.impressions.Value;
            }
        }

        /// <summary>The conversions of the month, or null when the export has none. Fractional, because attribution gives part of a conversion.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public decimal? conversions { get; }

        /// <summary>The impressions of the month, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long? impressions { get; }

        /// <summary>The first day of the month.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public DateOnly Month { get; }

        private static void ValidateClicks(long? impressions, long? clicks)
        {
            if (impressions.HasValue && impressions.Value < 0)
            {
                throw new ArgumentException("Impressions are not negative.", nameof(impressions));
            }
            if (clicks.HasValue && clicks.Value < 0)
            {
                throw new ArgumentException("Clicks are not negative.", nameof(clicks));
            }
            if (impressions.HasValue && clicks.HasValue && clicks.Value > impressions.Value)
            {
                throw new ArgumentException("Clicks cannot exceed impressions.", nameof(clicks));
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

        /// <summary>The conversion category.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ConversionCategory metricCategory { get; }

        /// <summary>True when the account has conversion tracking.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool trackingEnabled { get; }
    }

    /// <summary>
    /// One conversion action: the name and type the export shows, the category it is filed in and whether the account
    /// counts it in Conversions. A page view, a visit or the time on site does not qualify for the program, so how an
    /// action is named and filed decides whether it passes.
    /// </summary>
    public sealed class ConversionAction
    {
        /// <summary>Creates a conversion action.</summary>
        /// <param name="Name">The action name as the export shows it. Not null or blank.</param>
        /// <param name="Type">The action type as the export names it, or null when the export does not say.</param>
        /// <param name="Category">The category the export names, for example Other or Purchase. Not null or blank.</param>
        /// <param name="status">The served state. The constructor defaults to Enabled because an export that lists an action reports it as enabled.</param>
        /// <param name="includeInConversions">True when the account counts the action in Conversions. A new action is counted, so that is the default.</param>
        /// <exception cref="ArgumentException">The name or the category is null or blank.</exception>
        public ConversionAction(
            string Name,
            string? Type,
            string Category,
            EntityStatus status = EntityStatus.Enabled,
            bool includeInConversions = true)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A conversion action needs a name.", nameof(Name));
            }
            if (string.IsNullOrWhiteSpace(Category))
            {
                throw new ArgumentException("A conversion action needs a category.", nameof(Category));
            }

            this.Name = Name;
            this.Type = string.IsNullOrWhiteSpace(Type) ? null : Type.Trim();
            this.Category = Category.Trim();
            this.status = status;
            this.includeInConversions = includeInConversions;
        }

        /// <summary>The category the export names, for example Other or Purchase.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Category { get; }

        /// <summary>True when the account counts the action in Conversions.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool includeInConversions { get; }

        /// <summary>True when the export reports the action as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>True when the action is filed in the <c>Other</c> category, compared without case or spaces.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool IsInOtherCategory
        {
            get { return string.Equals(this.Category.Trim(), "Other", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>The action name as the export shows it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>The served state. The constructor defaults to <see cref="EntityStatus.Enabled"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public EntityStatus status { get; }

        /// <summary>The action type as the export names it, or null when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Type { get; }
    }

    /// <summary>
    /// The exported account at one point in time: its campaigns with ad groups, ads and keywords, the monthly account
    /// performance, the sitelink assets, the conversion tracking setup and the conversion actions. The rules read only
    /// this.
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
            : this(
                Campaigns,
                Months,
                Sitelinks,
                Conversion,
                null,
                new List<ReportType>().AsReadOnly())
        {
        }

        /// <summary>Creates a snapshot with the list of reports it was read from.</summary>
        /// <param name="Campaigns">The campaigns, in export order. Not null and not empty.</param>
        /// <param name="Months">The monthly performance, oldest first. Not null.</param>
        /// <param name="Sitelinks">The sitelink assets, account level and campaign level. Not null.</param>
        /// <param name="Conversion">The conversion tracking setup. Not null.</param>
        /// <param name="loadedReports">The reports the snapshot was read from, in enum order. Not null.</param>
        /// <exception cref="ArgumentException">The campaign list is empty.</exception>
        /// <exception cref="ArgumentNullException">A list or the conversion record is null.</exception>
        public AccountSnapshot(
            IReadOnlyList<CampaignData> Campaigns,
            IReadOnlyList<MonthlyPerformance> Months,
            IReadOnlyList<SitelinkAsset> Sitelinks,
            ConversionTracking Conversion,
            IReadOnlyList<ReportType> loadedReports)
            : this(
                Campaigns,
                Months,
                Sitelinks,
                Conversion,
                null,
                loadedReports)
        {
        }

        /// <summary>Creates a snapshot with the conversion actions the export lists.</summary>
        /// <param name="Campaigns">The campaigns, in export order. Not null and not empty.</param>
        /// <param name="Months">The monthly performance, oldest first. Not null.</param>
        /// <param name="Sitelinks">The sitelink assets, account level and campaign level. Not null.</param>
        /// <param name="Conversion">The conversion tracking setup. Not null.</param>
        /// <param name="ConversionActions">The conversion actions, or null when the snapshot has no conversion action report.</param>
        /// <exception cref="ArgumentException">The campaign list is empty.</exception>
        /// <exception cref="ArgumentNullException">A list or the conversion record is null.</exception>
        public AccountSnapshot(
            IReadOnlyList<CampaignData> Campaigns,
            IReadOnlyList<MonthlyPerformance> Months,
            IReadOnlyList<SitelinkAsset> Sitelinks,
            ConversionTracking Conversion,
            IReadOnlyList<ConversionAction>? ConversionActions)
            : this(
                Campaigns,
                Months,
                Sitelinks,
                Conversion,
                ConversionActions,
                new List<ReportType>().AsReadOnly())
        {
        }

        /// <summary>Creates a snapshot with the conversion actions and the list of reports it was read from.</summary>
        /// <param name="Campaigns">The campaigns, in export order. Not null and not empty.</param>
        /// <param name="Months">The monthly performance, oldest first. Not null.</param>
        /// <param name="Sitelinks">The sitelink assets, account level and campaign level. Not null.</param>
        /// <param name="Conversion">The conversion tracking setup. Not null.</param>
        /// <param name="ConversionActions">The conversion actions, or null when the snapshot has no conversion action report.</param>
        /// <param name="loadedReports">The reports the snapshot was read from, in enum order. Not null.</param>
        /// <exception cref="ArgumentException">The campaign list is empty.</exception>
        /// <exception cref="ArgumentNullException">A list or the conversion record is null.</exception>
        public AccountSnapshot(
            IReadOnlyList<CampaignData> Campaigns,
            IReadOnlyList<MonthlyPerformance> Months,
            IReadOnlyList<SitelinkAsset> Sitelinks,
            ConversionTracking Conversion,
            IReadOnlyList<ConversionAction>? ConversionActions,
            IReadOnlyList<ReportType> loadedReports)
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
            if (loadedReports == null)
            {
                throw new ArgumentNullException(nameof(loadedReports));
            }

            this.Campaigns = Campaigns;
            this.Months = Months;
            this.Sitelinks = Sitelinks;
            this.Conversion = Conversion;
            this.ConversionActions = ConversionActions;
            this.loadedReports = loadedReports;
        }

        /// <summary>The campaigns, in export order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<CampaignData> Campaigns { get; }

        /// <summary>The conversion tracking setup.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ConversionTracking Conversion { get; }

        /// <summary>
        /// The conversion actions the export lists, or null when the snapshot was built without the conversion action
        /// report. An empty list means the export listed none.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<ConversionAction>? ConversionActions { get; }

        /// <summary>The reports the snapshot was read from, in enum order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<ReportType> loadedReports { get; }

        /// <summary>The monthly performance, oldest first.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<MonthlyPerformance> Months { get; }

        /// <summary>The number of account and campaign sitelink assets, derived from <see cref="Sitelinks"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int sitelinkAssets { get { return this.Sitelinks.Count; } }

        /// <summary>The sitelink assets, account level and campaign level.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<SitelinkAsset> Sitelinks { get; }
    }
}
