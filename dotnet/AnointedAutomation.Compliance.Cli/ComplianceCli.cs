// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Compliance;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// Runs the auditor from the command line, writes the reports and decides the exit code. Nothing leaves the machine:
    /// every check reads the checkout and the embedded data files only.
    /// </summary>
    internal static class ComplianceCli
    {
        /// <summary>
        /// The exit code of a run that met its failure rule.
        /// </summary>
        public const int FindingsExitCode = 1;

        /// <summary>
        /// The version the tool reports in every run.
        /// </summary>
        public const string ToolVersion = "1.0.0";

        /// <summary>
        /// The exit code of a usage error.
        /// </summary>
        public const int UsageExitCode = 2;

        /// <summary>
        /// Runs the command.
        /// </summary>
        /// <param name="args">The command-line arguments, including the command.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and runtime errors go.</param>
        /// <returns>The process exit code: 0 when the failure rule is met, 1 when it is not, 2 on a usage error.</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error)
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

            if (args.Length == 1 && (string.Equals(args[0], "--help", StringComparison.Ordinal) || string.Equals(args[0], "-h", StringComparison.Ordinal) || string.Equals(args[0], "help", StringComparison.Ordinal)))
            {
                output.WriteLine(Usage());
                return 0;
            }

            if (!ComplianceCommand.TryParse(args, out ComplianceCommand? command, out string? usageError) || command == null)
            {
                error.WriteLine(usageError);
                error.WriteLine(Usage());
                return UsageExitCode;
            }

            if (!Directory.Exists(command.Path))
            {
                error.WriteLine("The audit path does not exist: " + command.Path);
                return UsageExitCode;
            }

            ComplianceBaseline baseline = LoadBaseline(command, error);
            if (baseline == null)
            {
                return UsageExitCode;
            }

            ComplianceRun run = RunAudit(command);
            if (run == null)
            {
                return UsageExitCode;
            }

            WriteReports(command, run);
            UpdateBaselineIfNeeded(command, ref baseline, run);

            List<ControlResult> failures = CalculateFailures(command, run, baseline);
            WriteSummary(output, run, failures, command.FailOn);
            return command.FailOn == FailOn.None || failures.Count == 0 ? 0 : FindingsExitCode;
        }

        private static ComplianceBaseline LoadBaseline(ComplianceCommand command, TextWriter error)
        {
            if (command.BaselinePath == null || command.UpdateBaseline)
            {
                return new ComplianceBaseline { FailingControls = new List<string>() };
            }

            if (!File.Exists(command.BaselinePath))
            {
                LogMessage.Warning("ComplianceCli.Run: the baseline '" + command.BaselinePath + "' does not exist.");
                error.WriteLine("The baseline file does not exist: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                return null;
            }

            try
            {
                return ComplianceBaseline.Load(command.BaselinePath);
            }
            catch (IOException)
            {
                error.WriteLine("The baseline file could not be read: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                error.WriteLine("The baseline file could not be read: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                return null;
            }
            catch (System.Text.Json.JsonException)
            {
                error.WriteLine("The baseline file could not be read: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                return null;
            }
            catch (InvalidOperationException)
            {
                error.WriteLine("The baseline file could not be read: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                return null;
            }
        }

        private static ComplianceRun RunAudit(ComplianceCommand command)
        {
            try
            {
                return Audit(command);
            }
            catch (IOException ex)
            {
                return AuditFailed(command, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                return AuditFailed(command, ex);
            }
            catch (InvalidOperationException ex)
            {
                return AuditFailed(command, ex);
            }
            catch (ArgumentException ex)
            {
                return AuditFailed(command, ex);
            }
        }

        private static void WriteReports(ComplianceCommand command, ComplianceRun run)
        {
            if (command.JsonPath != null)
            {
                WriteReport(command.JsonPath, ComplianceJson.Serialize(run));
            }

            if (command.SarifPath != null)
            {
                WriteReport(command.SarifPath, SarifExport.ToSarif(run));
            }

            if (command.SoaPath != null)
            {
                WriteReport(command.SoaPath, StatementOfApplicabilityDraft.FromRun(run).ToMarkdown());
            }
        }

        private static void UpdateBaselineIfNeeded(ComplianceCommand command, ref ComplianceBaseline baseline, ComplianceRun run)
        {
            if (command.UpdateBaseline && command.BaselinePath != null)
            {
                baseline = ComplianceBaseline.Write(command.BaselinePath, run);
            }
        }

        private static List<ControlResult> CalculateFailures(ComplianceCommand command, ComplianceRun run, ComplianceBaseline baseline)
        {
            if (command.FailOn == FailOn.New)
            {
                return baseline.NewFailures(run);
            }

            return new List<ControlResult>(run.Controls.FindAll(control => control.status == ControlStatus.Fail));
        }

        /// <summary>
        /// Logs and reports an audit that did not complete, and returns the usage exit code.
        /// </summary>
        private static int AuditFailed(ComplianceCommand command, TextWriter error, Exception ex)
        {
            LogMessage.Error(
                "ComplianceCli.Run: the " + command.Framework + " audit of '" + command.Path + "' did not complete.",
                ex);
            error.WriteLine("The audit did not complete: " + ex.Message);
            return UsageExitCode;
        }

        /// <summary>
        /// Logs and reports a baseline that could not be read, and returns the usage exit code.
        /// </summary>
        private static int BaselineUnreadable(ComplianceCommand command, TextWriter error, Exception ex)
        {
            LogMessage.Error("ComplianceCli.Run: the baseline '" + command.BaselinePath + "' could not be read.", ex);
            error.WriteLine("The baseline could not be read: " + ex.Message);
            return UsageExitCode;
        }

        /// <summary>
        /// The usage text.
        /// </summary>
        /// <returns>The help text.</returns>
        private static string Usage()
        {
            return "anointed-compliance run --framework <soc2|iso27001|hipaa|gdpr> --path <directory> "
                + "[--json <file>] [--sarif <file>] [--soa <file>] [--baseline <file>] [--update-baseline] "
                + "[--fail-on <new|any|none>] [--exclude <glob>]... [--max-files <n>]"
                + Environment.NewLine
                + "--exclude may repeat and adds to the default excludes (generated and vendored folders such as node_modules, bin, obj, vendor). "
                + "--max-files defaults to " + ScanOptions.DefaultMaxScannedFiles + ". Excluded paths are listed in the JSON and SARIF reports."
                + Environment.NewLine
                + "--soa writes the ISO/IEC 27001 Statement of Applicability draft and needs --framework iso27001."
                + Environment.NewLine
                + "Readiness only, not a certification. Every check is static and local; no data leaves the machine.";
        }

        /// <summary>
        /// Logs and reports a report or baseline file that could not be written, and returns the usage exit code.
        /// </summary>
        private static int WriteFailed(ComplianceCommand command, TextWriter error, Exception ex)
        {
            LogMessage.Error(
                "ComplianceCli.Run: a report or baseline file of the " + command.Framework + " audit could not be written (json '"
                    + command.JsonPath + "', sarif '" + command.SarifPath + "', soa '" + command.SoaPath + "', baseline '"
                    + command.BaselinePath + "').",
                ex);
            error.WriteLine("A report or baseline file could not be written: " + ex.Message);
            return UsageExitCode;
        }

        /// <summary>
        /// Writes a report file, creating its directory.
        /// </summary>
        /// <param name="path">The file to write.</param>
        /// <param name="text">The contents.</param>
        private static void WriteReport(string path, string text)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, text);
        }

        /// <summary>
        /// Writes the human summary.
        /// </summary>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="run">The run.</param>
        /// <param name="failures">The failures that decide the exit code.</param>
        /// <param name="failOn">The failure rule.</param>
        private static void WriteSummary(TextWriter output, ComplianceRun run, List<ControlResult> failures, FailOn failOn)
        {
            output.WriteLine("Anointed compliance readiness audit: " + run.framework + " (" + run.Id + ")");
            output.WriteLine("Root: " + run.RootPath);
            if (run.Scope != null)
            {
                output.WriteLine(
                    "Scope: " + run.Scope.ExcludedPaths.Count + " excluded path(s), " + run.Scope.OversizedFiles.Count
                        + " oversized file(s) not read, " + run.Scope.UnreadableFiles.Count
                        + " unreadable file(s), file limit " + run.Scope.maxScannedFiles
                        + ". The JSON and SARIF reports list every one.");
            }
            output.WriteLine(
                "Controls: " + run.Controls.Count
                    + " total, " + run.CountWithStatus(ControlStatus.Pass) + " pass, "
                    + run.CountWithStatus(ControlStatus.Partial) + " partial, "
                    + run.CountWithStatus(ControlStatus.Fail) + " fail, "
                    + run.CountWithStatus(ControlStatus.NeedsHumanEvidence) + " need human evidence, "
                    + run.CountWithStatus(ControlStatus.NotApplicable) + " not applicable.");

            string scope = failOn == FailOn.New ? "New failing controls" : "Failing controls";
            output.WriteLine(scope + ": " + failures.Count);
            foreach (ControlResult failure in failures)
            {
                Finding? first = failure.Findings.Count > 0 ? failure.Findings[0] : null;
                string location = first == null
                    ? string.Empty
                    : " [" + (first.FilePath.Length == 0 ? "repository" : first.FilePath + ":" + first.line) + "]";
                output.WriteLine("- " + failure.ControlId + ": " + failure.Title + location);
                if (first != null)
                {
                    output.WriteLine("  " + first.Message);
                    output.WriteLine("  Fix: " + first.Remediation);
                }
            }

            output.WriteLine(ComplianceRun.DisclaimerText);
        }
    }
}
