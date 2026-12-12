// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>
    /// The <c>anointed-adgrants</c> command: it reads the seven Google Ads CSV exports from one folder, runs the policy
    /// rules and writes the report. Exit codes: 0 the gate passed, 1 the gate failed, 2 invalid arguments or an export
    /// that cannot be read.
    /// </summary>
    internal static class AdGrantsCli
    {
        /// <summary>The command usage text.</summary>
        internal const string Usage =
            "Usage: anointed-adgrants --dir <folder> [--json] [--fail-on error|warning|none]\n" +
            "\n" +
            "Reads campaigns.csv, ad-groups.csv, ads.csv, keywords.csv, locations.csv, sitelinks.csv and\n" +
            "performance.csv from the folder and writes a Google Ad Grants compliance report.\n" +
            "\n" +
            "  --dir <folder>     The folder with the CSV exports. Required.\n" +
            "  --json             Write JSON instead of text.\n" +
            "  --fail-on <level>  error (default), warning or none: the gate fails on that severity or above.\n" +
            "  --help             Show this text.\n" +
            "\n" +
            "Exit codes: 0 pass, 1 gate failure, 2 invalid arguments or an unreadable export.\n";

        /// <summary>Runs the command.</summary>
        /// <param name="args">The command line, without the program name. Not null.</param>
        /// <param name="output">Where the report goes. Not null.</param>
        /// <param name="error">Where an error message goes. Not null.</param>
        /// <returns>0 on pass, 1 on gate failure, 2 on invalid arguments or an unreadable export.</returns>
        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }
            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            string? directory = null;
            bool json = false;
            string failOn = "error";
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--help", StringComparison.Ordinal)
                    || string.Equals(argument, "-h", StringComparison.Ordinal))
                {
                    output.Write(Usage);
                    return 0;
                }
                if (string.Equals(argument, "--json", StringComparison.Ordinal))
                {
                    json = true;
                    continue;
                }
                if (string.Equals(argument, "--dir", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        return InvalidArguments(error, "--dir needs a folder.");
                    }
                    directory = args[i + 1];
                    i++;
                    continue;
                }
                if (string.Equals(argument, "--fail-on", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        return InvalidArguments(error, "--fail-on needs error, warning or none.");
                    }
                    failOn = args[i + 1];
                    i++;
                    if (!IsGateLevel(failOn))
                    {
                        return InvalidArguments(error, "--fail-on takes error, warning or none.");
                    }
                    continue;
                }

                return InvalidArguments(error, "The argument '" + argument + "' is not known.");
            }

            if (string.IsNullOrWhiteSpace(directory))
            {
                return InvalidArguments(error, "--dir is required.");
            }

            string[] names =
            {
                "campaigns.csv",
                "ad-groups.csv",
                "ads.csv",
                "keywords.csv",
                "locations.csv",
                "sitelinks.csv",
                "performance.csv",
            };
            for (int i = 0; i < names.Length; i++)
            {
                string path = Path.Combine(directory, names[i]);
                if (File.Exists(path) || Directory.Exists(path))
                {
                    continue;
                }

                // All seven exports are required, so a missing one is named here with the next step, instead of arriving
                // as the file exception the read would throw.
                error.WriteLine(
                    "The file '" + path + "' is missing. Download every Google Ads export into the folder and run the command again.");
                return 2;
            }

            AccountSnapshotBuilder builder = new AccountSnapshotBuilder();
            builder
                .AddCampaignsCsv(File.ReadAllText(Path.Combine(directory, names[0])))
                .AddAdGroupsCsv(File.ReadAllText(Path.Combine(directory, names[1])))
                .AddAdsCsv(File.ReadAllText(Path.Combine(directory, names[2])))
                .AddKeywordsCsv(File.ReadAllText(Path.Combine(directory, names[3])))
                .AddLocationsCsv(File.ReadAllText(Path.Combine(directory, names[4])))
                .AddSitelinksCsv(File.ReadAllText(Path.Combine(directory, names[5])))
                .AddPerformanceCsv(File.ReadAllText(Path.Combine(directory, names[6])));

            AccountSnapshot snapshot = builder.Build();
            ComplianceOptions options = new ComplianceOptions { clock = TimeProvider.System };
            ComplianceReport report = new ComplianceLinter(options).Run(snapshot);
            output.Write(json ? ComplianceReportWriter.ToJson(report) : ComplianceReportWriter.ToText(report));

            int failures = report.errorCount;
            if (string.Equals(failOn, "warning", StringComparison.Ordinal))
            {
                failures = failures + report.warningCount;
            }
            if (string.Equals(failOn, "none", StringComparison.Ordinal))
            {
                failures = 0;
            }

            return failures > 0 ? 1 : 0;
        }

        private static bool IsGateLevel(string value)
        {
            return string.Equals(value, "error", StringComparison.Ordinal)
                || string.Equals(value, "warning", StringComparison.Ordinal)
                || string.Equals(value, "none", StringComparison.Ordinal);
        }

        private static int InvalidArguments(TextWriter error, string message)
        {
            error.WriteLine(message);
            error.Write(Usage);
            return 2;
        }
    }
}
