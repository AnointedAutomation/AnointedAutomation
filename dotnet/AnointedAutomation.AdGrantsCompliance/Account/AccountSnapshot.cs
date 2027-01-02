// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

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
