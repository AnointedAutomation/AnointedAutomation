// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// The documented English column map of each report a person downloads from Google Ads: the canonical name the
    /// builder uses, and the header text the English export writes. A localized export supplies its own header text
    /// through <see cref="ColumnOverrides"/>. A canonical name that no override changes is looked up by this header
    /// text.
    /// </summary>
    public static class ColumnMap
    {
        private const string AdGroupHeader = "Ad group";

        private const string CampaignHeader = "Campaign";

        private const string ClicksHeader = "Clicks";

        private const string ImprHeader = "Impr.";

        private const string StatusHeader = "Status";

        private static readonly IReadOnlyDictionary<string, string> AdColumns = Map(
            CampaignHeader,
            AdGroupHeader,
            "Ad type",
            "Ad status");

        private static readonly IReadOnlyDictionary<string, string> AdGroupColumns = Map(
            CampaignHeader,
            AdGroupHeader,
            "Ad group status");

        private static readonly IReadOnlyList<string> AdGroupRequired = RequiredList(
            CampaignHeader,
            AdGroupHeader,
            "Ad group status");

        private static readonly IReadOnlyList<string> AdRequired = RequiredList(
            CampaignHeader,
            AdGroupHeader,
            "Ad type",
            "Ad status");

        private static readonly IReadOnlyDictionary<string, string> CampaignColumns = Map(
            CampaignHeader,
            "Campaign status",
            "Campaign type");

        private static readonly IReadOnlyList<string> CampaignRequired = RequiredList(
            CampaignHeader,
            "Campaign status",
            "Campaign type");

        private static readonly IReadOnlyDictionary<string, string> ConversionColumns = Map(
            "Conversion action",
            "Category",
            "Type",
            StatusHeader,
            "Include in \"Conversions\"");

        private static readonly IReadOnlyList<string> ConversionRequired = RequiredList(
            "Conversion action",
            "Category",
            "Type",
            StatusHeader,
            "Include in \"Conversions\"");

        private static readonly IReadOnlyDictionary<string, string> KeywordColumns = Map(
            CampaignHeader,
            AdGroupHeader,
            "Keyword",
            "Match type",
            "Keyword status",
            "Quality Score",
            ImprHeader,
            ClicksHeader);

        private static readonly IReadOnlyList<string> KeywordRequired = RequiredList(
            CampaignHeader,
            AdGroupHeader,
            "Keyword",
            "Match type",
            "Keyword status",
            "Quality Score",
            ImprHeader,
            ClicksHeader);

        private static readonly IReadOnlyDictionary<string, string> LocationColumns = Map(
            CampaignHeader,
            "Location",
            "Targeting");

        private static readonly IReadOnlyList<string> LocationRequired = RequiredList(
            CampaignHeader,
            "Location");

        private static readonly IReadOnlyDictionary<string, string> MonthlyAccountStatsColumns = Map(
            "Month",
            ImprHeader,
            ClicksHeader,
            "Conversions",
            CampaignHeader);

        private static readonly IReadOnlyList<string> MonthlyAccountStatsRequired = RequiredList(
            "Month",
            ImprHeader,
            ClicksHeader,
            "Conversions");

        private static readonly IReadOnlyDictionary<string, string> SitelinkAssetColumns = Map(
            "Sitelink text",
            "Final URL",
            StatusHeader,
            CampaignHeader);

        private static readonly IReadOnlyList<string> SitelinkAssetRequired = RequiredList(
            "Sitelink text",
            "Final URL",
            StatusHeader);

        /// <summary>The canonical column names of a report and the English header text of each.</summary>
        /// <param name="report">The report. <see cref="ReportType.None"/> is rejected.</param>
        /// <returns>The canonical name to English header map, in the documented order.</returns>
        /// <exception cref="ArgumentException">The report is <see cref="ReportType.None"/>.</exception>
        public static IReadOnlyDictionary<string, string> For(ReportType report)
        {
            switch (report)
            {
                case ReportType.Campaign:
                    return CampaignColumns;
                case ReportType.AdGroup:
                    return AdGroupColumns;
                case ReportType.Ad:
                    return AdColumns;
                case ReportType.Keyword:
                    return KeywordColumns;
                case ReportType.SitelinkAsset:
                    return SitelinkAssetColumns;
                case ReportType.Conversion:
                    return ConversionColumns;
                case ReportType.MonthlyAccountStats:
                    return MonthlyAccountStatsColumns;
                case ReportType.Location:
                    return LocationColumns;
                default:
                    throw new ArgumentException("A column map needs a report other than None.", nameof(report));
            }
        }

        /// <summary>The canonical column names a report must have.</summary>
        /// <param name="report">The report. <see cref="ReportType.None"/> is rejected.</param>
        /// <returns>The required canonical names, in the documented order.</returns>
        /// <exception cref="ArgumentException">The report is <see cref="ReportType.None"/>.</exception>
        public static IReadOnlyList<string> Required(ReportType report)
        {
            switch (report)
            {
                case ReportType.Campaign:
                    return CampaignRequired;
                case ReportType.AdGroup:
                    return AdGroupRequired;
                case ReportType.Ad:
                    return AdRequired;
                case ReportType.Keyword:
                    return KeywordRequired;
                case ReportType.SitelinkAsset:
                    return SitelinkAssetRequired;
                case ReportType.Conversion:
                    return ConversionRequired;
                case ReportType.MonthlyAccountStats:
                    return MonthlyAccountStatsRequired;
                case ReportType.Location:
                    return LocationRequired;
                default:
                    throw new ArgumentException("A column map needs a report other than None.", nameof(report));
            }
        }

        /// <summary>Builds a map whose canonical names are the English header texts.</summary>
        /// <param name="headers">The header texts, in documented order.</param>
        /// <returns>The map.</returns>
        private static IReadOnlyDictionary<string, string> Map(params string[] headers)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < headers.Length; i++)
            {
                map.Add(headers[i], headers[i]);
            }

            return new ReadOnlyDictionary<string, string>(map);
        }

        /// <summary>Builds a required column list.</summary>
        /// <param name="names">The required canonical names, in documented order.</param>
        /// <returns>The list.</returns>
        private static IReadOnlyList<string> RequiredList(params string[] names)
        {
            return new List<string>(names).AsReadOnly();
        }
    }
}
