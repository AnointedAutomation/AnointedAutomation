// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Runs the Anointed rules over a solution or a project from the command line, prints a summary, writes the JSON
    /// and SARIF files, compares with a baseline and decides the exit code. Nothing leaves the machine and no
    /// workflow is involved: a local hook or a cloud session can gate on the exit code instead of a GitHub job.
    /// </summary>
    internal static class AnalyzerCli
    {
        /// <summary>
        /// The exit code of a run with findings (or new findings).
        /// </summary>
        public const int AnalyzerFindingsExitCode = 1;

        /// <summary>
        /// The version the tool reports.
        /// </summary>
        public const string AnalyzerToolVersion = "1.0.0";

        /// <summary>
        /// The exit code of a usage error.
        /// </summary>
        public const int AnalyzerUsageExitCode = 2;

        private const string BaselineLogPrefix = "anointed-analyze: the baseline '";
        private const string BaselineReadSuffix = "' could not be read.";
        private const string CouldNotBeLoadedSuffix = "' could not be loaded.";

        /// <summary>
        /// The exit code of a run where no project could be loaded.
        /// </summary>
        public const int LoadExitCode = 3;

        private const string LoadPrefix = "anointed-analyze: '";
        private const string ReportJsonSuffix = "' could not be written (json '";
        private const string ReportPrefix = "anointed-analyze: a report of '";
        private const string ReportSarifSuffix = "', sarif '";

        /// <summary>
        /// The exit code of a run with no finding (or no new finding).
        /// </summary>
        public const int SuccessExitCode = 0;

        /// <summary>
        /// Runs the command.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and load errors go.</param>
        /// <param name="cancellationToken">The token that stops the run.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        public static Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken)
        {
            return RunAsync(args, output, error, new MsBuildProjectLoader(), cancellationToken);
        }

        /// <summary>
        /// Runs the command over a chosen loader, so a test can supply its own projects.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and load errors go.</param>
        /// <param name="loader">The project loader.</param>
        /// <param name="cancellationToken">The token that stops the run.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static async Task<int> RunAsync(
            string[] args,
            TextWriter output,
            TextWriter error,
            IProjectLoader loader,
            CancellationToken cancellationToken)
        {
            ValidateArguments(args, output, error, loader);
            if (args.Length == 1 && IsHelp(args[0]))
            {
                await output.WriteLineAsync(Usage().AsMemory(), cancellationToken).ConfigureAwait(false);
                return SuccessExitCode;
            }

            if (!TryReadCommand(args, error, out AnalyzeCommand? command) || command == null)
            {
                return AnalyzerUsageExitCode;
            }

            string fullPath = Path.GetFullPath(command.Path);
            if (!File.Exists(fullPath))
            {
                await WriteUsageErrorAsync(error, "The path does not exist: " + command.Path, cancellationToken).ConfigureAwait(false);
                return AnalyzerUsageExitCode;
            }

            Baseline? baseline = ReadBaseline(command, error);
            if (baseline == null && command.BaselinePath != null)
            {
                return AnalyzerUsageExitCode;
            }

            ProjectLoadResult loaded = await LoadAsync(command, fullPath, error, loader, cancellationToken).ConfigureAwait(false);
            await WriteLoadFailuresAsync(error, loaded.Failures, cancellationToken).ConfigureAwait(false);
            if (loaded.Projects.Count == 0)
            {
                LogMessage.Error("anointed-analyze: no project of '" + command.Path + "' could be loaded.");
                await error.WriteLineAsync(("No project could be loaded from " + command.Path + ".").AsMemory(), cancellationToken).ConfigureAwait(false);
                return LoadExitCode;
            }

            return await AnalyzeLoadedAsync(command, fullPath, loaded, baseline, output, error, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// The usage text.
        /// </summary>
        /// <returns>The help text.</returns>
        public static string Usage()
        {
            return "anointed-analyze <path to .sln, .slnx or .csproj> [--rules AA0001,AA0007] [--severity warning|error] "
                + "[--baseline <file>] [--write-baseline <file>] [--json <file>] [--sarif <file>] [--exclude <glob>]..."
                + Environment.NewLine
                + "The path is required. Exit codes: 0 no (new) findings, 1 findings, 2 usage error, 3 no project loaded."
                + Environment.NewLine
                + "The rules run locally over the checkout: adding the analyzer package is not needed and nothing is sent anywhere.";
        }

        /// <summary>
        /// Analyzes the loaded projects, writes the reports and the baseline and decides the exit code.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="fullPath">The full path of the target.</param>
        /// <param name="loaded">The loaded projects.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where the failures go.</param>
        /// <param name="cancellationToken">The token that stops the analysis.</param>
        /// <returns>The exit code.</returns>
        private static async Task<int> AnalyzeLoadedAsync(
            AnalyzeCommand command,
            string fullPath,
            ProjectLoadResult loaded,
            Baseline? baseline,
            TextWriter output,
            TextWriter error,
            CancellationToken cancellationToken)
        {
            ImmutableArray<DiagnosticAnalyzer> analyzers = AnalyzerCatalog.Select(
                AnalyzerCatalog.CreateAnalyzers(),
                command.RuleIds);
            List<GlobPattern> excludes = ParseExcludes(command.Excludes);
            string? root = Path.GetDirectoryName(fullPath);
            if (root == null)
            {
                root = string.Empty;
            }

            List<string> analysisFailures = new List<string>();
            AnalysisOptions options = new AnalysisOptions(
                excludes,
                root,
                command.MinimumSeverity,
                AnalysisEngine.DefaultProjectTimeout);
            List<Finding> findings = await AnalysisEngine.RunAsync(
                loaded.Projects,
                analyzers,
                options,
                analysisFailures,
                cancellationToken).ConfigureAwait(false);
            await WriteAnalysisFailuresAsync(error, analysisFailures, cancellationToken).ConfigureAwait(false);

            // The reports hold what the run reports, which with a baseline is the new findings, so a gate that uploads
            // the SARIF file shows exactly the breaks it failed on. The baseline file itself always holds every finding.
            List<Finding> reported = baseline == null ? findings : baseline.NewFindings(findings);
            if (!WriteReports(command, reported, analyzers, error))
            {
                return AnalyzerUsageExitCode;
            }

            return await FinishAsync(command, loaded, findings, reported, baseline, output, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Writes a count with its singular or plural noun.
        /// </summary>
        /// <param name="count">The count.</param>
        /// <param name="noun">The noun.</param>
        /// <returns>The text.</returns>
        private static string CountText(int count, string noun)
        {
            return count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }

        /// <summary>
        /// Counts the distinct files a finding list names.
        /// </summary>
        /// <param name="findings">The findings.</param>
        /// <returns>The number of distinct paths.</returns>
        private static int DistinctFiles(IReadOnlyList<Finding> findings)
        {
            return new HashSet<string>(findings.Select(finding => finding.Path), StringComparer.Ordinal).Count;
        }

        /// <summary>
        /// Writes the baseline when asked and the summary, then decides the exit code.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="loaded">The loaded projects.</param>
        /// <param name="findings">Every finding.</param>
        /// <param name="reported">The findings that decide the exit code.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="cancellationToken">The token that stops the writes.</param>
        /// <returns>The exit code.</returns>
        private static async Task<int> FinishAsync(
            AnalyzeCommand command,
            ProjectLoadResult loaded,
            IReadOnlyList<Finding> findings,
            IReadOnlyList<Finding> reported,
            Baseline? baseline,
            TextWriter output,
            CancellationToken cancellationToken)
        {
            if (command.WriteBaselinePath != null)
            {
                Baseline.Write(command.WriteBaselinePath, findings, AnalyzerToolVersion);
                string written = "Baseline written: " + command.WriteBaselinePath + " (" + findings.Count + " findings)";
                await output.WriteLineAsync(written.AsMemory(), cancellationToken).ConfigureAwait(false);
            }

            await WriteSummaryAsync(output, command, loaded, findings, reported, baseline, cancellationToken)
                .ConfigureAwait(false);
            if (command.WriteBaselinePath != null)
            {
                return SuccessExitCode;
            }

            return reported.Count == 0 ? SuccessExitCode : AnalyzerFindingsExitCode;
        }

        /// <summary>
        /// Decides whether an argument asks for the usage text.
        /// </summary>
        /// <param name="argument">The argument.</param>
        /// <returns>True for --help, -h or help.</returns>
        private static bool IsHelp(string argument)
        {
            return string.Equals(argument, "--help", StringComparison.Ordinal)
                || string.Equals(argument, "-h", StringComparison.Ordinal)
                || string.Equals(argument, "help", StringComparison.Ordinal);
        }

        /// <summary>
        /// Loads the projects and reports every project that could not be loaded.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="fullPath">The full path of the target.</param>
        /// <param name="error">Where the failures go.</param>
        /// <param name="loader">The project loader.</param>
        /// <param name="cancellationToken">The token that stops the load.</param>
        /// <returns>The loaded projects.</returns>
        private static async Task<ProjectLoadResult> LoadAsync(
            AnalyzeCommand command,
            string fullPath,
            TextWriter error,
            IProjectLoader loader,
            CancellationToken cancellationToken)
        {
            ProjectLoadResult loaded;
            try
            {
                loaded = await loader.LoadAsync(fullPath, cancellationToken).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(LoadPrefix + command.Path + CouldNotBeLoadedSuffix, ex);
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (IOException ex)
            {
                LogMessage.Error(LoadPrefix + command.Path + CouldNotBeLoadedSuffix, ex);
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Error(LoadPrefix + command.Path + CouldNotBeLoadedSuffix, ex);
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(LoadPrefix + command.Path + CouldNotBeLoadedSuffix, ex);
                return ReportLoadFailure(command.Path, error, ex);
            }

            return loaded;
        }

        /// <summary>
        /// Parses the exclude globs.
        /// </summary>
        /// <param name="globs">The glob texts.</param>
        /// <returns>The patterns.</returns>
        private static List<GlobPattern> ParseExcludes(IReadOnlyList<string> globs)
        {
            List<GlobPattern> excludes = new List<GlobPattern>();
            foreach (string glob in globs)
            {
                excludes.Add(GlobPattern.Parse(glob));
            }

            return excludes;
        }

        /// <summary>
        /// Reads the baseline when the command names one. A missing or unreadable baseline is a usage error, never an
        /// empty backlog, so a typo cannot make every finding look new or old.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="error">Where the error goes.</param>
        /// <returns>The baseline, or null when none was named or it could not be read.</returns>
        private static Baseline? ReadBaseline(AnalyzeCommand command, TextWriter error)
        {
            if (command.BaselinePath == null)
            {
                return null;
            }

            if (!File.Exists(command.BaselinePath))
            {
                LogMessage.Warning(BaselineLogPrefix + command.BaselinePath + "' does not exist.");
                error.WriteLine("The baseline file does not exist: " + command.BaselinePath + ". Create it with --write-baseline.");
                return null;
            }

            try
            {
                return Baseline.Load(command.BaselinePath);
            }
            catch (IOException ex)
            {
                LogMessage.Error(BaselineLogPrefix + command.BaselinePath + BaselineReadSuffix, ex);
                return ReportBaselineReadFailure(error, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(BaselineLogPrefix + command.BaselinePath + BaselineReadSuffix, ex);
                return ReportBaselineReadFailure(error, ex);
            }
            catch (System.Text.Json.JsonException ex)
            {
                LogMessage.Error(BaselineLogPrefix + command.BaselinePath + BaselineReadSuffix, ex);
                return ReportBaselineReadFailure(error, ex);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(BaselineLogPrefix + command.BaselinePath + BaselineReadSuffix, ex);
                return ReportBaselineReadFailure(error, ex);
            }
        }

        /// <summary>
        /// Tells the user on the error stream that the baseline could not be read, and reports no baseline so the run
        /// proceeds without one.
        /// </summary>
        /// <param name="error">Where the error goes.</param>
        /// <param name="ex">The exception that stopped the read.</param>
        /// <returns>Null, so the run proceeds without a baseline.</returns>
        private static Baseline? ReportBaselineReadFailure(TextWriter error, Exception ex)
        {
            error.WriteLine("The baseline could not be read: " + ex.Message);
            return null;
        }

        /// <summary>
        /// Builds the log message for a report that could not be written.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <returns>The message.</returns>
        private static string ReportError(AnalyzeCommand command)
        {
            return ReportPrefix + command.Path + ReportJsonSuffix + command.JsonPath
                + ReportSarifSuffix + command.SarifPath + "').";
        }

        /// <summary>
        /// Tells the user on the error stream that the target could not be loaded, and reports a failed load result so
        /// the run reports the failure and continues with what it could load.
        /// </summary>
        /// <param name="path">The target path.</param>
        /// <param name="error">Where the error goes.</param>
        /// <param name="ex">The exception that stopped the load.</param>
        /// <returns>The failed load result.</returns>
        private static ProjectLoadResult ReportLoadFailure(string path, TextWriter error, Exception ex)
        {
            error.WriteLine("The target could not be loaded: " + ex.Message);
            ProjectLoadResult failed = new ProjectLoadResult();
            failed.Failures.Add(path + ": " + ex.Message);
            return failed;
        }

        /// <summary>
        /// Tells the user on the error stream that a report file could not be written, and reports that the reports
        /// could not all be written.
        /// </summary>
        /// <param name="error">Where the error goes.</param>
        /// <param name="ex">The exception that stopped the write.</param>
        /// <returns>False, so the run returns the usage exit code.</returns>
        private static bool ReportWriteFailure(TextWriter error, Exception ex)
        {
            error.WriteLine("A report file could not be written: " + ex.Message);
            return false;
        }

        /// <summary>
        /// Lists the files with the most findings, at most 20, most findings first and ties by path.
        /// </summary>
        /// <param name="findings">The findings.</param>
        /// <returns>The file counts.</returns>
        private static List<KeyValuePair<string, int>> TopFiles(IReadOnlyList<Finding> findings)
        {
            List<KeyValuePair<string, int>> files = findings
                .GroupBy(finding => finding.Path.Length == 0 ? "(no file)" : finding.Path, StringComparer.Ordinal)
                .Select(group => new KeyValuePair<string, int>(group.Key, group.Count()))
                .ToList();
            files.Sort((left, right) =>
            {
                int result = right.Value.CompareTo(left.Value);
                return result != 0 ? result : string.CompareOrdinal(left.Key, right.Key);
            });

            return files.Count > 20 ? files.GetRange(0, 20) : files;
        }

        /// <summary>
        /// Reads the arguments into a command, or writes the usage error.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <param name="error">Where the usage error goes.</param>
        /// <param name="command">The parsed command.</param>
        /// <returns>True when the arguments name a valid run.</returns>
        private static bool TryReadCommand(string[] args, TextWriter error, out AnalyzeCommand? command)
        {
            command = null;
            if (!AnalyzeCommand.TryParse(args, out AnalyzeCommand? parsed, out string? usageError) || parsed == null)
            {
                error.WriteLine(usageError);
                error.WriteLine(Usage());
                return false;
            }

            command = parsed;
            return true;
        }

        /// <summary>
        /// Refuses a null argument before the run touches it.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and load errors go.</param>
        /// <param name="loader">The project loader.</param>
        private static void ValidateArguments(string[] args, TextWriter output, TextWriter error, IProjectLoader loader)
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

            if (loader == null)
            {
                throw new ArgumentNullException(nameof(loader));
            }
        }

        /// <summary>
        /// Writes a project analysis failure per line on the error stream.
        /// </summary>
        /// <param name="error">Where the failures go.</param>
        /// <param name="failures">The failure texts.</param>
        /// <param name="cancellationToken">The token that stops the writes.</param>
        private static async Task WriteAnalysisFailuresAsync(
            TextWriter error,
            IReadOnlyList<string> failures,
            CancellationToken cancellationToken)
        {
            foreach (string failure in failures)
            {
                string line = "A project could not be analyzed: " + failure;
                await error.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Writes a project load failure per line on the error stream.
        /// </summary>
        /// <param name="error">Where the failures go.</param>
        /// <param name="failures">The failure texts.</param>
        /// <param name="cancellationToken">The token that stops the writes.</param>
        private static async Task WriteLoadFailuresAsync(
            TextWriter error,
            IReadOnlyList<string> failures,
            CancellationToken cancellationToken)
        {
            foreach (string failure in failures)
            {
                string line = "A project could not be loaded: " + failure;
                await error.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Writes a file, creating its folder.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="text">The contents.</param>
        private static void WriteReportFile(string path, string text)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (directory != null)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, text);
        }

        /// <summary>
        /// Writes the JSON and SARIF files the command names.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="findings">The findings to report.</param>
        /// <param name="analyzers">The selected analyzers.</param>
        /// <param name="error">Where a write error goes.</param>
        /// <returns>True when every file was written.</returns>
        private static bool WriteReports(
            AnalyzeCommand command,
            IReadOnlyList<Finding> findings,
            ImmutableArray<DiagnosticAnalyzer> analyzers,
            TextWriter error)
        {
            try
            {
                if (command.JsonPath != null)
                {
                    WriteReportFile(command.JsonPath, JsonReport.Write(findings));
                }

                if (command.SarifPath != null)
                {
                    WriteReportFile(command.SarifPath, SarifReport.Write(findings, AnalyzerCatalog.DescribeRules(analyzers), AnalyzerToolVersion));
                }
            }
            catch (IOException ex)
            {
                LogMessage.Error(ReportError(command), ex);
                return ReportWriteFailure(error, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(ReportError(command), ex);
                return ReportWriteFailure(error, ex);
            }
            catch (NotSupportedException ex)
            {
                LogMessage.Error(ReportError(command), ex);
                return ReportWriteFailure(error, ex);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(ReportError(command), ex);
                return ReportWriteFailure(error, ex);
            }

            return true;
        }

        /// <summary>
        /// Writes the summary: one line per rule, then the top 20 files by count, then the total.
        /// </summary>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="command">The command.</param>
        /// <param name="loaded">The loaded projects.</param>
        /// <param name="findings">Every finding.</param>
        /// <param name="reported">The findings that decide the exit code.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <param name="cancellationToken">The token that stops the writes.</param>
        private static async Task WriteSummaryAsync(
            TextWriter output,
            AnalyzeCommand command,
            ProjectLoadResult loaded,
            IReadOnlyList<Finding> findings,
            IReadOnlyList<Finding> reported,
            Baseline? baseline,
            CancellationToken cancellationToken)
        {
            string header = "anointed-analyze " + AnalyzerToolVersion + ": " + command.Path;
            await output.WriteLineAsync(header.AsMemory(), cancellationToken).ConfigureAwait(false);
            string projects = "Projects: " + loaded.Projects.Count
                + (loaded.Failures.Count == 0 ? string.Empty : " (" + loaded.Failures.Count + " skipped)")
                + ".";
            await output.WriteLineAsync(projects.AsMemory(), cancellationToken).ConfigureAwait(false);

            List<string> rules = new List<string>();
            Dictionary<string, RuleCount> counts = new Dictionary<string, RuleCount>(StringComparer.Ordinal);
            foreach (Finding finding in reported)
            {
                if (!counts.ContainsKey(finding.RuleId))
                {
                    rules.Add(finding.RuleId);
                    counts.Add(finding.RuleId, new RuleCount());
                }

                counts[finding.RuleId].Add(finding.Path);
            }

            rules.Sort(string.CompareOrdinal);
            foreach (string rule in rules)
            {
                RuleCount count = counts[rule];
                string line = rule + " " + CountText(count.Findings, "finding") + " in " + CountText(count.Files, "file");
                await output.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            }

            if (rules.Count == 0)
            {
                string empty = baseline == null ? "No findings." : "No new findings.";
                await output.WriteLineAsync(empty.AsMemory(), cancellationToken).ConfigureAwait(false);
            }

            if (reported.Count > 0)
            {
                await output.WriteLineAsync(ReadOnlyMemory<char>.Empty, cancellationToken).ConfigureAwait(false);
                await output.WriteLineAsync("Top files:".AsMemory(), cancellationToken).ConfigureAwait(false);
                foreach (KeyValuePair<string, int> file in TopFiles(reported))
                {
                    string line = file.Value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4) + "  " + file.Key;
                    await output.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
                }
            }

            if (baseline != null)
            {
                await output.WriteLineAsync(ReadOnlyMemory<char>.Empty, cancellationToken).ConfigureAwait(false);
                string summary = "Baseline: " + findings.Count + " findings, " + (findings.Count - reported.Count)
                    + " known, " + reported.Count + " new.";
                await output.WriteLineAsync(summary.AsMemory(), cancellationToken).ConfigureAwait(false);
            }

            string total = "Total: " + CountText(reported.Count, "finding") + " in " + CountText(DistinctFiles(reported), "file") + ".";
            await output.WriteLineAsync(total.AsMemory(), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Writes a usage error and the usage text.
        /// </summary>
        /// <param name="error">Where the error goes.</param>
        /// <param name="message">The error message.</param>
        /// <param name="cancellationToken">The token that stops the writes.</param>
        private static async Task WriteUsageErrorAsync(TextWriter error, string message, CancellationToken cancellationToken)
        {
            await error.WriteLineAsync(message.AsMemory(), cancellationToken).ConfigureAwait(false);
            await error.WriteLineAsync(Usage().AsMemory(), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// The findings and files of one rule, for one summary line.
        /// </summary>
        private sealed class RuleCount
        {
            private readonly HashSet<string> files = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Gets the distinct file count.
            /// </summary>
            public int Files => files.Count;

            /// <summary>
            /// Gets the finding count.
            /// </summary>
            public int Findings { get; private set; }

            /// <summary>
            /// Adds a finding.
            /// </summary>
            /// <param name="path">The path of the file it sits in.</param>
            public void Add(string path)
            {
                Findings++;
                files.Add(path);
            }
        }
    }
}
