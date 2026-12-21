// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// Builds an <see cref="AccountSnapshot"/> from the CSV reports a person downloads from Google Ads. Each report is
    /// found by its required columns after the English map of <see cref="ColumnMap"/> or the caller's
    /// <see cref="ColumnOverrides"/>; the title and date rows above the header and the totals rows below the data are
    /// skipped. A missing required column, a number, status or month that is not valid, or a row that names a campaign
    /// or ad group the report did not include is an <see cref="AdGrantsCsvException"/> naming the report, the column and
    /// the row. Unknown columns are ignored, and a <c>--</c> or an empty cell is null, never zero.
    /// </summary>
    public static class SnapshotBuilder
    {
        private const string AdGroupColumn = "Ad group";
        private const string CampaignColumn = "Campaign";
        private const string ClicksColumn = "Clicks";
        private const string ImpressionsColumn = "Impr.";

        private static readonly ReportType[] ReportOrder =
        {
            ReportType.Campaign,
            ReportType.AdGroup,
            ReportType.Ad,
            ReportType.Keyword,
            ReportType.Location,
            ReportType.SitelinkAsset,
            ReportType.Conversion,
            ReportType.MonthlyAccountStats
        };

        /// <summary>Builds the snapshot from the reports, with the English column map.</summary>
        /// <param name="reports">The reports to read. Not null, and it must hold the campaign report.</param>
        /// <returns>The snapshot, with the months oldest first and the reports it was read from.</returns>
        /// <exception cref="ArgumentNullException">The report set is null.</exception>
        /// <exception cref="AdGrantsCsvException">A report cannot be read.</exception>
        public static AccountSnapshot FromReports(ReportSet reports)
        {
            return FromReports(reports, new ColumnOverrides());
        }

        /// <summary>Builds the snapshot from the reports, with the caller's column overrides.</summary>
        /// <param name="reports">The reports to read. Not null, and it must hold the campaign report.</param>
        /// <param name="overrides">The header text to read a canonical column from. Not null.</param>
        /// <returns>The snapshot, with the months oldest first and the reports it was read from.</returns>
        /// <exception cref="ArgumentNullException">The report set or the overrides are null.</exception>
        /// <exception cref="AdGrantsCsvException">A report cannot be read.</exception>
        public static AccountSnapshot FromReports(ReportSet reports, ColumnOverrides overrides)
        {
            if (reports == null)
            {
                throw new ArgumentNullException(nameof(reports));
            }
            if (overrides == null)
            {
                throw new ArgumentNullException(nameof(overrides));
            }

            List<CampaignDraft> campaigns = new List<CampaignDraft>();
            Dictionary<string, CampaignDraft> campaignsByName = new Dictionary<string, CampaignDraft>(StringComparer.Ordinal);
            Dictionary<string, AdGroupDraft> adGroups = new Dictionary<string, AdGroupDraft>(StringComparer.Ordinal);
            List<ReportType> loadedReports = new List<ReportType>();
            Dictionary<DateOnly, MonthDraft> months = new Dictionary<DateOnly, MonthDraft>();
            List<SitelinkAsset> sitelinks = new List<SitelinkAsset>();
            List<ConversionAction> conversionActions = new List<ConversionAction>();

            LoadContext context = new LoadContext
            {
                Campaigns = campaigns,
                CampaignsByName = campaignsByName,
                AdGroups = adGroups,
                LoadedReports = loadedReports,
                Months = months,
                Sitelinks = sitelinks,
                ConversionActions = conversionActions,
            };
            for (int i = 0; i < ReportOrder.Length; i++)
            {
                ReportType reportType = ReportOrder[i];
                if (!reports.Reports.ContainsKey(reportType))
                {
                    continue;
                }

                Report report = Read(reportType, reports, overrides);
                loadedReports.Add(reportType);
                ApplyReport(reportType, report, context);
            }

            if (campaigns.Count == 0)
            {
                throw new AdGrantsCsvException(
                    ReportType.Campaign,
                    CampaignColumn,
                    1,
                    "The report holds no campaign row, and a snapshot needs at least one campaign.");
            }

            List<MonthlyPerformance> monthList = new List<MonthlyPerformance>(months.Count);
            List<DateOnly> monthKeys = new List<DateOnly>(months.Keys);
            monthKeys.Sort();
            for (int i = 0; i < monthKeys.Count; i++)
            {
                MonthDraft draft = months[monthKeys[i]];
                monthList.Add(new MonthlyPerformance(
                    monthKeys[i],
                    draft.impressions,
                    draft.clicks,
                    draft.conversions));
            }

            List<CampaignData> campaignList = new List<CampaignData>(campaigns.Count);
            for (int i = 0; i < campaigns.Count; i++)
            {
                campaignList.Add(campaigns[i].ToCampaignData());
            }

            bool tracked;
            ConversionCategory category = DetermineConversionCategory(conversionActions, out tracked);

            return new AccountSnapshot(
                campaignList.AsReadOnly(),
                monthList.AsReadOnly(),
                sitelinks.AsReadOnly(),
                new ConversionTracking(tracked, category),
                conversionActions.AsReadOnly(),
                loadedReports.AsReadOnly());
        }

        /// <summary>Finds the ad group a row names.</summary>
        /// <param name="report">The report.</param>
        /// <param name="adGroups">The ad groups by campaign and name.</param>
        /// <param name="campaign">The campaign the row names.</param>
        /// <param name="row">The row.</param>
        /// <returns>The ad group.</returns>
        /// <exception cref="AdGrantsCsvException">The ad group report does not include the ad group.</exception>
        private static AdGroupDraft AdGroup(
            Report report,
            Dictionary<string, AdGroupDraft> adGroups,
            CampaignDraft campaign,
            CsvRow row)
        {
            string name = report.Required(row, AdGroupColumn);
            AdGroupDraft? adGroup;
            if (!adGroups.TryGetValue(Key(campaign.Name, name), out adGroup))
            {
                throw new AdGrantsCsvException(
                    report.Type,
                    AdGroupColumn,
                    row.LineNumber,
                    "The ad group '" + name + "' is not in the ad group report of campaign '" + campaign.Name + "'.");
            }

            return adGroup;
        }

        /// <summary>Applies one report to the snapshot being built.</summary>
        /// <param name="reportType">The report type.</param>
        /// <param name="report">The parsed report.</param>
        /// <param name="context">The collections being filled.</param>
        private static void ApplyReport(ReportType reportType, Report report, LoadContext context)
        {
            switch (reportType)
            {
                case ReportType.Campaign:
                    ReadCampaigns(report, context.Campaigns, context.CampaignsByName);
                    break;
                case ReportType.AdGroup:
                    ReadAdGroups(report, context.CampaignsByName, context.AdGroups);
                    break;
                case ReportType.Ad:
                    ReadAds(report, context.CampaignsByName, context.AdGroups);
                    break;
                case ReportType.Keyword:
                    ReadKeywords(report, context.CampaignsByName, context.AdGroups);
                    break;
                case ReportType.Location:
                    ReadLocations(report, context.CampaignsByName);
                    break;
                case ReportType.SitelinkAsset:
                    ReadSitelinkAssets(report, context.CampaignsByName, context.Sitelinks);
                    break;
                case ReportType.Conversion:
                    ReadConversions(report, context.ConversionActions);
                    break;
                default:
                    ReadMonthlyAccountStats(report, context.Months);
                    break;
            }
        }

        /// <summary>Finds the campaign a row names.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <param name="row">The row.</param>
        /// <returns>The campaign.</returns>
        /// <exception cref="AdGrantsCsvException">The report does not include the campaign.</exception>
        private static CampaignDraft Campaign(
            Report report,
            Dictionary<string, CampaignDraft> campaignsByName,
            CsvRow row)
        {
            string name = report.Required(row, CampaignColumn);
            CampaignDraft? campaign;
            if (!campaignsByName.TryGetValue(name, out campaign))
            {
                throw new AdGrantsCsvException(
                    report.Type,
                    CampaignColumn,
                    row.LineNumber,
                    "The campaign '" + name + "' is not in the campaign report.");
            }

            return campaign;
        }

        /// <summary>Counts the required columns of a row.</summary>
        /// <param name="columns">The canonical column indexes of the row.</param>
        /// <param name="required">The required canonical names.</param>
        /// <returns>The number of required columns the row holds.</returns>
        private static int CountRequired(Dictionary<string, int> columns, IReadOnlyList<string> required)
        {
            int count = 0;
            for (int i = 0; i < required.Count; i++)
            {
                if (columns.ContainsKey(required[i]))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Determines the conversion category from the conversion actions.</summary>
        /// <param name="conversionActions">The conversion actions.</param>
        /// <param name="tracked">Whether any enabled action is counted in conversions.</param>
        /// <returns>The conversion category.</returns>
        private static ConversionCategory DetermineConversionCategory(List<ConversionAction> conversionActions, out bool tracked)
        {
            bool otherCategory = false;
            tracked = false;
            for (int i = 0; i < conversionActions.Count; i++)
            {
                ConversionAction action = conversionActions[i];
                // Only an enabled action the account counts in Conversions tracks a conversion the program accepts.
                if (!action.isEnabled || !action.includeInConversions)
                {
                    continue;
                }

                tracked = true;
                if (action.IsInOtherCategory)
                {
                    otherCategory = true;
                }
            }

            if (otherCategory)
            {
                return ConversionCategory.Other;
            }

            return ConversionCategory.None;
        }

        /// <summary>Finds the first required column a row does not hold.</summary>
        /// <param name="columns">The canonical column indexes of the row.</param>
        /// <param name="required">The required canonical names.</param>
        /// <returns>The first missing required canonical name.</returns>
        private static string FirstMissing(Dictionary<string, int> columns, IReadOnlyList<string> required)
        {
            for (int i = 0; i < required.Count; i++)
            {
                if (!columns.ContainsKey(required[i]))
                {
                    return required[i];
                }
            }

            return required[0];
        }

        /// <summary>Builds the key of an ad group, which is its campaign and its name.</summary>
        /// <param name="campaignName">The campaign name.</param>
        /// <param name="adGroupName">The ad group name.</param>
        /// <returns>The key.</returns>
        private static string Key(string campaignName, string adGroupName)
        {
            return campaignName + "\u0000" + adGroupName;
        }

        /// <summary>Reads the canonical column indexes of one row.</summary>
        /// <param name="row">The row, which may be a title row.</param>
        /// <param name="reportType">The report type.</param>
        /// <param name="overrides">The header text to read a canonical column from.</param>
        /// <returns>The canonical name to cell index map of the columns the row holds.</returns>
        private static Dictionary<string, int> Match(CsvRow row, ReportType reportType, ColumnOverrides overrides)
        {
            Dictionary<string, int> found = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < row.Cells.Count; i++)
            {
                string header = row.Cells[i].Trim();
                if (header.Length == 0 || found.ContainsKey(header))
                {
                    continue;
                }

                found.Add(header, i);
            }

            Dictionary<string, int> columns = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string canonical in ColumnMap.For(reportType).Keys)
            {
                int index;
                if (found.TryGetValue(overrides.Header(reportType, canonical), out index))
                {
                    columns.Add(canonical, index);
                }
            }

            return columns;
        }

        /// <summary>Reads an ad status cell.</summary>
        /// <param name="text">The cell text.</param>
        /// <param name="row">The row.</param>
        /// <param name="report">The report.</param>
        /// <param name="column">The canonical column name.</param>
        /// <returns>The status.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a status Google Ads reports.</exception>
        private static AdStatus ParseAdStatus(string text, CsvRow row, Report report, string column)
        {
            if (string.Equals(text, "Enabled", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Enabled;
            }
            if (string.Equals(text, "Paused", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Paused;
            }
            if (string.Equals(text, "Removed", StringComparison.OrdinalIgnoreCase))
            {
                return AdStatus.Removed;
            }

            throw new AdGrantsCsvException(
                report.Type,
                column,
                row.LineNumber,
                "The ad status '" + text + "' is not Enabled, Paused or Removed.");
        }

        /// <summary>Reads an ad type cell.</summary>
        /// <param name="text">The cell text.</param>
        /// <param name="row">The row.</param>
        /// <param name="report">The report.</param>
        /// <param name="column">The canonical column name.</param>
        /// <returns>The ad type, or <see cref="AdType.Other"/> for a kind this kit does not name.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is blank.</exception>
        private static AdType ParseAdType(string text, CsvRow row, Report report, string column)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new AdGrantsCsvException(report.Type, column, row.LineNumber, "The ad type has no value.");
            }
            if (string.Equals(text, "Text", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "Text ad", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.Text;
            }
            if (string.Equals(text, "Responsive search ad", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "Responsive search", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.ResponsiveSearch;
            }
            if (string.Equals(text, "Responsive display ad", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "Responsive display", StringComparison.OrdinalIgnoreCase))
            {
                return AdType.ResponsiveDisplay;
            }

            return AdType.Other;
        }

        /// <summary>Reads a campaign type cell.</summary>
        /// <param name="row">The row.</param>
        /// <param name="report">The report.</param>
        /// <param name="column">The canonical column name.</param>
        /// <returns>The campaign type.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a campaign type Google Ads reports.</exception>
        private static CampaignType ParseCampaignType(CsvRow row, Report report, string column)
        {
            string text = report.Required(row, column);
            if (string.Equals(text, "Search", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.Search;
            }
            if (string.Equals(text, "Smart", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.Smart;
            }
            if (string.Equals(text, "Display", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.Display;
            }
            if (string.Equals(text, "Performance Max", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.PerformanceMax;
            }
            if (string.Equals(text, "Video", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.Video;
            }
            if (string.Equals(text, "Shopping", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.Shopping;
            }
            if (string.Equals(text, "Demand Gen", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.DemandGen;
            }
            if (string.Equals(text, "App", StringComparison.OrdinalIgnoreCase))
            {
                return CampaignType.App;
            }

            throw new AdGrantsCsvException(
                report.Type,
                column,
                row.LineNumber,
                "The campaign type '" + text + "' is not a type Google Ads reports.");
        }

        /// <summary>Reads a month cell, which is <c>MMMM yyyy</c> or <c>yyyy-MM-dd</c>.</summary>
        /// <param name="text">The cell text.</param>
        /// <param name="row">The row.</param>
        /// <param name="report">The report.</param>
        /// <returns>The first day of the month.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a month in either shape.</exception>
        private static DateOnly ParseMonth(string text, CsvRow row, Report report)
        {
            DateTime value;
            if (DateTime.TryParseExact(text, "MMMM yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return new DateOnly(value.Year, value.Month, 1);
            }
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return new DateOnly(value.Year, value.Month, 1);
            }

            throw new AdGrantsCsvException(
                report.Type,
                "Month",
                row.LineNumber,
                "The month '" + text + "' is not 'MMMM yyyy' or 'yyyy-MM-dd'.");
        }

        /// <summary>Reads an entity status cell.</summary>
        /// <param name="row">The row.</param>
        /// <param name="report">The report.</param>
        /// <param name="column">The canonical column name.</param>
        /// <returns>The status.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a status Google Ads reports.</exception>
        private static EntityStatus ParseStatus(CsvRow row, Report report, string column)
        {
            string text = report.Required(row, column);
            if (string.Equals(text, "Enabled", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Enabled;
            }
            if (string.Equals(text, "Paused", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Paused;
            }
            if (string.Equals(text, "Removed", StringComparison.OrdinalIgnoreCase))
            {
                return EntityStatus.Removed;
            }

            throw new AdGrantsCsvException(
                report.Type,
                column,
                row.LineNumber,
                "The status '" + text + "' is not Enabled, Paused or Removed.");
        }

        /// <summary>Parses the CSV text of one report and finds its header row.</summary>
        /// <param name="reportType">The report type.</param>
        /// <param name="reports">The reports to read.</param>
        /// <param name="overrides">The header text to read a canonical column from.</param>
        /// <returns>The rows below the header, with the canonical column indexes.</returns>
        /// <exception cref="AdGrantsCsvException">The report has no header row with every required column.</exception>
        private static Report Read(ReportType reportType, ReportSet reports, ColumnOverrides overrides)
        {
            IReadOnlyList<CsvRow> rows = CsvReader.Parse(new StringReader(reports.Reports[reportType]));
            IReadOnlyList<string> required = ColumnMap.Required(reportType);
            Dictionary<string, int>? columns = null;
            Dictionary<string, int> closest = new Dictionary<string, int>(StringComparer.Ordinal);
            int closestCount = -1;
            int closestLine = 1;
            int headerIndex = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                Dictionary<string, int> candidate = Match(rows[i], reportType, overrides);
                int count = CountRequired(candidate, required);
                if (count == required.Count)
                {
                    columns = candidate;
                    headerIndex = i;
                    break;
                }
                if (count > closestCount)
                {
                    closestCount = count;
                    closest = candidate;
                    closestLine = rows[i].LineNumber;
                }
            }

            if (columns == null)
            {
                string missing = FirstMissing(closest, required);
                throw new AdGrantsCsvException(
                    reportType,
                    missing,
                    closestLine,
                    "The report has no header row with the column '" + missing + "'.");
            }

            List<CsvRow> data = new List<CsvRow>();
            for (int i = headerIndex + 1; i < rows.Count; i++)
            {
                CsvRow row = rows[i];
                if (row.Cells.Count > 0
                    && row.Cells[0].Trim().StartsWith("Total", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                data.Add(row);
            }

            return new Report(reportType, columns, data.AsReadOnly());
        }

        /// <summary>Reads the ad group report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <param name="adGroups">The ad groups by campaign and name.</param>
        /// <exception cref="AdGrantsCsvException">A value is not valid, a campaign is unknown, or a name appears twice.</exception>
        private static void ReadAdGroups(
            Report report,
            Dictionary<string, CampaignDraft> campaignsByName,
            Dictionary<string, AdGroupDraft> adGroups)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                CampaignDraft campaign = Campaign(report, campaignsByName, row);
                string name = report.Required(row, AdGroupColumn);
                EntityStatus status = ParseStatus(row, report, "Ad group status");
                string key = Key(campaign.Name, name);
                if (adGroups.ContainsKey(key))
                {
                    throw new AdGrantsCsvException(
                        ReportType.AdGroup,
                        AdGroupColumn,
                        row.LineNumber,
                        "The ad group '" + name + "' appears twice in campaign '" + campaign.Name + "'.");
                }

                AdGroupDraft draft = new AdGroupDraft(name, status);
                campaign.AdGroups.Add(draft);
                adGroups.Add(key, draft);
            }
        }

        /// <summary>Reads the ad report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <param name="adGroups">The ad groups by campaign and name.</param>
        /// <exception cref="AdGrantsCsvException">A value is not valid, or a campaign or ad group is unknown.</exception>
        private static void ReadAds(
            Report report,
            Dictionary<string, CampaignDraft> campaignsByName,
            Dictionary<string, AdGroupDraft> adGroups)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                CampaignDraft campaign = Campaign(report, campaignsByName, row);
                AdGroupDraft adGroup = AdGroup(report, adGroups, campaign, row);
                AdType type = ParseAdType(report.Required(row, "Ad type"), row, report, "Ad type");
                AdStatus status = ParseAdStatus(report.Required(row, "Ad status"), row, report, "Ad status");
                int ordinal = adGroup.Ads.Count + 1;
                string id = campaign.Name + " / " + adGroup.Name + " ad " + ordinal.ToString(CultureInfo.InvariantCulture);
                adGroup.Ads.Add(new AdData(id, type, status));
            }
        }

        /// <summary>Reads the campaign report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaigns">The campaigns in file order.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <exception cref="AdGrantsCsvException">A value is not valid, or a name appears twice.</exception>
        private static void ReadCampaigns(
            Report report,
            List<CampaignDraft> campaigns,
            Dictionary<string, CampaignDraft> campaignsByName)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                string name = report.Required(row, CampaignColumn);
                EntityStatus status = ParseStatus(row, report, "Campaign status");
                CampaignType type = ParseCampaignType(row, report, "Campaign type");
                if (campaignsByName.ContainsKey(name))
                {
                    throw new AdGrantsCsvException(
                        ReportType.Campaign,
                        CampaignColumn,
                        row.LineNumber,
                        "The campaign '" + name + "' appears twice.");
                }

                CampaignDraft draft = new CampaignDraft(name, status, type);
                campaigns.Add(draft);
                campaignsByName.Add(name, draft);
            }
        }

        /// <summary>Reads the conversion action report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="actions">The actions in file order.</param>
        /// <exception cref="AdGrantsCsvException">A value is missing or not valid.</exception>
        private static void ReadConversions(Report report, List<ConversionAction> actions)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                string name = report.Required(row, "Conversion action");
                string category = report.Required(row, "Category");
                string type = report.Required(row, "Type");
                EntityStatus status = ParseStatus(row, report, "Status");
                string includeText = report.Required(row, "Include in \"Conversions\"");
                bool include;
                if (string.Equals(includeText, "Yes", StringComparison.OrdinalIgnoreCase))
                {
                    include = true;
                }
                else if (string.Equals(includeText, "No", StringComparison.OrdinalIgnoreCase))
                {
                    include = false;
                }
                else
                {
                    throw new AdGrantsCsvException(
                        ReportType.Conversion,
                        "Include in \"Conversions\"",
                        row.LineNumber,
                        "The value '" + includeText + "' is not Yes or No.");
                }

                actions.Add(new ConversionAction(name, type, category, status, include));
            }
        }

        /// <summary>Reads the keyword report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <param name="adGroups">The ad groups by campaign and name.</param>
        /// <exception cref="AdGrantsCsvException">A value is not valid, or a campaign or ad group is unknown.</exception>
        private static void ReadKeywords(
            Report report,
            Dictionary<string, CampaignDraft> campaignsByName,
            Dictionary<string, AdGroupDraft> adGroups)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                CampaignDraft campaign = Campaign(report, campaignsByName, row);
                AdGroupDraft adGroup = AdGroup(report, adGroups, campaign, row);
                string text = report.Required(row, "Keyword");
                string matchType = report.Required(row, "Match type");
                EntityStatus status = ParseStatus(row, report, "Keyword status");
                int? score = NumberParser.ParseQualityScore(
                    report.Required(row, "Quality Score"),
                    ReportType.Keyword,
                    "Quality Score",
                    row.LineNumber);
                long? impressions = NumberParser.ParseCount(
                    report.Cell(row, ImpressionsColumn),
                    ReportType.Keyword,
                    ImpressionsColumn,
                    row.LineNumber);
                long? clicks = NumberParser.ParseCount(
                    report.Cell(row, ClicksColumn),
                    ReportType.Keyword,
                    ClicksColumn,
                    row.LineNumber);
                int qualityScore = 0;
                if (score.HasValue)
                {
                    qualityScore = score.Value;
                }

                adGroup.Keywords.Add(new KeywordData(text, qualityScore, impressions, clicks, matchType, status));
            }
        }

        /// <summary>Reads the campaign location report.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <exception cref="AdGrantsCsvException">A campaign is unknown, or a value is missing.</exception>
        private static void ReadLocations(Report report, Dictionary<string, CampaignDraft> campaignsByName)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                CampaignDraft campaign = Campaign(report, campaignsByName, row);
                string location = report.Required(row, "Location");
                string? targeting = report.Value(row, "Targeting");
                bool excluded = false;
                if (targeting != null)
                {
                    excluded = string.Equals(targeting, "Excluded", StringComparison.OrdinalIgnoreCase);
                }

                campaign.GeoTargets.Add(new GeoTarget(location, GeoSpecificity.Unknown, excluded));
            }
        }

        /// <summary>Reads the monthly account performance report and sums the rows of each month.</summary>
        /// <param name="report">The report.</param>
        /// <param name="months">The sums by month.</param>
        /// <exception cref="AdGrantsCsvException">A month or a number is not valid.</exception>
        private static void ReadMonthlyAccountStats(Report report, Dictionary<DateOnly, MonthDraft> months)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                DateOnly month = ParseMonth(report.Required(row, "Month"), row, report);
                long? impressions = NumberParser.ParseCount(
                    report.Required(row, ImpressionsColumn),
                    ReportType.MonthlyAccountStats,
                    ImpressionsColumn,
                    row.LineNumber);
                long? clicks = NumberParser.ParseCount(
                    report.Required(row, ClicksColumn),
                    ReportType.MonthlyAccountStats,
                    ClicksColumn,
                    row.LineNumber);
                // Conversions are fractional: an attribution model gives part of a conversion, such as 7.50.
                decimal? conversions = NumberParser.ParseDecimal(
                    report.Required(row, "Conversions"),
                    ReportType.MonthlyAccountStats,
                    "Conversions",
                    row.LineNumber);

                MonthDraft? draft;
                if (!months.TryGetValue(month, out draft))
                {
                    draft = new MonthDraft();
                    months.Add(month, draft);
                }

                draft.Add(impressions, clicks, conversions);
            }
        }

        /// <summary>Reads the sitelink asset report into the sitelink assets.</summary>
        /// <param name="report">The report.</param>
        /// <param name="campaignsByName">The campaigns by name.</param>
        /// <param name="sitelinks">The sitelink assets, in file order.</param>
        /// <exception cref="AdGrantsCsvException">A value is missing or not valid, or a campaign is unknown.</exception>
        private static void ReadSitelinkAssets(
            Report report,
            Dictionary<string, CampaignDraft> campaignsByName,
            List<SitelinkAsset> sitelinks)
        {
            for (int i = 0; i < report.Rows.Count; i++)
            {
                CsvRow row = report.Rows[i];
                string text = report.Required(row, "Sitelink text");
                string finalUrl = report.Required(row, "Final URL");
                EntityStatus status = ParseStatus(row, report, "Status");
                string? campaignName = report.Value(row, CampaignColumn);
                if (campaignName != null && !campaignsByName.ContainsKey(campaignName))
                {
                    throw new AdGrantsCsvException(
                        ReportType.SitelinkAsset,
                        CampaignColumn,
                        row.LineNumber,
                        "The campaign '" + campaignName + "' is not in the campaign report.");
                }

                if (!SitelinkAsset.IsWebAddress(finalUrl))
                {
                    throw new AdGrantsCsvException(
                        ReportType.SitelinkAsset,
                        "Final URL",
                        row.LineNumber,
                        "The final URL '" + finalUrl + "' is not an absolute web address.");
                }

                sitelinks.Add(new SitelinkAsset(text, finalUrl, status, campaignName));
            }
        }

        /// <summary>One ad group while it is being read.</summary>
        private sealed class AdGroupDraft
        {
            internal AdGroupDraft(string Name, EntityStatus status)
            {
                this.Name = Name;
                this.status = status;
            }

            internal List<AdData> Ads { get; } = new List<AdData>();

            internal List<KeywordData> Keywords { get; } = new List<KeywordData>();

            internal string Name { get; }

            internal EntityStatus status { get; }

            internal AdGroupData ToAdGroupData()
            {
                return new AdGroupData(
                    this.Name,
                    this.Name,
                    this.Ads.AsReadOnly(),
                    this.Keywords.AsReadOnly(),
                    this.status);
            }
        }

        /// <summary>One campaign while it is being read.</summary>
        private sealed class CampaignDraft
        {
            internal CampaignDraft(string Name, EntityStatus status, CampaignType type)
            {
                this.Name = Name;
                this.status = status;
                this.type = type;
            }

            internal List<AdGroupDraft> AdGroups { get; } = new List<AdGroupDraft>();

            internal List<GeoTarget> GeoTargets { get; } = new List<GeoTarget>();

            internal string Name { get; }

            internal EntityStatus status { get; }

            internal CampaignType type { get; }

            internal CampaignData ToCampaignData()
            {
                List<AdGroupData> adGroups = new List<AdGroupData>(this.AdGroups.Count);
                for (int i = 0; i < this.AdGroups.Count; i++)
                {
                    adGroups.Add(this.AdGroups[i].ToAdGroupData());
                }

                return new CampaignData(
                    this.Name,
                    this.Name,
                    GeoSetting.Unknown,
                    this.GeoTargets.AsReadOnly(),
                    adGroups.AsReadOnly(),
                    this.status,
                    this.type);
            }
        }

        /// <summary>The sums of one month while the report is being read.</summary>
        /// <summary>Holds the collections filled while the reports are read.</summary>
        private sealed class LoadContext
        {
            internal Dictionary<string, AdGroupDraft> AdGroups { get; set; } = new Dictionary<string, AdGroupDraft>(StringComparer.Ordinal);

            internal List<CampaignDraft> Campaigns { get; set; } = new List<CampaignDraft>();

            internal Dictionary<string, CampaignDraft> CampaignsByName { get; set; } = new Dictionary<string, CampaignDraft>(StringComparer.Ordinal);

            internal List<ConversionAction> ConversionActions { get; set; } = new List<ConversionAction>();

            internal List<ReportType> LoadedReports { get; set; } = new List<ReportType>();

            internal Dictionary<DateOnly, MonthDraft> Months { get; set; } = new Dictionary<DateOnly, MonthDraft>();

            internal List<SitelinkAsset> Sitelinks { get; set; } = new List<SitelinkAsset>();
        }

        private sealed class MonthDraft
        {
            private long _clicks;
            private decimal _conversions;
            private bool _hasClicks;
            private bool _hasConversions;
            private bool _hasImpressions;
            private long _impressions;

            internal long? clicks
            {
                get
                {
                    if (!this._hasClicks)
                    {
                        return null;
                    }

                    return this._clicks;
                }
            }

            internal decimal? conversions
            {
                get
                {
                    if (!this._hasConversions)
                    {
                        return null;
                    }

                    return this._conversions;
                }
            }

            internal long? impressions
            {
                get
                {
                    if (!this._hasImpressions)
                    {
                        return null;
                    }

                    return this._impressions;
                }
            }

            internal void Add(long? impressions, long? clicks, decimal? conversions)
            {
                AddCount(impressions, ref this._impressions, ref this._hasImpressions);
                AddCount(clicks, ref this._clicks, ref this._hasClicks);
                if (conversions.HasValue)
                {
                    this._conversions = this._conversions + conversions.Value;
                    this._hasConversions = true;
                }
            }

            private static void AddCount(long? value, ref long total, ref bool hasValue)
            {
                if (!value.HasValue)
                {
                    return;
                }

                total = total + value.Value;
                hasValue = true;
            }
        }

        /// <summary>One parsed report: its type, the canonical column indexes, and its data rows.</summary>
        private sealed class Report
        {
            private readonly IReadOnlyDictionary<string, int> _columns;

            internal Report(ReportType Type, IReadOnlyDictionary<string, int> columns, IReadOnlyList<CsvRow> Rows)
            {
                this.Type = Type;
                this._columns = columns;
                this.Rows = Rows;
            }

            internal IReadOnlyList<CsvRow> Rows { get; }

            internal ReportType Type { get; }

            internal string Cell(CsvRow row, string canonical)
            {
                int index;
                if (!this._columns.TryGetValue(canonical, out index))
                {
                    return string.Empty;
                }
                if (index >= row.Cells.Count)
                {
                    return string.Empty;
                }

                return row.Cells[index].Trim();
            }

            internal string Required(CsvRow row, string canonical)
            {
                string? value = this.Value(row, canonical);
                if (value == null)
                {
                    throw new AdGrantsCsvException(
                        this.Type,
                        canonical,
                        row.LineNumber,
                        "The column has no value.");
                }

                return value;
            }

            internal string? Value(CsvRow row, string canonical)
            {
                int index;
                if (!this._columns.TryGetValue(canonical, out index))
                {
                    return null;
                }
                if (index >= row.Cells.Count)
                {
                    return null;
                }

                string text = row.Cells[index].Trim();
                if (text.Length == 0)
                {
                    return null;
                }

                return text;
            }
        }
    }
}
