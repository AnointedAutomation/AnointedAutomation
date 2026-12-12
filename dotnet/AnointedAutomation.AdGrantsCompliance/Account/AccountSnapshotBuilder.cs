// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Builds an <see cref="AccountSnapshot"/> from the CSV files a person downloads from Google Ads. Add the exports
    /// in dependency order: campaigns, then ad groups, then ads and keywords, then locations, sitelinks and performance.
    /// A row that names a campaign or ad group the earlier export did not include is an
    /// <see cref="AdGrantsFormatException"/>; nothing is guessed.
    /// </summary>
    public sealed class AccountSnapshotBuilder
    {
        private readonly List<CampaignDraft> _campaigns = new List<CampaignDraft>();
        private readonly Dictionary<string, CampaignDraft> _campaignsById = new Dictionary<string, CampaignDraft>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdGroupDraft> _adGroupsById = new Dictionary<string, AdGroupDraft>(StringComparer.Ordinal);
        private readonly HashSet<string> _adIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<MonthlyPerformance> _months = new List<MonthlyPerformance>();
        private readonly HashSet<DateOnly> _monthKeys = new HashSet<DateOnly>();
        private readonly HashSet<string> _campaignNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<SitelinkAsset> _sitelinks = new List<SitelinkAsset>();

        /// <summary>Reads the campaign export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Campaign</c> and <c>Status</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">The export is malformed, or an id, name or status is missing or invalid.</exception>
        public AccountSnapshotBuilder AddCampaignsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "campaigns");
            Dictionary<string, int> columns = Header(rows[0], "campaigns", "Campaign ID", "Campaign", "Status");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string id = Required(row, columns, "Campaign ID", "campaigns");
                string name = Required(row, columns, "Campaign", "campaigns");
                CampaignStatus status = ParseCampaignStatus(Required(row, columns, "Status", "campaigns"), row.line);
                if (_campaignsById.ContainsKey(id))
                {
                    throw new AdGrantsFormatException("The campaign id '" + id + "' appears twice.", "campaigns", row.line);
                }

                CampaignDraft draft = new CampaignDraft(id, name, status);
                _campaigns.Add(draft);
                _campaignsById.Add(id, draft);
                _campaignNames.Add(name);
            }

            return this;
        }

        /// <summary>Reads the ad group export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Ad group ID</c> and <c>Ad group</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown campaign, an id repeats, or a value is missing.</exception>
        public AccountSnapshotBuilder AddAdGroupsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "ad-groups");
            Dictionary<string, int> columns = Header(rows[0], "ad-groups", "Campaign ID", "Ad group ID", "Ad group");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, "Campaign ID", "ad-groups");
                string id = Required(row, columns, "Ad group ID", "ad-groups");
                string name = Required(row, columns, "Ad group", "ad-groups");
                CampaignDraft campaign = Campaign(campaignId, row.line, "ad-groups");
                if (_adGroupsById.ContainsKey(id))
                {
                    throw new AdGrantsFormatException("The ad group id '" + id + "' appears twice.", "ad-groups", row.line);
                }

                AdGroupDraft draft = new AdGroupDraft(id, name, campaign);
                campaign.AdGroups.Add(draft);
                _adGroupsById.Add(id, draft);
            }

            return this;
        }

        /// <summary>Reads the ad export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Ad group ID</c>, <c>Ad ID</c>, <c>Ad type</c> and <c>Ad status</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown ad group, an id repeats, or a value is not recognized.</exception>
        public AccountSnapshotBuilder AddAdsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "ads");
            Dictionary<string, int> columns = Header(rows[0], "ads", "Campaign ID", "Ad group ID", "Ad ID", "Ad type", "Ad status");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, "Campaign ID", "ads");
                string adGroupId = Required(row, columns, "Ad group ID", "ads");
                string id = Required(row, columns, "Ad ID", "ads");
                AdType type = ParseAdType(Required(row, columns, "Ad type", "ads"), row.line);
                AdStatus status = ParseAdStatus(Required(row, columns, "Ad status", "ads"), row.line);
                AdGroupDraft adGroup = AdGroup(adGroupId, campaignId, row.line, "ads");
                if (!_adIds.Add(id))
                {
                    throw new AdGrantsFormatException("The ad id '" + id + "' appears twice.", "ads", row.line);
                }

                adGroup.Ads.Add(new AdData(id, type, status));
            }

            return this;
        }

        /// <summary>Reads the keyword export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Ad group ID</c>, <c>Keyword</c> and <c>Quality Score</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown ad group, or a value is missing or invalid.</exception>
        public AccountSnapshotBuilder AddKeywordsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "keywords");
            Dictionary<string, int> columns = Header(rows[0], "keywords", "Campaign ID", "Ad group ID", "Keyword", "Quality Score");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, "Campaign ID", "keywords");
                string adGroupId = Required(row, columns, "Ad group ID", "keywords");
                string text = Required(row, columns, "Keyword", "keywords");
                string scoreText = Required(row, columns, "Quality Score", "keywords");
                int score = ParseQualityScore(scoreText, row.line);
                AdGroupDraft adGroup = AdGroup(adGroupId, campaignId, row.line, "keywords");
                adGroup.Keywords.Add(new KeywordData(text, score));
            }

            return this;
        }

        /// <summary>Reads the sitelink asset export.</summary>
        /// <param name="csv">
        /// Columns <c>Asset</c>, <c>Final URL</c> and <c>Status</c>, one row per sitelink asset, and an optional
        /// <c>Campaign</c> that names the campaign of a campaign level asset. Not null.
        /// </param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A value is missing or invalid, or the campaign is not in the campaigns export.</exception>
        public AccountSnapshotBuilder AddSitelinksCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "sitelinks");
            Dictionary<string, int> columns = Header(rows[0], "sitelinks", "Asset", "Final URL", "Status");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string text = Required(row, columns, "Asset", "sitelinks");
                string url = Required(row, columns, "Final URL", "sitelinks");
                AssetStatus status = ParseAssetStatus(Required(row, columns, "Status", "sitelinks"), row.line);
                string? campaign = Optional(row, columns, "Campaign");
                if (campaign != null && !_campaignNames.Contains(campaign))
                {
                    throw new AdGrantsFormatException(
                        "The campaign '" + campaign + "' is not in the campaigns export.",
                        "sitelinks",
                        row.line);
                }

                _sitelinks.Add(new SitelinkAsset(text, url, status, campaign));
            }

            return this;
        }

        /// <summary>Reads the campaign location export.</summary>
        /// <param name="csv">
        /// Columns <c>Campaign ID</c>, <c>Location setting</c>, <c>Location</c>, <c>Location type</c> and
        /// <c>Excluded</c>, one row per target or exclusion. Not null.
        /// </param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown campaign, or a value is not recognized.</exception>
        public AccountSnapshotBuilder AddLocationsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "locations");
            Dictionary<string, int> columns = Header(
                rows[0],
                "locations",
                "Campaign ID",
                "Location setting",
                "Location",
                "Location type",
                "Excluded");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, "Campaign ID", "locations");
                string settingText = Required(row, columns, "Location setting", "locations");
                string location = Required(row, columns, "Location", "locations");
                string typeText = Required(row, columns, "Location type", "locations");
                bool excluded = ParseExcluded(Required(row, columns, "Excluded", "locations"), row.line);
                CampaignDraft campaign = Campaign(campaignId, row.line, "locations");
                GeoSetting setting = ParseGeoSetting(settingText, row.line);
                GeoSpecificity specificity = ParseGeoSpecificity(typeText, row.line);

                if (!campaign.HasSetting)
                {
                    campaign.Setting = setting;
                    campaign.HasSetting = true;
                }
                else if (campaign.Setting != setting)
                {
                    throw new AdGrantsFormatException(
                        "Campaign '" + campaignId + "' has more than one location setting.",
                        "locations",
                        row.line);
                }

                campaign.GeoTargets.Add(new GeoTarget(location, specificity, excluded));
            }

            return this;
        }

        /// <summary>Reads the monthly account performance export.</summary>
        /// <param name="csv">
        /// Columns <c>Month</c>, <c>Impressions</c>, <c>Clicks</c>, <c>Conversions</c>, <c>Conversion tracking</c> and
        /// <c>Conversion category</c>. Not null.
        /// </param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A month repeats, or a value is missing or invalid.</exception>
        public AccountSnapshotBuilder AddPerformanceCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, "performance");
            Dictionary<string, int> columns = Header(
                rows[0],
                "performance",
                "Month",
                "Impressions",
                "Clicks",
                "Conversions",
                "Conversion tracking",
                "Conversion category");
            ConversionTracking? conversion = null;
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                DateOnly month = ParseMonth(Required(row, columns, "Month", "performance"), row.line);
                long impressions = ParseCount(Required(row, columns, "Impressions", "performance"), "Impressions", row.line);
                long clicks = ParseCount(Required(row, columns, "Clicks", "performance"), "Clicks", row.line);
                long conversions = ParseCount(Required(row, columns, "Conversions", "performance"), "Conversions", row.line);
                bool tracking = ParseTracking(Required(row, columns, "Conversion tracking", "performance"), row.line);
                ConversionCategory category = ParseConversionCategory(
                    Required(row, columns, "Conversion category", "performance"),
                    row.line);

                if (!_monthKeys.Add(month))
                {
                    throw new AdGrantsFormatException(
                        "The month '" + Required(row, columns, "Month", "performance") + "' appears twice.",
                        "performance",
                        row.line);
                }

                _months.Add(new MonthlyPerformance(month, impressions, clicks, conversions));
                if (conversion == null)
                {
                    conversion = new ConversionTracking(tracking, category);
                    this.Conversion = conversion;
                }
                else if (conversion.trackingEnabled != tracking || conversion.metricCategory != category)
                {
                    throw new AdGrantsFormatException(
                        "Every month row needs the same conversion tracking and category.",
                        "performance",
                        row.line);
                }
            }

            return this;
        }

        /// <summary>The conversion tracking setup read from the performance export, or null before it is read.</summary>
        public ConversionTracking? Conversion { get; private set; }

        /// <summary>Builds the snapshot.</summary>
        /// <returns>The snapshot, with the months oldest first.</returns>
        /// <exception cref="InvalidOperationException">
        /// No campaign, no month, or no location row was read, or a campaign has no location row.
        /// </exception>
        public AccountSnapshot Build()
        {
            if (_campaigns.Count == 0)
            {
                throw new InvalidOperationException("A snapshot needs at least one campaign; add the campaigns export.");
            }
            if (_months.Count == 0)
            {
                throw new InvalidOperationException("A snapshot needs at least one month; add the performance export.");
            }
            if (this.Conversion == null)
            {
                throw new InvalidOperationException("A snapshot needs conversion tracking; add the performance export.");
            }

            List<CampaignData> campaigns = new List<CampaignData>(_campaigns.Count);
            for (int i = 0; i < _campaigns.Count; i++)
            {
                CampaignDraft draft = _campaigns[i];
                if (!draft.HasSetting)
                {
                    throw new InvalidOperationException(
                        "Campaign '" + draft.Id + "' has no location row; add the locations export.");
                }

                List<AdGroupData> adGroups = new List<AdGroupData>(draft.AdGroups.Count);
                for (int j = 0; j < draft.AdGroups.Count; j++)
                {
                    AdGroupDraft adGroup = draft.AdGroups[j];
                    adGroups.Add(new AdGroupData(
                        adGroup.Id,
                        adGroup.Name,
                        adGroup.Ads.AsReadOnly(),
                        adGroup.Keywords.AsReadOnly()));
                }

                campaigns.Add(new CampaignData(
                    draft.Id,
                    draft.Name,
                    draft.Setting,
                    draft.GeoTargets.AsReadOnly(),
                    adGroups.AsReadOnly(),
                    draft.Status));
            }

            List<MonthlyPerformance> months = new List<MonthlyPerformance>(_months);
            months.Sort(CompareMonths);

            return new AccountSnapshot(campaigns.AsReadOnly(), months.AsReadOnly(), _sitelinks.AsReadOnly(), this.Conversion);
        }

        private static int CompareMonths(MonthlyPerformance left, MonthlyPerformance right)
        {
            return left.Month.CompareTo(right.Month);
        }

        private static Dictionary<string, int> Header(CsvRow header, string export, params string[] names)
        {
            Dictionary<string, int> columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < header.Fields.Count; i++)
            {
                string name = header.Fields[i].Trim();
                if (name.Length == 0)
                {
                    continue;
                }
                if (columns.ContainsKey(name))
                {
                    throw new AdGrantsFormatException(
                        "The column '" + name + "' appears twice.",
                        export,
                        header.line);
                }
                columns.Add(name, i);
            }

            for (int i = 0; i < names.Length; i++)
            {
                if (!columns.ContainsKey(names[i]))
                {
                    throw new AdGrantsFormatException(
                        "The column '" + names[i] + "' is missing.",
                        export,
                        header.line);
                }
            }

            return columns;
        }

        private static string Required(CsvRow row, Dictionary<string, int> columns, string column, string export)
        {
            int index = columns[column];
            if (index >= row.Fields.Count)
            {
                throw new AdGrantsFormatException("The column '" + column + "' has no value.", export, row.line);
            }

            string value = row.Fields[index].Trim();
            if (value.Length == 0)
            {
                throw new AdGrantsFormatException("The column '" + column + "' has no value.", export, row.line);
            }

            return value;
        }

        private CampaignDraft Campaign(string campaignId, int line, string export)
        {
            CampaignDraft? campaign;
            if (!_campaignsById.TryGetValue(campaignId, out campaign))
            {
                throw new AdGrantsFormatException(
                    "The campaign id '" + campaignId + "' is not in the campaigns export.",
                    export,
                    line);
            }

            return campaign;
        }

        private AdGroupDraft AdGroup(string adGroupId, string campaignId, int line, string export)
        {
            AdGroupDraft? adGroup;
            if (!_adGroupsById.TryGetValue(adGroupId, out adGroup))
            {
                throw new AdGrantsFormatException(
                    "The ad group id '" + adGroupId + "' is not in the ad-groups export.",
                    export,
                    line);
            }
            if (!string.Equals(adGroup.Campaign.Id, campaignId, StringComparison.Ordinal))
            {
                throw new AdGrantsFormatException(
                    "The ad group id '" + adGroupId + "' is in campaign '" + adGroup.Campaign.Id + "', not '" + campaignId + "'.",
                    export,
                    line);
            }

            return adGroup;
        }

        private static int ParseQualityScore(string text, int line)
        {
            if (string.Equals(text, "--", StringComparison.Ordinal) || string.Equals(text, "\u2014", StringComparison.Ordinal))
            {
                return 0;
            }

            int score;
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out score) || score < 1 || score > 10)
            {
                throw new AdGrantsFormatException(
                    "The Quality Score '" + text + "' is not a number from 1 to 10.",
                    "keywords",
                    line);
            }

            return score;
        }

        private static CampaignStatus ParseCampaignStatus(string text, int line)
        {
            if (string.Equals(text, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignStatus.Enabled;
            }
            if (string.Equals(text, "paused", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignStatus.Paused;
            }
            if (string.Equals(text, "removed", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignStatus.Removed;
            }

            throw new AdGrantsFormatException(
                "The campaign status '" + text + "' is not enabled, paused or removed.",
                "campaigns",
                line);
        }

        private static AssetStatus ParseAssetStatus(string text, int line)
        {
            if (string.Equals(text, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return AssetStatus.Enabled;
            }
            if (string.Equals(text, "paused", StringComparison.OrdinalIgnoreCase))
            {
                return AssetStatus.Paused;
            }
            if (string.Equals(text, "removed", StringComparison.OrdinalIgnoreCase))
            {
                return AssetStatus.Removed;
            }

            throw new AdGrantsFormatException(
                "The sitelink status '" + text + "' is not enabled, paused or removed.",
                "sitelinks",
                line);
        }

        private static bool ParseExcluded(string text, int line)
        {
            if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            throw new AdGrantsFormatException(
                "The Excluded value '" + text + "' is not true or false.",
                "locations",
                line);
        }

        private static string? Optional(CsvRow row, Dictionary<string, int> columns, string column)
        {
            int index;
            if (!columns.TryGetValue(column, out index))
            {
                return null;
            }
            if (index >= row.Fields.Count)
            {
                return null;
            }

            string value = row.Fields[index].Trim();
            if (value.Length == 0)
            {
                return null;
            }

            return value;
        }

        private static long ParseCount(string text, string column, int line)
        {
            string digits = text.Replace(",", string.Empty);
            long value;
            if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value))
            {
                throw new AdGrantsFormatException(
                    "The column '" + column + "' has the value '" + text + "', which is not a whole number.",
                    "performance",
                    line);
            }

            return value;
        }

        private static DateOnly ParseMonth(string text, int line)
        {
            DateTime value;
            if (DateTime.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return new DateOnly(value.Year, value.Month, 1);
            }
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return new DateOnly(value.Year, value.Month, 1);
            }

            throw new AdGrantsFormatException(
                "The month '" + text + "' is not yyyy-MM or yyyy-MM-dd.",
                "performance",
                line);
        }

        private static bool ParseTracking(string text, int line)
        {
            if (string.Equals(text, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(text, "disabled", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            throw new AdGrantsFormatException(
                "The conversion tracking '" + text + "' is not enabled or disabled.",
                "performance",
                line);
        }

        private static ConversionCategory ParseConversionCategory(string text, int line)
        {
            if (string.Equals(text, "other", StringComparison.OrdinalIgnoreCase))
            {
                return ConversionCategory.Other;
            }
            if (string.Equals(text, "none", StringComparison.OrdinalIgnoreCase))
            {
                return ConversionCategory.None;
            }

            throw new AdGrantsFormatException(
                "The conversion category '" + text + "' is not Other.",
                "performance",
                line);
        }

        private static GeoSetting ParseGeoSetting(string text, int line)
        {
            if (string.Equals(text, "presence", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSetting.Presence;
            }
            if (string.Equals(text, "presence or interest", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSetting.PresenceOrInterest;
            }

            throw new AdGrantsFormatException(
                "The location setting '" + text + "' is not presence or presence or interest.",
                "locations",
                line);
        }

        private static GeoSpecificity ParseGeoSpecificity(string text, int line)
        {
            if (string.Equals(text, "worldwide", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSpecificity.Worldwide;
            }
            if (string.Equals(text, "country", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSpecificity.Country;
            }
            if (string.Equals(text, "region", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "province", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "state", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSpecificity.Region;
            }
            if (string.Equals(text, "city", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "postal code", StringComparison.OrdinalIgnoreCase))
            {
                return GeoSpecificity.City;
            }

            throw new AdGrantsFormatException(
                "The location type '" + text + "' is not worldwide, country, region or city.",
                "locations",
                line);
        }

        private static AdType ParseAdType(string text, int line)
        {
            if (string.Equals(text, "text", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.Text;
            }
            if (string.Equals(text, "responsive search", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.ResponsiveSearch;
            }
            if (string.Equals(text, "responsive display", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.ResponsiveDisplay;
            }
            if (string.Equals(text, "other", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.Other;
            }

            throw new AdGrantsFormatException(
                "The ad type '" + text + "' is not text, responsive search, responsive display or other.",
                "ads",
                line);
        }

        private static AdStatus ParseAdStatus(string text, int line)
        {
            if (string.Equals(text, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Enabled;
            }
            if (string.Equals(text, "paused", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Paused;
            }
            if (string.Equals(text, "removed", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Removed;
            }

            throw new AdGrantsFormatException(
                "The ad status '" + text + "' is not enabled, paused or removed.",
                "ads",
                line);
        }

        private sealed class CampaignDraft
        {
            internal CampaignDraft(string id, string name, CampaignStatus status)
            {
                this.Id = id;
                this.Name = name;
                this.Status = status;
            }

            internal string Id { get; }

            internal string Name { get; }

            internal CampaignStatus Status { get; }

            internal bool HasSetting { get; set; }

            internal GeoSetting Setting { get; set; }

            internal List<GeoTarget> GeoTargets { get; } = new List<GeoTarget>();

            internal List<AdGroupDraft> AdGroups { get; } = new List<AdGroupDraft>();
        }

        private sealed class AdGroupDraft
        {
            internal AdGroupDraft(string id, string name, CampaignDraft campaign)
            {
                this.Id = id;
                this.Name = name;
                this.Campaign = campaign;
            }

            internal string Id { get; }

            internal string Name { get; }

            internal CampaignDraft Campaign { get; }

            internal List<AdData> Ads { get; } = new List<AdData>();

            internal List<KeywordData> Keywords { get; } = new List<KeywordData>();
        }
    }
}
