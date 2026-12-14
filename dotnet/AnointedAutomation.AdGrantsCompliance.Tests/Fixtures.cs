// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>Finds the committed CSV fixtures and builds a snapshot from them.</summary>
    internal static class Fixtures
    {
        /// <summary>The folder with the seven exports.</summary>
        internal static string ExportDirectory
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Fixtures", "exports"); }
        }

        /// <summary>Reads one export of the fixture folder.</summary>
        /// <param name="name">The file name, for example <c>campaigns.csv</c>.</param>
        /// <returns>The file text.</returns>
        internal static string Read(string name)
        {
            return File.ReadAllText(Path.Combine(ExportDirectory, name));
        }

        /// <summary>Builds the snapshot of the fixture folder.</summary>
        /// <returns>The snapshot.</returns>
        internal static AccountSnapshot Snapshot()
        {
            return new AccountSnapshotBuilder()
                .AddCampaignsCsv(Read("campaigns.csv"))
                .AddAdGroupsCsv(Read("ad-groups.csv"))
                .AddAdsCsv(Read("ads.csv"))
                .AddKeywordsCsv(Read("keywords.csv"))
                .AddLocationsCsv(Read("locations.csv"))
                .AddSitelinksCsv(Read("sitelinks.csv"))
                .AddPerformanceCsv(Read("performance.csv"))
                .Build();
        }
    }
}
