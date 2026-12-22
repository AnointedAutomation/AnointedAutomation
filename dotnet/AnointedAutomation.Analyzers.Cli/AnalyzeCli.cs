// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Runs the command line: parses the arguments, runs the rules, writes the reports and decides the exit code.
    /// The summary goes to standard output; usage and runtime errors go to standard error, and no stack trace is
    /// printed.
    /// </summary>
    internal static class AnalyzeCli
    {
        /// <summary>
        /// The exit code of a run with findings that are not in the baseline.
        /// </summary>
        public const int Findings = 1;

        /// <summary>
        /// The exit code when the solution or project could not be loaded or no C# project produced a compilation.
        /// </summary>
        public const int Loading = 3;

        /// <summary>
        /// The exit code of a run with no findings (and with no new findings when a baseline gates the run).
        /// </summary>
        public const int Success = 0;

        /// <summary>
        /// The version the tool reports in every run and baseline.
        /// </summary>
        public const string ToolVersion = "1.0.0";

        /// <summary>
        /// The exit code of a usage error or a report that could not be written.
        /// </summary>
        public const int Usage = 2;

        /// <summary>
        /// Runs the command and returns the exit code.
        /// </summary>
        /// <param name="args">The arguments after the tool name.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and runtime errors go.</param>
        /// <param name="cancellationToken">Cancels the workspace load, the compilation and the analyzer run.</param>
        /// <returns>The exit code.</returns>
        public static async Task<int> RunAsync(
            string[] args,
            TextWriter output,
            TextWriter error,
            CancellationToken cancellationToken)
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

            if (!AnalyzeCommand.TryParse(args, out AnalyzeCommand? command, out string? parseError) || command == null)
            {
                await error.WriteLineAsync(parseError);
                await error.WriteLineAsync(AnalyzeCommand.UsageText);
                return Usage;
            }

            if (command.Help)
            {
                await output.WriteLineAsync(AnalyzeCommand.UsageText);
                return Success;
            }

            try
            {
                return await RunCommandAsync(command, output, error, cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunAsync: the run of '" + command.Path + "' was canceled.", ex));
                await error.WriteLineAsync("The run was canceled.");
                return Usage;
            }
            catch (Exception ex) when (IsHandledFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunAsync: the run of '" + command.Path + "' failed.", ex));
                await error.WriteLineAsync("The run failed: " + ex.Message);
                return Usage;
            }
        }

        private static bool IsBaselineFailure(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is ArgumentException
                || ex is InvalidOperationException
                || ex is JsonException;
        }

        private static bool IsHandledFailure(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is ArgumentException
                || ex is InvalidOperationException
                || ex is JsonException;
        }

        /// <summary>
        /// Formats a caught failure for standard error.
        /// </summary>
        /// <param name="message">The operation that failed.</param>
        /// <param name="exception">The caught exception.</param>
        /// <returns>The message and the exception text.</returns>
        private static string LogFailure(string message, Exception exception)
        {
            return message + Environment.NewLine + exception;
        }

        /// <summary>
        /// Prints one line per rule with the finding and file counts, then the top 20 files.
        /// </summary>
        private static async Task PrintSummaryAsync(
            TextWriter output,
            IReadOnlyList<Finding> findings,
            IReadOnlyList<string> selectedRules,
            bool gating)
        {
            if (gating)
            {
                await output.WriteLineAsync("New findings (not in the baseline):");
            }
            else if (findings.Count == 0)
            {
                await output.WriteLineAsync("No findings.");
            }
            else
            {
                await output.WriteLineAsync("Found " + findings.Count + " finding(s).");
            }

            List<string> rules = new List<string>();
            if (selectedRules.Count == 0)
            {
                rules.AddRange(AnalyzeCommand.KnownRules);
                if (findings.Any(finding => string.Equals(finding.RuleId, "AA9000", StringComparison.Ordinal)))
                {
                    rules.Add("AA9000");
                }
            }
            else
            {
                rules.AddRange(selectedRules);
            }

            foreach (string rule in rules)
            {
                List<Finding> matching = findings
                    .Where(finding => string.Equals(finding.RuleId, rule, StringComparison.Ordinal))
                    .ToList();
                HashSet<string> files = new HashSet<string>(matching.Select(finding => finding.Path), StringComparer.Ordinal);
                await output.WriteLineAsync(rule + "  " + matching.Count + " findings in " + files.Count + " files");
            }

            await output.WriteLineAsync();
            await output.WriteLineAsync("Top files:");
            List<IGrouping<string, Finding>> topFiles = findings
                .GroupBy(finding => finding.Path)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Take(20)
                .ToList();
            foreach (IGrouping<string, Finding> group in topFiles)
            {
                await output.WriteLineAsync("  " + group.Key + "  (" + group.Count() + ")");
            }
        }

        private static async Task<int> ReportFindingsAsync(
            AnalyzeCommand command,
            IReadOnlyList<Finding> findings,
            TextWriter output,
            TextWriter error)
        {
            bool gating = command.BaselinePath != null;
            List<Finding> findingsToReport = new List<Finding>(findings);
            if (gating && !await TryApplyBaselineAsync(command.BaselinePath!, findings, findingsToReport, error))
            {
                return Usage;
            }

            if (command.WriteBaselinePath != null)
            {
                if (!await TryWriteBaselineAsync(command.WriteBaselinePath, findings, error))
                {
                    return Usage;
                }
                await output.WriteLineAsync("Baseline written: " + command.WriteBaselinePath + " (" + findings.Count + " findings).");
                await WriteOptionalReportsAsync(command, findings, error);
                return Success;
            }

            await WriteOptionalReportsAsync(command, findingsToReport, error);
            await PrintSummaryAsync(output, findingsToReport, command.Rules, gating);
            return findingsToReport.Count == 0 ? Success : Findings;
        }

        /// <summary>
        /// Runs a valid command: loads the projects, applies the filters, writes the reports, prints the summary and
        /// returns the exit code.
        /// </summary>
        private static async Task<int> RunCommandAsync(
            AnalyzeCommand command,
            TextWriter output,
            TextWriter error,
            CancellationToken cancellationToken)
        {
            AnalyzeResult result;
            try
            {
                result = await AnalyzerRunner.RunAsync(command, cancellationToken);
            }
            catch (Exception ex) when (IsHandledFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunCommandAsync: the run of '" + command.Path + "' failed.", ex));
                await error.WriteLineAsync("The run failed: " + ex.Message);
                return Usage;
            }

            foreach (SkippedProject skipped in result.SkippedProjects)
            {
                await error.WriteLineAsync("warning: skipping project '" + skipped.Path + "': " + skipped.Message);
            }

            if (result.LoadError != null || result.TotalProjectCount == 0 || result.LoadedProjectCount == 0)
            {
                string message = result.LoadError != null ? result.LoadError : "No C# project produced a compilation.";
                await error.WriteLineAsync("Could not load the project: " + message);
                return Loading;
            }

            return await ReportFindingsAsync(command, result.Findings, output, error);
        }

        private static async Task<bool> TryApplyBaselineAsync(
            string baselinePath,
            IReadOnlyList<Finding> findings,
            List<Finding> findingsToReport,
            TextWriter error)
        {
            AnalyzeBaseline baseline;
            try
            {
                baseline = AnalyzeBaseline.Load(baselinePath);
            }
            catch (Exception ex) when (IsBaselineFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunCommandAsync: the baseline '" + baselinePath + "' could not be read.", ex));
                await error.WriteLineAsync("The baseline could not be read: " + ex.Message);
                return false;
            }

            findingsToReport.Clear();
            findingsToReport.AddRange(findings.Where(finding => !baseline.Contains(finding)));
            return true;
        }

        private static async Task<bool> TryWriteBaselineAsync(string baselinePath, IReadOnlyList<Finding> findings, TextWriter error)
        {
            try
            {
                AnalyzeBaseline.Write(baselinePath, findings);
                return true;
            }
            catch (Exception ex) when (IsBaselineFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunCommandAsync: the baseline '" + baselinePath + "' could not be written.", ex));
                await error.WriteLineAsync("The baseline could not be written: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Writes the JSON and SARIF reports when the command names them.
        /// </summary>
        private static async Task WriteOptionalReportsAsync(AnalyzeCommand command, IReadOnlyList<Finding> findings, TextWriter error)
        {
            try
            {
                if (command.JsonPath != null)
                {
                    AnalyzeReportWriter.WriteJson(command.JsonPath, findings);
                }

                if (command.SarifPath != null)
                {
                    AnalyzeReportWriter.WriteSarif(command.SarifPath, findings);
                }
            }
            catch (Exception ex) when (IsHandledFailure(ex))
            {
                await Console.Error.WriteLineAsync(LogFailure("AnalyzeCli.RunCommandAsync: a report could not be written.", ex));
                await error.WriteLineAsync("A report could not be written: " + ex.Message);
            }
        }
    }
}
