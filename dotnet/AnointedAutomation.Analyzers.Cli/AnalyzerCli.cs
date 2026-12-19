// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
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
        public const int FindingsExitCode = 1;

        /// <summary>
        /// The exit code of a run where no project could be loaded.
        /// </summary>
        public const int LoadExitCode = 3;
        /// <summary>
        /// The exit code of a run with no finding (or no new finding).
        /// </summary>
        public const int SuccessExitCode = 0;

        /// <summary>
        /// The version the tool reports.
        /// </summary>
        public const string ToolVersion = "1.0.0";

        /// <summary>
        /// The exit code of a usage error.
        /// </summary>
        public const int UsageExitCode = 2;

        /// <summary>
        /// Runs the command.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and load errors go.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error)
        {
            return Run(args, output, error, new MsBuildProjectLoader());
        }

        /// <summary>
        /// Runs the command over a chosen loader, so a test can supply its own projects.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and load errors go.</param>
        /// <param name="loader">The project loader.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static int Run(string[] args, TextWriter output, TextWriter error, IProjectLoader loader)
        {
            ValidateArguments(args, output, error, loader);
            if (TryRunHelp(args, output))
            {
                return SuccessExitCode;
            }

            if (!TryReadCommand(args, error, out AnalyzeCommand? command) || command == null)
            {
                return UsageExitCode;
            }

            string fullPath = Path.GetFullPath(command.Path);
            if (!RequireExistingPath(command, fullPath, error))
            {
                return UsageExitCode;
            }

            if (!TryReadBaseline(command, error, out Baseline? baseline))
            {
                return UsageExitCode;
            }

            ProjectLoadResult loaded = Load(command, fullPath, error, loader);
            if (!HasLoadedProjects(command, loaded, error))
            {
                return LoadExitCode;
            }

            (List<Finding> findings, List<Finding> reported, ImmutableArray<DiagnosticAnalyzer> analyzers) =
                AnalyzeRun(command, loaded, fullPath, baseline, error);
            if (!WriteReports(command, reported, analyzers, error))
            {
                return UsageExitCode;
            }

            WriteBaselineIfRequested(command, findings, output);
            WriteSummary(output, command, loaded, findings, reported, baseline);
            return ExitCode(command, reported.Count);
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
        /// Runs the selected rules and splits the findings into every finding and the reported ones.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="loaded">The loaded projects.</param>
        /// <param name="fullPath">The full path of the target.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <param name="error">Where analysis failures go.</param>
        /// <returns>The findings, the reported findings and the selected analyzers.</returns>
        private static (List<Finding> Findings, List<Finding> Reported, ImmutableArray<DiagnosticAnalyzer> Analyzers) AnalyzeRun(
            AnalyzeCommand command,
            ProjectLoadResult loaded,
            string fullPath,
            Baseline? baseline,
            TextWriter error)
        {
            ImmutableArray<DiagnosticAnalyzer> analyzers = AnalyzerCatalog.Select(
                AnalyzerCatalog.CreateAnalyzers(),
                command.RuleIds);
            List<GlobPattern> excludes = command.Excludes.Select(GlobPattern.Parse).ToList();
            string? root = Path.GetDirectoryName(fullPath);
            if (root == null)
            {
                throw new InvalidOperationException("The target path has no directory: " + fullPath + ".");
            }
            List<string> analysisFailures = new List<string>();
            List<Finding> findings = AnalysisEngine.Run(
                loaded.Projects,
                analyzers,
                excludes,
                root,
                command.MinimumSeverity,
                analysisFailures);
            foreach (string failure in analysisFailures)
            {
                error.WriteLine("A project could not be analyzed: " + failure);
            }

            // The reports hold what the run reports, which with a baseline is the new findings, so a gate that uploads
            // the SARIF file shows exactly the breaks it failed on. The baseline file itself always holds every finding.
            List<Finding> reported = baseline == null ? findings : baseline.NewFindings(findings);
            return (findings, reported, analyzers);
        }

        /// <summary>
        /// Builds the error text for a baseline that could not be read.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <returns>The error text.</returns>
        private static string BaselineReadMessage(AnalyzeCommand command)
        {
            return "anointed-analyze: the baseline '" + command.BaselinePath + "' could not be read.";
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
            return findings.Select(finding => finding.Path).Distinct(StringComparer.Ordinal).Count();
        }

        /// <summary>
        /// Decides the exit code of a completed run.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="reportedCount">The number of reported findings.</param>
        /// <returns>The exit code.</returns>
        private static int ExitCode(AnalyzeCommand command, int reportedCount)
        {
            if (command.WriteBaselinePath != null || reportedCount == 0)
            {
                return SuccessExitCode;
            }

            return FindingsExitCode;
        }

        /// <summary>
        /// Reports the load failures and decides whether at least one project loaded.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="loaded">The loaded projects.</param>
        /// <param name="error">Where failures go.</param>
        /// <returns>True when at least one project loaded.</returns>
        private static bool HasLoadedProjects(AnalyzeCommand command, ProjectLoadResult loaded, TextWriter error)
        {
            foreach (string failure in loaded.Failures)
            {
                error.WriteLine("A project could not be loaded: " + failure);
            }

            if (loaded.Projects.Count > 0)
            {
                return true;
            }

            Console.Error.WriteLine("anointed-analyze: no project of '" + command.Path + "' could be loaded.");
            error.WriteLine("No project could be loaded from " + command.Path + ".");
            return false;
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
        /// <returns>The loaded projects.</returns>
        private static ProjectLoadResult Load(AnalyzeCommand command, string fullPath, TextWriter error, IProjectLoader loader)
        {
            ProjectLoadResult loaded;
            try
            {
                loaded = loader.Load(fullPath);
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(LoadFailureMessage(command), ex));
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(LoadFailureMessage(command), ex));
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (NotSupportedException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(LoadFailureMessage(command), ex));
                return ReportLoadFailure(command.Path, error, ex);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(LoadFailureMessage(command), ex));
                return ReportLoadFailure(command.Path, error, ex);
            }

            return loaded;
        }

        /// <summary>
        /// Builds the error text for a target that could not be loaded.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <returns>The error text.</returns>
        private static string LoadFailureMessage(AnalyzeCommand command)
        {
            return "anointed-analyze: '" + command.Path + "' could not be loaded.";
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
                Console.Error.WriteLine("anointed-analyze: the baseline '" + command.BaselinePath + "' does not exist.");
                error.WriteLine("The baseline file does not exist: " + command.BaselinePath + ". Create it with --write-baseline.");
                return null;
            }

            try
            {
                return Baseline.Load(command.BaselinePath);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(BaselineReadMessage(command), ex));
                return ReportBaselineReadFailure(error, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(BaselineReadMessage(command), ex));
                return ReportBaselineReadFailure(error, ex);
            }
            catch (System.Text.Json.JsonException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(BaselineReadMessage(command), ex));
                return ReportBaselineReadFailure(error, ex);
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(BaselineReadMessage(command), ex));
                return ReportBaselineReadFailure(error, ex);
            }
        }

        /// <summary>
        /// Tells the user on the error stream that the baseline could not be read, and reports no baseline so the run
        /// proceeds without one.
        /// </summary>
        private static Baseline? ReportBaselineReadFailure(TextWriter error, Exception ex)
        {
            error.WriteLine("The baseline could not be read: " + ex.Message);
            return null;
        }

        /// <summary>
        /// Tells the user on the error stream that the target could not be loaded, and reports a failed load result so
        /// the run reports the failure and continues with what it could load.
        /// </summary>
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
        private static bool ReportWriteFailure(TextWriter error, Exception ex)
        {
            error.WriteLine("A report file could not be written: " + ex.Message);
            return false;
        }

        /// <summary>
        /// Builds the error text for a report that could not be written.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <returns>The error text.</returns>
        private static string ReportWriteMessage(AnalyzeCommand command)
        {
            return "anointed-analyze: a report of '" + command.Path + "' could not be written (json '"
                + command.JsonPath + "', sarif '" + command.SarifPath + "').";
        }

        /// <summary>
        /// Checks that the target exists and reports a usage error when it does not.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="fullPath">The full path of the target.</param>
        /// <param name="error">Where the error goes.</param>
        /// <returns>True when the target exists.</returns>
        private static bool RequireExistingPath(AnalyzeCommand command, string fullPath, TextWriter error)
        {
            if (File.Exists(fullPath))
            {
                return true;
            }

            error.WriteLine("The path does not exist: " + command.Path);
            error.WriteLine(Usage());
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
                .Select(finding => finding.Path.Length == 0 ? "(no file)" : finding.Path)
                .GroupBy(path => path, StringComparer.Ordinal)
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
        /// Reads and validates the baseline option.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="error">Where usage errors go.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <returns>True when a usable baseline or no baseline was requested.</returns>
        private static bool TryReadBaseline(AnalyzeCommand command, TextWriter error, out Baseline? baseline)
        {
            baseline = ReadBaseline(command, error);
            return baseline != null || command.BaselinePath == null;
        }

        /// <summary>
        /// Parses the arguments and reports a usage error when they are invalid.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="error">Where the usage error goes.</param>
        /// <param name="command">The parsed command, or null.</param>
        /// <returns>True when the command parsed.</returns>
        private static bool TryReadCommand(string[] args, TextWriter error, out AnalyzeCommand? command)
        {
            if (!AnalyzeCommand.TryParse(args, out command, out string? usageError) || command == null)
            {
                error.WriteLine(usageError);
                error.WriteLine(Usage());
                return false;
            }

            return true;
        }

        /// <summary>
        /// Writes the help text when the arguments ask for it.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the help text goes.</param>
        /// <returns>True when help was written.</returns>
        private static bool TryRunHelp(string[] args, TextWriter output)
        {
            if (args.Length != 1 || !IsHelp(args[0]))
            {
                return false;
            }

            output.WriteLine(Usage());
            return true;
        }

        /// <summary>
        /// Rejects null arguments before the run starts.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where errors go.</param>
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
        /// Writes the baseline file when the command requests one.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="findings">The findings to record.</param>
        /// <param name="output">Where the confirmation goes.</param>
        private static void WriteBaselineIfRequested(AnalyzeCommand command, IReadOnlyList<Finding> findings, TextWriter output)
        {
            if (command.WriteBaselinePath == null)
            {
                return;
            }

            Baseline.Write(command.WriteBaselinePath, findings, ToolVersion);
            output.WriteLine("Baseline written: " + command.WriteBaselinePath + " (" + findings.Count + " findings)");
        }

        /// <summary>
        /// Writes a file, creating its folder.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="text">The contents.</param>
        private static void WriteFile(string path, string text)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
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
                    WriteFile(command.JsonPath, JsonReport.Write(findings));
                }

                if (command.SarifPath != null)
                {
                    WriteFile(command.SarifPath, SarifReport.Write(findings, AnalyzerCatalog.DescribeRules(analyzers), ToolVersion));
                }
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ReportWriteMessage(command), ex));
                return ReportWriteFailure(error, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ReportWriteMessage(command), ex));
                return ReportWriteFailure(error, ex);
            }
            catch (NotSupportedException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ReportWriteMessage(command), ex));
                return ReportWriteFailure(error, ex);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine(CliFailureLog.LogFailureMessage(ReportWriteMessage(command), ex));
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
        private static void WriteSummary(
            TextWriter output,
            AnalyzeCommand command,
            ProjectLoadResult loaded,
            IReadOnlyList<Finding> findings,
            IReadOnlyList<Finding> reported,
            Baseline? baseline)
        {
            output.WriteLine("anointed-analyze " + ToolVersion + ": " + command.Path);
            output.WriteLine(
                "Projects: " + loaded.Projects.Count
                    + (loaded.Failures.Count == 0 ? string.Empty : " (" + loaded.Failures.Count + " skipped)")
                    + ".");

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
                output.WriteLine(rule + " " + CountText(count.Findings, "finding") + " in " + CountText(count.Files, "file"));
            }

            if (rules.Count == 0)
            {
                output.WriteLine(baseline == null ? "No findings." : "No new findings.");
            }

            if (reported.Count > 0)
            {
                output.WriteLine(string.Empty);
                output.WriteLine("Top files:");
                foreach (KeyValuePair<string, int> file in TopFiles(reported))
                {
                    output.WriteLine(file.Value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4) + "  " + file.Key);
                }
            }

            if (baseline != null)
            {
                output.WriteLine(string.Empty);
                output.WriteLine(
                    "Baseline: " + findings.Count + " findings, " + (findings.Count - reported.Count)
                        + " known, " + reported.Count + " new.");
            }

            output.WriteLine(
                "Total: " + CountText(reported.Count, "finding") + " in " + CountText(DistinctFiles(reported), "file") + ".");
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
