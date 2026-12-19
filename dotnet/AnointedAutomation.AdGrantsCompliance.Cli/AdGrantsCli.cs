// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.AdGrantsCompliance.Import;
using AnointedAutomation.AdGrantsCompliance.Reporting;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>The parsed command line of the tool.</summary>
    internal sealed class AdGrantsCliOptions
    {
        /// <summary>The baseline file to read, or null.</summary>
        internal string? BaselinePath { get; set; }

        /// <summary>The least severity that fails the gate: error or warning.</summary>
        internal string FailOn { get; set; } = "error";

        /// <summary>The folder with the CSV exports.</summary>
        internal string? Folder { get; set; }

        /// <summary>The report format: text, markdown, json or sarif.</summary>
        internal string Format { get; set; } = "text";

        /// <summary>True when the usage text was asked for.</summary>
        internal bool Help { get; set; }

        /// <summary>The report type to file name overrides, in the order they were given.</summary>
        internal Dictionary<ReportType, string> Map { get; } = new Dictionary<ReportType, string>();

        /// <summary>The JSON options file to read, or null.</summary>
        internal string? OptionsPath { get; set; }

        /// <summary>The baseline file to write, or null.</summary>
        internal string? WriteBaselinePath { get; set; }
    }

    /// <summary>
    /// The <c>adgrants-lint</c> command: it reads the Google Ads CSV exports of one folder, runs the policy rules and
    /// writes the report as text, Markdown, JSON or SARIF. Exit codes: 0 the gate passed, 1 findings at or above
    /// <c>--fail-on</c>, 2 invalid arguments or a file that cannot be read.
    /// </summary>
    internal static class AdGrantsCli
    {
        /// <summary>The exit code of a folder that passes the gate.</summary>
        internal const int Clean = 0;

        /// <summary>The start of a one-line file failure message.</summary>
        private const string FilePrefix = "The file '";

        /// <summary>The exit code of findings at or above the gate level.</summary>
        internal const int FindingsAtThreshold = 1;

        /// <summary>The command usage text.</summary>
        internal const string Usage =
            "Usage: adgrants-lint <folder> [--format text|markdown|json|sarif] [--fail-on error|warning]\n" +
            "                         [--baseline <file>] [--write-baseline <file>] [--options <file.json>]\n" +
            "                         [--map <Type>=<file>]... [--help]\n" +
            "\n" +
            "Reads the Google Ads CSV exports of one folder, runs the Google Ad Grants policy rules\n" +
            "offline and writes the report to standard output.\n" +
            "\n" +
            "The folder holds these files, matched without regard to case: campaigns.csv (Campaign),\n" +
            "ad-groups.csv (AdGroup), ads.csv (Ad), keywords.csv (Keyword), sitelinks.csv\n" +
            "(SitelinkAsset), conversions.csv (Conversion), monthly.csv (MonthlyAccountStats) and\n" +
            "locations.csv (Location). Other files are ignored, and an absent report is not loaded.\n" +
            "\n" +
            "  --format <name>        text (default), markdown, json or sarif.\n" +
            "  --fail-on <level>      error (default) or warning: the gate fails on that severity or above.\n" +
            "  --baseline <file>      Suppress the findings the baseline file lists.\n" +
            "  --write-baseline <file>  Write the error and warning fingerprints of this run and exit 0.\n" +
            "  --options <file.json>  Read the ComplianceOptions from a JSON file.\n" +
            "  --map <Type>=<file>    Read a report from another file name. Repeat for each report.\n" +
            "  -h, --help             Show this text.\n" +
            "\n" +
            "Exit codes: 0 pass, 1 findings at or above the threshold, 2 invalid arguments, an\n" +
            "unreadable file or an export that cannot be read.\n";

        /// <summary>The exit code of invalid arguments or a file that cannot be read.</summary>
        internal const int UsageError = 2;

        /// <summary>The reports the tool reads, in the order it reads them.</summary>
        private static readonly ReportType[] ReportOrder =
        {
            ReportType.Campaign,
            ReportType.AdGroup,
            ReportType.Ad,
            ReportType.Keyword,
            ReportType.SitelinkAsset,
            ReportType.Conversion,
            ReportType.MonthlyAccountStats,
            ReportType.Location,
        };

        /// <summary>Parses the command line.</summary>
        /// <param name="args">The command line, without the program name. Not null.</param>
        /// <returns>The parsed options, with the default file of each report and the overrides applied.</returns>
        /// <exception cref="ArgumentException">An option is unknown, a value is missing or invalid, or two folders are given.</exception>
        internal static AdGrantsCliOptions Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            AdGrantsCliOptions options = new AdGrantsCliOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (TryParseFlagOption(args, ref i, argument, options))
                {
                    continue;
                }
                if (TryParsePathOption(args, ref i, argument, options))
                {
                    continue;
                }
                if (argument.StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException("The option '" + argument + "' is not known.");
                }
                SetFolder(options, argument);
            }

            ApplyDefaultFiles(options);
            return options;
        }

        /// <summary>Runs the command.</summary>
        /// <param name="args">The command line, without the program name. Not null.</param>
        /// <param name="output">Where the report goes. Not null.</param>
        /// <param name="error">Where an error message goes. Not null.</param>
        /// <returns>0 on pass, 1 on findings at or above the gate, 2 on invalid arguments or an unreadable file.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="AdGrantsCsvException">An export cannot be read. The entry point turns it into exit code 2.</exception>
        internal static Task<int> RunAsync(string[] args, TextWriter output, TextWriter error)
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

            AdGrantsCliOptions? options = ParseOrReport(args, error);
            if (options == null)
            {
                return Task.FromResult(UsageError);
            }

            return Task.FromResult(Run(options, output, error));
        }

        private static void ApplyDefaultFiles(AdGrantsCliOptions options)
        {
            Dictionary<ReportType, string> defaults = DefaultFiles();
            foreach (KeyValuePair<ReportType, string> pair in defaults)
            {
                string? overrideName;
                if (options.Map.TryGetValue(pair.Key, out overrideName))
                {
                    continue;
                }

                options.Map.Add(pair.Key, pair.Value);
            }
        }

        private static int CountFailures(AdGrantsCliOptions options, ComplianceReport report)
        {
            int failures = report.errorCount;
            if (string.Equals(options.FailOn, "warning", StringComparison.Ordinal))
            {
                failures = failures + report.warningCount;
            }

            return failures;
        }

        /// <summary>The default file name of each report, matched without regard to case.</summary>
        /// <returns>The report type to file name map, in read order.</returns>
        private static Dictionary<ReportType, string> DefaultFiles()
        {
            Dictionary<ReportType, string> files = new Dictionary<ReportType, string>();
            files.Add(ReportType.Campaign, "campaigns.csv");
            files.Add(ReportType.AdGroup, "ad-groups.csv");
            files.Add(ReportType.Ad, "ads.csv");
            files.Add(ReportType.Keyword, "keywords.csv");
            files.Add(ReportType.SitelinkAsset, "sitelinks.csv");
            files.Add(ReportType.Conversion, "conversions.csv");
            files.Add(ReportType.MonthlyAccountStats, "monthly.csv");
            files.Add(ReportType.Location, "locations.csv");
            return files;
        }

        /// <summary>Finds the file of one report in the folder.</summary>
        /// <param name="files">The files of the folder.</param>
        /// <param name="name">The file name, or the path, to find.</param>
        /// <returns>The path of the file, or null when the folder does not hold it.</returns>
        private static string? Find(string[] files, string name)
        {
            string wanted = name.Replace('\\', '/');
            if (wanted.IndexOf('/') >= 0)
            {
                for (int i = 0; i < files.Length; i++)
                {
                    if (string.Equals(files[i].Replace('\\', '/'), wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        return files[i];
                    }
                }

                return null;
            }

            for (int i = 0; i < files.Length; i++)
            {
                if (string.Equals(Path.GetFileName(files[i]), wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return files[i];
                }
            }

            return null;
        }

        /// <summary>Writes one invalid-argument message, then the usage, and returns the usage exit code.</summary>
        /// <param name="error">Where the message goes.</param>
        /// <param name="message">The message.</param>
        /// <returns>2, the exit code of invalid arguments.</returns>
        private static int InvalidArguments(TextWriter error, string message)
        {
            error.WriteLine(message);
            error.WriteLine();
            error.Write(Usage);
            return UsageError;
        }

        /// <summary>True when the value names a format.</summary>
        /// <param name="value">The value.</param>
        /// <returns>True for text, markdown, json or sarif.</returns>
        private static bool IsFormat(string value)
        {
            return string.Equals(value, "text", StringComparison.Ordinal)
                || string.Equals(value, "markdown", StringComparison.Ordinal)
                || string.Equals(value, "json", StringComparison.Ordinal)
                || string.Equals(value, "sarif", StringComparison.Ordinal);
        }

        /// <summary>Reads the value of an option.</summary>
        /// <param name="args">The command line.</param>
        /// <param name="index">The index of the option, moved to its value.</param>
        /// <param name="option">The option, for the message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">The option has no value.</exception>
        private static string Next(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException(option + " needs a value.");
            }

            index++;
            string value = args[index];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(option + " needs a value.");
            }

            return value;
        }

        /// <summary>Reads one <c>Type=file</c> pair of <c>--map</c>.</summary>
        /// <param name="value">The pair. Not null.</param>
        /// <param name="options">The options to add the override to.</param>
        /// <exception cref="ArgumentException">The pair has no type, no file, or a type this kit does not read.</exception>
        private static void ParseMap(string value, AdGrantsCliOptions options)
        {
            int separator = value.IndexOf('=');
            if (separator < 0)
            {
                throw new ArgumentException("--map takes <Type>=<file>, for example Campaign=accounts.csv.");
            }

            string typeName = value.Substring(0, separator).Trim();
            string fileName = value.Substring(separator + 1).Trim();
            if (string.IsNullOrWhiteSpace(typeName))
            {
                throw new ArgumentException("--map needs a report type before the equals sign.");
            }
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("--map needs a file name after the equals sign.");
            }

            ReportType report = ParseReportType(typeName);
            if (options.Map.ContainsKey(report))
            {
                options.Map.Remove(report);
            }

            options.Map.Add(report, fileName);
        }

        /// <summary>Reads the options of a JSON file.</summary>
        /// <param name="json">The file text.</param>
        /// <param name="path">The file path, for the message.</param>
        /// <returns>The options.</returns>
        /// <exception cref="ArgumentException">The text is not valid JSON or describes no options.</exception>
        private static ComplianceOptions ParseOptions(string json, string path)
        {
            ComplianceOptions? options;
            try
            {
                options = JsonSerializer.Deserialize<ComplianceOptions>(json);
            }
            catch (JsonException exception)
            {
                LogMessage.Error("AdGrantsCli: could not read the options file '" + path + "'.", exception);
                throw new ArgumentException("The options file '" + path + "' is not valid JSON: " + exception.Message, nameof(json), exception);
            }

            if (options == null)
            {
                throw new ArgumentException("The options file '" + path + "' describes no options.");
            }

            return options;
        }

        private static AdGrantsCliOptions? ParseOrReport(string[] args, TextWriter error)
        {
            try
            {
                return Parse(args);
            }
            catch (ArgumentException exception)
            {
                LogMessage.Warning("AdGrantsCli: invalid arguments.", exception);
                InvalidArguments(error, exception.Message);
                return null;
            }
        }

        /// <summary>Reads a report type name without regard to case.</summary>
        /// <param name="value">The name, for example <c>Campaign</c>.</param>
        /// <returns>The report type.</returns>
        /// <exception cref="ArgumentException">The name is not a report this kit reads.</exception>
        private static ReportType ParseReportType(string value)
        {
            if (string.Equals(value, "Campaign", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.Campaign;
            }
            if (string.Equals(value, "AdGroup", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.AdGroup;
            }
            if (string.Equals(value, "Ad", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.Ad;
            }
            if (string.Equals(value, "Keyword", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.Keyword;
            }
            if (string.Equals(value, "SitelinkAsset", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.SitelinkAsset;
            }
            if (string.Equals(value, "Conversion", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.Conversion;
            }
            if (string.Equals(value, "MonthlyAccountStats", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.MonthlyAccountStats;
            }
            if (string.Equals(value, "Location", StringComparison.OrdinalIgnoreCase))
            {
                return ReportType.Location;
            }

            throw new ArgumentException("The report type '" + value + "' is not one this kit reads.");
        }

        /// <summary>Reads one file, logs a failure with its path and writes one line to the error writer.</summary>
        /// <param name="path">The file to read.</param>
        /// <param name="error">Where the one-line failure message goes.</param>
        /// <returns>The text of the file, or null when it cannot be read.</returns>
        private static string? ReadFile(string path, TextWriter error)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException exception)
            {
                LogMessage.Error("AdGrantsCli: could not read '" + path + "'.", exception);
                error.WriteLine(FilePrefix + path + "' could not be read. Check the file and run the command again.");
                return null;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Error("AdGrantsCli: could not read '" + path + "'.", exception);
                error.WriteLine(FilePrefix + path + "' could not be read. Check the file and run the command again.");
                return null;
            }
        }

        private static ComplianceOptions? ReadLinterOptions(AdGrantsCliOptions options, TextWriter error)
        {
            ComplianceOptions linterOptions = new ComplianceOptions();
            if (options.OptionsPath == null)
            {
                return linterOptions;
            }

            string? json = ReadFile(options.OptionsPath, error);
            if (json == null)
            {
                return null;
            }

            try
            {
                return ParseOptions(json, options.OptionsPath);
            }
            catch (ArgumentException exception)
            {
                LogMessage.Error("AdGrantsCli: the options file is not valid.", exception);
                error.WriteLine(exception.Message);
                return null;
            }
        }

        private static ReportSet? ReadReports(string folder, AdGrantsCliOptions options, TextWriter error)
        {
            string[] files = Directory.GetFiles(folder);
            ReportSet reports = new ReportSet();
            for (int i = 0; i < ReportOrder.Length; i++)
            {
                ReportType reportType = ReportOrder[i];
                string name = options.Map[reportType];
                string? path = Find(files, name);
                if (path == null)
                {
                    continue;
                }

                string? csv = ReadFile(path, error);
                if (csv == null)
                {
                    return null;
                }

                reports.Add(reportType, csv);
            }

            return reports;
        }

        /// <summary>Renders a report in the chosen format.</summary>
        /// <param name="format">text, markdown, json or sarif.</param>
        /// <param name="report">The report.</param>
        /// <param name="rules">The rules that ran.</param>
        /// <returns>The report as text.</returns>
        private static string Render(string format, ComplianceReport report, IReadOnlyList<AdGrantsRule> rules)
        {
            if (string.Equals(format, "markdown", StringComparison.Ordinal))
            {
                return MarkdownRenderer.Render(report, rules);
            }
            if (string.Equals(format, "json", StringComparison.Ordinal))
            {
                return ComplianceReportWriter.ToJson(report);
            }
            if (string.Equals(format, "sarif", StringComparison.Ordinal))
            {
                return SarifRenderer.Render(report, rules);
            }

            return TextRenderer.Render(report, rules);
        }

        private static int Run(AdGrantsCliOptions options, TextWriter output, TextWriter error)
        {
            if (options.Help)
            {
                output.Write(Usage);
                return Clean;
            }
            string? folder = options.Folder;
            if (folder == null)
            {
                return InvalidArguments(error, "A folder of CSV exports is required.");
            }
            if (!Directory.Exists(folder))
            {
                return InvalidArguments(error, "The folder '" + folder + "' does not exist.");
            }

            ReportSet? reports = ReadReports(folder, options, error);
            if (reports == null)
            {
                return UsageError;
            }
            ComplianceOptions? linterOptions = ReadLinterOptions(options, error);
            if (linterOptions == null)
            {
                return UsageError;
            }

            linterOptions.clock = TimeProvider.System;
            ComplianceLinter linter;
            ComplianceReport report;
            try
            {
                linter = new ComplianceLinter(linterOptions);
                report = linter.Run(SnapshotBuilder.FromReports(reports));
            }
            catch (ArgumentException exception)
            {
                LogMessage.Error("AdGrantsCli: the account cannot be checked.", exception);
                error.WriteLine(exception.Message);
                return UsageError;
            }

            if (options.WriteBaselinePath != null)
            {
                return WriteBaselineResult(options.WriteBaselinePath, report, output, error);
            }

            int suppressed = 0;
            if (!TryApplyBaseline(options, ref report, out suppressed, error))
            {
                return UsageError;
            }

            output.Write(Render(options.Format, report, linter.Rules));
            WriteSuppressedNotice(options, suppressed, output);
            int failures = CountFailures(options, report);
            if (failures > 0)
            {
                return FindingsAtThreshold;
            }

            return Clean;
        }

        private static void SetFolder(AdGrantsCliOptions options, string argument)
        {
            if (options.Folder != null)
            {
                throw new ArgumentException("Only one folder can be checked at a time.");
            }

            options.Folder = argument;
        }

        private static bool TryApplyBaseline(AdGrantsCliOptions options, ref ComplianceReport report, out int suppressed, TextWriter error)
        {
            suppressed = 0;
            if (options.BaselinePath == null)
            {
                return true;
            }

            string? json = ReadFile(options.BaselinePath, error);
            if (json == null)
            {
                return false;
            }

            Baseline baseline;
            try
            {
                baseline = Baseline.Parse(json);
            }
            catch (ArgumentException exception)
            {
                LogMessage.Error("AdGrantsCli: the baseline file is not valid.", exception);
                error.WriteLine(exception.Message);
                return false;
            }
            catch (JsonException exception)
            {
                LogMessage.Error("AdGrantsCli: could not read the baseline file '" + options.BaselinePath + "'.", exception);
                error.WriteLine("The baseline file '" + options.BaselinePath + "' is not valid JSON: " + exception.Message);
                return false;
            }

            report = baseline.Apply(report, out suppressed);
            return true;
        }

        private static bool TryParseFlagOption(string[] args, ref int index, string argument, AdGrantsCliOptions options)
        {
            if (string.Equals(argument, "-h", StringComparison.Ordinal)
                || string.Equals(argument, "--help", StringComparison.Ordinal))
            {
                options.Help = true;
                return true;
            }
            if (string.Equals(argument, "--format", StringComparison.Ordinal))
            {
                string value = Next(args, ref index, argument);
                if (!IsFormat(value))
                {
                    throw new ArgumentException("--format takes text, markdown, json or sarif.");
                }
                options.Format = value;
                return true;
            }
            if (string.Equals(argument, "--fail-on", StringComparison.Ordinal))
            {
                string value = Next(args, ref index, argument);
                if (!string.Equals(value, "error", StringComparison.Ordinal)
                    && !string.Equals(value, "warning", StringComparison.Ordinal))
                {
                    throw new ArgumentException("--fail-on takes error or warning.");
                }
                options.FailOn = value;
                return true;
            }

            return false;
        }

        private static bool TryParsePathOption(string[] args, ref int index, string argument, AdGrantsCliOptions options)
        {
            if (string.Equals(argument, "--baseline", StringComparison.Ordinal))
            {
                options.BaselinePath = Next(args, ref index, argument);
                return true;
            }
            if (string.Equals(argument, "--write-baseline", StringComparison.Ordinal))
            {
                options.WriteBaselinePath = Next(args, ref index, argument);
                return true;
            }
            if (string.Equals(argument, "--options", StringComparison.Ordinal))
            {
                options.OptionsPath = Next(args, ref index, argument);
                return true;
            }
            if (string.Equals(argument, "--map", StringComparison.Ordinal))
            {
                ParseMap(Next(args, ref index, argument), options);
                return true;
            }

            return false;
        }

        /// <summary>Writes the baseline of a report.</summary>
        /// <param name="path">The file to write.</param>
        /// <param name="report">The report.</param>
        /// <param name="error">Where the one-line failure message goes.</param>
        /// <returns>Null on success, or the message of the failure.</returns>
        private static string? WriteBaseline(string path, ComplianceReport report, TextWriter error)
        {
            try
            {
                File.WriteAllText(path, Baseline.Write(report));
                return null;
            }
            catch (IOException exception)
            {
                LogMessage.Error("AdGrantsCli: could not write '" + path + "'.", exception);
                error.WriteLine(FilePrefix + path + "' could not be written. Check the folder and run the command again.");
                return exception.Message;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Error("AdGrantsCli: could not write '" + path + "'.", exception);
                error.WriteLine(FilePrefix + path + "' could not be written. Check the folder and run the command again.");
                return exception.Message;
            }
        }

        private static int WriteBaselineResult(string path, ComplianceReport report, TextWriter output, TextWriter error)
        {
            string? failure = WriteBaseline(path, report, error);
            if (failure != null)
            {
                return UsageError;
            }

            output.WriteLine("Wrote the baseline to '" + path + "'.");
            return Clean;
        }

        private static void WriteSuppressedNotice(AdGrantsCliOptions options, int suppressed, TextWriter output)
        {
            if (suppressed <= 0)
            {
                return;
            }
            if (string.Equals(options.Format, "json", StringComparison.Ordinal)
                || string.Equals(options.Format, "sarif", StringComparison.Ordinal))
            {
                return;
            }

            output.WriteLine(suppressed + " known finding(s) suppressed by the baseline.");
        }
    }
}
