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
        private const string AdGroupIdColumn = "Ad group ID";

        private const string AdGroupsExport = "ad-groups";

        private const string CampaignIdColumn = "Campaign ID";

        private const string CampaignNameColumn = "Campaign";

        private const string CampaignsExport = "campaigns";

        private const string KeywordsExport = "keywords";

        private const string LocationsExport = "locations";

        private const string PerformanceExport = "performance";

        private const string SitelinksExport = "sitelinks";

        private readonly Dictionary<string, AdGroupDraft> _adGroupsById = new Dictionary<string, AdGroupDraft>(StringComparer.Ordinal);

        private readonly HashSet<string> _adIds = new HashSet<string>(StringComparer.Ordinal);

        private readonly List<CampaignDraft> _campaigns = new List<CampaignDraft>();

        private readonly Dictionary<string, CampaignDraft> _campaignsById = new Dictionary<string, CampaignDraft>(StringComparer.Ordinal);

        private readonly HashSet<DateOnly> _monthKeys = new HashSet<DateOnly>();

        private readonly List<MonthlyPerformance> _months = new List<MonthlyPerformance>();

        private readonly List<SitelinkAsset> _sitelinks = new List<SitelinkAsset>();

        /// <summary>The conversion tracking setup read from the performance export, or null before it is read.</summary>
        public ConversionTracking? Conversion { get; private set; }

        /// <summary>Reads the ad group export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Ad group ID</c> and <c>Ad group</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown campaign, an id repeats, or a value is missing.</exception>
        public AccountSnapshotBuilder AddAdGroupsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, AdGroupsExport);
            Dictionary<string, int> columns = Header(rows[0], AdGroupsExport, CampaignIdColumn, AdGroupIdColumn, "Ad group");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, CampaignIdColumn, AdGroupsExport);
                string id = Required(row, columns, AdGroupIdColumn, AdGroupsExport);
                string name = Required(row, columns, "Ad group", AdGroupsExport);
                CampaignDraft campaign = Campaign(campaignId, row.line, AdGroupsExport);
                if (_adGroupsById.ContainsKey(id))
                {
                    throw new AdGrantsFormatException(DuplicateMessage("ad group id", id), AdGroupsExport, row.line);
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
            Dictionary<string, int> columns = Header(rows[0], "ads", CampaignIdColumn, AdGroupIdColumn, "Ad ID", "Ad type", "Ad status");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, CampaignIdColumn, "ads");
                string adGroupId = Required(row, columns, AdGroupIdColumn, "ads");
                string id = Required(row, columns, "Ad ID", "ads");
                AdType type = ParseAdType(Required(row, columns, "Ad type", "ads"), row.line);
                AdStatus status = ParseAdStatus(Required(row, columns, "Ad status", "ads"), row.line);
                AdGroupDraft adGroup = AdGroup(adGroupId, campaignId, row.line, "ads");
                if (!_adIds.Add(id))
                {
                    throw new AdGrantsFormatException(DuplicateMessage("ad id", id), "ads", row.line);
                }

                adGroup.Ads.Add(new AdData(id, type, status));
            }

            return this;
        }

        /// <summary>Reads the campaign export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c> and <c>Campaign</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">The export is malformed, or an id or name is missing.</exception>
        public AccountSnapshotBuilder AddCampaignsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, CampaignsExport);
            Dictionary<string, int> columns = Header(rows[0], CampaignsExport, CampaignIdColumn, CampaignNameColumn);
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string id = Required(row, columns, CampaignIdColumn, CampaignsExport);
                string name = Required(row, columns, CampaignNameColumn, CampaignsExport);
                if (_campaignsById.ContainsKey(id))
                {
                    throw new AdGrantsFormatException(DuplicateMessage("campaign id", id), CampaignsExport, row.line);
                }

                CampaignDraft draft = new CampaignDraft(id, name);
                _campaigns.Add(draft);
                _campaignsById.Add(id, draft);
            }

            return this;
        }

        /// <summary>Reads the keyword export.</summary>
        /// <param name="csv">Columns <c>Campaign ID</c>, <c>Ad group ID</c>, <c>Keyword</c> and <c>Quality Score</c>. Not null.</param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown ad group, or a value is missing or invalid.</exception>
        public AccountSnapshotBuilder AddKeywordsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, KeywordsExport);
            Dictionary<string, int> columns = Header(rows[0], KeywordsExport, CampaignIdColumn, AdGroupIdColumn, "Keyword", "Quality Score");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, CampaignIdColumn, KeywordsExport);
                string adGroupId = Required(row, columns, AdGroupIdColumn, KeywordsExport);
                string text = Required(row, columns, "Keyword", KeywordsExport);
                string scoreText = Required(row, columns, "Quality Score", KeywordsExport);
                int score = ParseQualityScore(scoreText, row.line);
                AdGroupDraft adGroup = AdGroup(adGroupId, campaignId, row.line, KeywordsExport);
                adGroup.Keywords.Add(new KeywordData(text, score, null, null));
            }

            return this;
        }

        /// <summary>Reads the campaign location export.</summary>
        /// <param name="csv">
        /// Columns <c>Campaign ID</c>, <c>Location setting</c>, <c>Location</c> and <c>Location type</c>, one row per
        /// target. Not null.
        /// </param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row names an unknown campaign, or a value is not recognized.</exception>
        public AccountSnapshotBuilder AddLocationsCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, LocationsExport);
            Dictionary<string, int> columns = Header(rows[0], LocationsExport, CampaignIdColumn, "Location setting", "Location", "Location type");
            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string campaignId = Required(row, columns, CampaignIdColumn, LocationsExport);
                string settingText = Required(row, columns, "Location setting", LocationsExport);
                string location = Required(row, columns, "Location", LocationsExport);
                string typeText = Required(row, columns, "Location type", LocationsExport);
                CampaignDraft campaign = Campaign(campaignId, row.line, LocationsExport);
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
                        LocationsExport,
                        row.line);
                }

                campaign.GeoTargets.Add(new GeoTarget(location, specificity));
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
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, PerformanceExport);
            Dictionary<string, int> columns = Header(
                rows[0],
                PerformanceExport,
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
                DateOnly month = ParseMonth(Required(row, columns, "Month", PerformanceExport), row.line);
                long impressions = ParseCount(Required(row, columns, "Impressions", PerformanceExport), "Impressions", row.line);
                long clicks = ParseCount(Required(row, columns, "Clicks", PerformanceExport), "Clicks", row.line);
                long conversions = ParseCount(Required(row, columns, "Conversions", PerformanceExport), "Conversions", row.line);
                bool tracking = ParseTracking(Required(row, columns, "Conversion tracking", PerformanceExport), row.line);
                ConversionCategory category = ParseConversionCategory(
                    Required(row, columns, "Conversion category", PerformanceExport),
                    row.line);

                if (!_monthKeys.Add(month))
                {
                    throw new AdGrantsFormatException(
                        DuplicateMessage("month", Required(row, columns, "Month", PerformanceExport)),
                        PerformanceExport,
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
                        PerformanceExport,
                        row.line);
                }
            }

            return this;
        }

        /// <summary>Reads the sitelink asset export.</summary>
        /// <param name="csv">
        /// Columns <c>Asset</c>, <c>Final URL</c> and <c>Status</c>, and <c>Campaign</c> when the asset is not account
        /// level; one row per sitelink asset. Not null.
        /// </param>
        /// <returns>This builder, for chaining.</returns>
        /// <exception cref="AdGrantsFormatException">A row has a missing or invalid value, or a column is missing.</exception>
        public AccountSnapshotBuilder AddSitelinksCsv(string csv)
        {
            IReadOnlyList<CsvRow> rows = CsvTable.Read(csv, SitelinksExport);
            Dictionary<string, int> columns = Header(rows[0], SitelinksExport, "Asset", "Final URL", "Status");
            int campaignIndex = -1;
            if (columns.ContainsKey(CampaignNameColumn))
            {
                campaignIndex = columns[CampaignNameColumn];
            }

            for (int i = 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                string text = Required(row, columns, "Asset", SitelinksExport);
                string finalUrl = Required(row, columns, "Final URL", SitelinksExport);
                EntityStatus status = ParseEntityStatus(Required(row, columns, "Status", SitelinksExport), row.line);
                string? campaignName = null;
                if (campaignIndex >= 0 && campaignIndex < row.Fields.Count)
                {
                    string campaign = row.Fields[campaignIndex].Trim();
                    if (campaign.Length > 0)
                    {
                        campaignName = campaign;
                    }
                }

                _sitelinks.Add(new SitelinkAsset(text, finalUrl, status, campaignName));
            }

            return this;
        }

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
                    EntityStatus.Unknown,
                    CampaignType.Unknown));
            }

            List<MonthlyPerformance> months = new List<MonthlyPerformance>(_months);
            months.Sort(CompareMonths);

            return new AccountSnapshot(campaigns.AsReadOnly(), months.AsReadOnly(), _sitelinks.AsReadOnly(), this.Conversion);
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

        /// <summary>Quote the column name consistently in import errors.</summary>
        private static string ColumnLabel(string column) => $"The column '{column}'";

        private static int CompareMonths(MonthlyPerformance left, MonthlyPerformance right)
        {
            return left.Month.CompareTo(right.Month);
        }

        /// <summary>Describe a repeated identifier or header in the source export.</summary>
        private static string DuplicateMessage(string kind, string value) => $"The {kind} '{value}' appears twice.";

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
                        DuplicateMessage("column", name),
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
                        ColumnLabel(names[i]) + " is missing.",
                        export,
                        header.line);
                }
            }

            return columns;
        }

        /// <summary>Describe a required cell with no usable value.</summary>
        private static string MissingValueMessage(string column) => ColumnLabel(column) + " has no value.";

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
                PerformanceExport,
                line);
        }

        private static long ParseCount(string text, string column, int line)
        {
            string digits = text.Replace(",", string.Empty);
            long value;
            if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value))
            {
                throw new AdGrantsFormatException(
                    ColumnLabel(column) + " has the value '" + text + "', which is not a whole number.",
                    PerformanceExport,
                    line);
            }

            return value;
        }

        private static EntityStatus ParseEntityStatus(string text, int line)
        {
            if (string.Equals(text, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Enabled;
            }
            if (string.Equals(text, "paused", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Paused;
            }
            if (string.Equals(text, "removed", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Removed;
            }

            throw new AdGrantsFormatException(
                "The status '" + text + "' is not enabled, paused or removed.",
                SitelinksExport,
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
                LocationsExport,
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
                LocationsExport,
                line);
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
                PerformanceExport,
                line);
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
                    KeywordsExport,
                    line);
            }

            return score;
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
                PerformanceExport,
                line);
        }

        private static string Required(CsvRow row, Dictionary<string, int> columns, string column, string export)
        {
            int index = columns[column];
            if (index >= row.Fields.Count)
            {
                throw new AdGrantsFormatException(MissingValueMessage(column), export, row.line);
            }

            string value = row.Fields[index].Trim();
            if (value.Length == 0)
            {
                throw new AdGrantsFormatException(MissingValueMessage(column), export, row.line);
            }

            return value;
        }

        private sealed class AdGroupDraft
        {
            internal AdGroupDraft(string id, string name, CampaignDraft campaign)
            {
                this.Id = id;
                this.Name = name;
                this.Campaign = campaign;
            }

            internal List<AdData> Ads { get; } = new List<AdData>();

            internal CampaignDraft Campaign { get; }

            internal string Id { get; }

            internal List<KeywordData> Keywords { get; } = new List<KeywordData>();

            internal string Name { get; }
        }

        private sealed class CampaignDraft
        {
            internal CampaignDraft(string id, string name)
            {
                this.Id = id;
                this.Name = name;
            }

            internal List<AdGroupDraft> AdGroups { get; } = new List<AdGroupDraft>();

            internal List<GeoTarget> GeoTargets { get; } = new List<GeoTarget>();

            internal bool HasSetting { get; set; }

            internal string Id { get; }

            internal string Name { get; }

            internal GeoSetting Setting { get; set; }
        }
    }
}
