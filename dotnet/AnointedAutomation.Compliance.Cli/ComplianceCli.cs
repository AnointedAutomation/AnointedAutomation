// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using AnointedAutomation.Compliance;
using AnointedAutomation.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using AnointedAutomation.Utility.CommandLine;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// Runs the auditor from the command line, writes the reports and decides the exit code. Nothing leaves the machine:
    /// every check reads the checkout and the embedded data files only.
    /// </summary>
    internal static class ComplianceCli
    {
        /// <summary>
        /// The version the tool reports in every run.
        /// </summary>
        public const string ComplianceToolVersion = AuditRunner.ToolVersion;

        /// <summary>
        /// The message reported when a run produced no output artifacts.
        /// </summary>
        private const string NoRunMessage = "The audit produced no run.";

        /// <summary>
        /// Runs the command.
        /// </summary>
        /// <param name="args">The command-line arguments, including the command.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where usage and runtime errors go.</param>
        /// <returns>The process exit code: 0 when the failure rule is met, 1 when it is not, 2 on a usage error.</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(error);

            if (args.Length == 1 && (string.Equals(args[0], "--help", StringComparison.Ordinal) || string.Equals(args[0], "-h", StringComparison.Ordinal) || string.Equals(args[0], "help", StringComparison.Ordinal)))
            {
                output.WriteLine(Usage());
                return 0;
            }

            if (!ComplianceCommand.TryParse(args, out ComplianceCommand? command, out string? usageError) || command == null)
            {
                error.WriteLine(usageError);
                error.WriteLine(Usage());
                return UsageError;
            }

            if (!Directory.Exists(command.Path))
            {
                error.WriteLine("The audit path does not exist: " + command.Path);
                return UsageError;
            }

            return Execute(command, output, error);
        }

        /// <summary>
        /// Requires that a run exists before outputs are written.
        /// </summary>
        /// <param name="run">The run produced by the audit.</param>
        /// <exception cref="InvalidOperationException">No run was produced.</exception>
        internal static void RequireRun(ComplianceRun? run)
        {
            if (run == null)
            {
                throw new InvalidOperationException(NoRunMessage);
            }
        }

        /// <summary>
        /// Writes the audit contract: the result plus one finding page per slice.
        /// </summary>
        /// <param name="result">The audit result to serialize.</param>
        /// <param name="path">Where the contract file is written.</param>
        internal static void WriteContract(AuditResult result, string path)
        {
            List<AuditFindingPage> pages = new List<AuditFindingPage>();
            string? cursor = null;
            do
            {
                AuditFindingPage page = result.Page(cursor, AuditContract.MaxPageSize);
                pages.Add(page);
                cursor = page.NextCursor;
            }
            while (cursor != null);

            JObject contract = new JObject();
            contract["Result"] = JToken.Parse(AuditContract.Serialize(result));
            JArray pageArray = new JArray();
            foreach (AuditFindingPage page in pages)
            {
                pageArray.Add(JToken.Parse(AuditContract.Serialize(page)));
            }
            contract["FindingPages"] = pageArray;
            OutputFile.Write(path, contract.ToString(Formatting.Indented));
        }

        /// <summary>
        /// Logs and reports a baseline that could not be read, and returns the usage exit code.
        /// </summary>
        private static List<string>? BaselineControls(ComplianceCommand command, ComplianceBaseline baseline)
        {
            if (command.BaselinePath == null || command.UpdateBaseline)
            {
                return null;
            }

            return baseline.FailingControls;
        }

        private static int BaselineUnreadable(ComplianceCommand command, TextWriter error, Exception ex)
        {
            LogMessage.Error("ComplianceCli.Run: the baseline '" + command.BaselinePath + "' could not be read.", ex);
            error.WriteLine("The baseline could not be read: " + ex.Message);
            return UsageError;
        }

        private static int Execute(ComplianceCommand command, TextWriter output, TextWriter error)
        {
            int readStatus = ReadBaseline(command, error, out ComplianceBaseline baseline);
            if (readStatus != 0)
            {
                return readStatus;
            }

            bool needArtifacts = NeedArtifacts(command);
            AuditRequest request = new AuditRequest
            {
                Profile = command.Profile,
                RootPath = command.Path,
                ExcludePatterns = new List<string>(command.ExcludePatterns),
                maxFiles = command.MaxFiles,
                includeArtifacts = needArtifacts,
                BaselineFailingControls = BaselineControls(command, baseline)
            };

            AuditResult result = AuditRunner.Run(request, CancellationToken.None);
            if (HasFailedOutcome(result.outcome))
            {
                error.WriteLine(result.Error);
                return UsageError;
            }

            ComplianceRun? run = null;
            if (needArtifacts && result.Artifacts.TryGetValue("json", out string? runJson) && runJson != null)
            {
                run = ComplianceJson.Deserialize(runJson);
            }

            if (needArtifacts && run == null)
            {
                error.WriteLine(NoRunMessage);
                return UsageError;
            }

            return Report(command, result, run, baseline, output, error);
        }

        private static bool HasFailedOutcome(AuditOutcome outcome)
        {
            return outcome == AuditOutcome.InvalidRequest || outcome == AuditOutcome.Canceled || outcome == AuditOutcome.Incomplete;
        }

        private static bool NeedArtifacts(ComplianceCommand command)
        {
            return command.JsonPath != null || command.SarifPath != null || command.SoaPath != null || command.UpdateBaseline;
        }

        private static int ReadBaseline(ComplianceCommand command, TextWriter error, out ComplianceBaseline baseline)
        {
            // The baseline is read only when it decides the exit code. A named file that is missing is a usage error, never an
            // empty backlog, so a typo in the path cannot make every failing control look new or old.
            baseline = new ComplianceBaseline { FailingControls = new List<string>() };
            if (command.BaselinePath != null && !command.UpdateBaseline)
            {
                if (!File.Exists(command.BaselinePath))
                {
                    LogMessage.Warning("ComplianceCli.Run: the baseline '" + command.BaselinePath + "' does not exist.");
                    error.WriteLine("The baseline file does not exist: " + command.BaselinePath + ". Check the --baseline path, or create it with --update-baseline.");
                    return UsageError;
                }

                try
                {
                    baseline = ComplianceBaseline.Load(command.BaselinePath);
                }
                catch (IOException ex)
                {
                    return BaselineUnreadable(command, error, ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    return BaselineUnreadable(command, error, ex);
                }
                catch (System.Text.Json.JsonException ex)
                {
                    return BaselineUnreadable(command, error, ex);
                }
                catch (InvalidOperationException ex)
                {
                    return BaselineUnreadable(command, error, ex);
                }
            }
            return 0;
        }

        private static int Report(ComplianceCommand command, AuditResult result, ComplianceRun? run, ComplianceBaseline baseline, TextWriter output, TextWriter error)
        {
            if (baseline.FailingControls == null)
            {
                throw new InvalidOperationException("The baseline has no FailingControls.");
            }
            try
            {
                baseline = WriteOutputs(command, result, run, baseline);
            }
            catch (IOException ex)
            {
                return WriteFailed(command, error, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                return WriteFailed(command, error, ex);
            }
            catch (ArgumentException ex)
            {
                return WriteFailed(command, error, ex);
            }
            catch (NotSupportedException ex)
            {
                return WriteFailed(command, error, ex);
            }

            List<AuditControlSummary> failures = new List<AuditControlSummary>(result.Controls.FindAll(control => control.status == ControlStatus.Fail));
            if (command.FailOn == FailOn.New)
            {
                HashSet<string> known = new HashSet<string>(baseline.FailingControls!, StringComparer.Ordinal);
                failures = failures.FindAll(control => !known.Contains(control.ControlId));
            }

            WriteSummary(output, result, failures, command.FailOn);
            return command.FailOn == FailOn.None || failures.Count == 0 ? Passed : Failed;
        }

        private static string Usage()
        {
            return "anointed-compliance run --framework <soc2|iso27001|hipaa|gdpr|appstore-apple|appstore-google> --path <directory> "
                + "[--json <file>] [--sarif <file>] [--soa <file>] [--contract <file>] [--baseline <file>] [--update-baseline] "
                + "[--fail-on <new|any|none>] [--exclude <glob>]... [--max-files <n>]"
                + Environment.NewLine
                + "--exclude may repeat and adds to the default excludes (generated and vendored folders such as node_modules, bin, obj, vendor). "
                + "--max-files defaults to " + ScanOptions.DefaultMaxScannedFiles + ". Excluded paths are listed in the JSON and SARIF reports."
                + Environment.NewLine
                + "--soa writes the ISO/IEC 27001 Statement of Applicability draft and needs --framework iso27001."
                + Environment.NewLine
                + "Readiness only, not a certification. Every check is static and local; no data leaves the machine.";
        }

        private static int WriteFailed(ComplianceCommand command, TextWriter error, Exception ex)
        {
            LogMessage.Error(
                "ComplianceCli.Run: a report or baseline file of the " + command.Framework + " audit could not be written (json '"
                    + command.JsonPath + "', sarif '" + command.SarifPath + "', soa '" + command.SoaPath + "', contract '" + command.ContractPath + "', baseline '"
                    + command.BaselinePath + "').",
                ex);
            error.WriteLine("A report or baseline file could not be written: " + ex.Message);
            return UsageError;
        }

        private static ComplianceBaseline WriteOutputs(ComplianceCommand command, AuditResult result, ComplianceRun? run, ComplianceBaseline baseline)
        {
            if (command.JsonPath != null)
            {
                RequireRun(run);
                OutputFile.Write(command.JsonPath, ComplianceJson.Serialize(run!));
            }

            if (command.SarifPath != null)
            {
                RequireRun(run);
                OutputFile.Write(command.SarifPath, SarifExport.ToSarif(run!));
            }

            if (command.SoaPath != null)
            {
                RequireRun(run);
                OutputFile.Write(command.SoaPath, StatementOfApplicabilityDraft.FromRun(run!).ToMarkdown());
            }

            if (command.ContractPath != null)
            {
                WriteContract(result, command.ContractPath);
            }

            if (command.UpdateBaseline && command.BaselinePath != null)
            {
                RequireRun(run);
                baseline = ComplianceBaseline.Write(command.BaselinePath, run!);
            }
            return baseline;
        }

        /// <summary>
        /// Writes the human summary.
        /// </summary>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="result">The result.</param>
        /// <param name="failures">The failures that decide the exit code.</param>
        /// <param name="failOn">The failure rule.</param>
        private static void WriteSummary(TextWriter output, AuditResult result, List<AuditControlSummary> failures, FailOn failOn)
        {
            output.WriteLine("Anointed compliance readiness audit: " + result.framework + " (" + result.RunId + ")");
            if (result.Scope != null)
            {
                output.WriteLine(
                    "Scope: " + result.Scope.ExcludedPaths.Count + " excluded path(s), " + result.Scope.OversizedFiles.Count
                        + " oversized file(s) not read, " + result.Scope.UnreadableFiles.Count
                        + " unreadable file(s), file limit " + result.Scope.maxScannedFiles
                        + ". The JSON and SARIF reports list every one.");
            }
            output.WriteLine("Controls: " + result.Controls.Count);

            string scope = failOn == FailOn.New ? "New failing controls" : "Failing controls";
            output.WriteLine(scope + ": " + failures.Count);
            foreach (AuditControlSummary failure in failures)
            {
                AuditFinding? first = result.Findings.Find(finding => string.Equals(finding.ControlId, failure.ControlId, StringComparison.Ordinal));
                string location;
                if (first == null)
                {
                    location = string.Empty;
                }
                else if (first.FilePath.Length == 0)
                {
                    location = " [repository]";
                }
                else
                {
                    location = " [" + first.FilePath + ":" + first.line + "]";
                }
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
