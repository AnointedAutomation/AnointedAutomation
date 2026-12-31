// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The one typed entry point for running an audit in process, shared by the command line and any other caller. The
    /// audit is static: it reads files under the checkout only, never builds or runs project code, makes no network
    /// request and calls no model.
    /// </summary>
    public static class AuditRunner
    {
        /// <summary>
        /// The fixed message a caller sees for a collector that threw; the exception's own message stays in the log.
        /// </summary>
        public const string CollectorFailedMessage = "The collector did not complete.";

        /// <summary>
        /// The tool version every run reports.
        /// </summary>
        public const string ToolVersion = "1.0.0";

        /// <summary>
        /// Runs a framework's auditor over a context and returns its run. For <see cref="ComplianceFramework.AppStores"/>
        /// use <see cref="Run"/> with an app-store profile instead.
        /// </summary>
        /// <param name="framework">The framework.</param>
        /// <param name="context">The checkout.</param>
        /// <returns>The validated run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The framework has no single-run auditor, or the scan did not complete.</exception>
        /// <exception cref="OperationCanceledException">The context's token was canceled.</exception>
        public static ComplianceRun AuditFramework(ComplianceFramework framework, CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            switch (framework)
            {
                case ComplianceFramework.Soc2:
                    return Soc2Auditor.Audit(context, ToolVersion);
                case ComplianceFramework.Iso27001:
                    return Iso27001Auditor.Audit(context, ToolVersion);
                case ComplianceFramework.Hipaa:
                    return HipaaAuditor.Audit(context, ToolVersion);
                case ComplianceFramework.Gdpr:
                    return GdprAuditor.Audit(context, ToolVersion);
                default:
                    throw new InvalidOperationException("The framework " + framework + " is not supported.");
            }
        }

        /// <summary>
        /// Runs one audit request. Never throws for a bad request, a scan that did not complete or a cancellation: each
        /// comes back as its own <see cref="AuditOutcome"/>, so nothing partial is ever reported as passing.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Stops the scan; the result is then <see cref="AuditOutcome.Canceled"/>.</param>
        /// <returns>The validated result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
        public static AuditResult Run(AuditRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            AuditResult result = new AuditResult
            {
                RunId = "run-" + Guid.NewGuid().ToString("N"),
                Profile = request.Profile,
                ToolVersion = ToolVersion,
                RuleSetVersion = RuleSetVersion()
            };

            if (!TryValidate(request, out AuditProfileInfo? profile, out ScanOptions? options, out string? error) || profile == null || options == null)
            {
                LogMessage.Warning("AuditRunner.Run: request " + result.RunId + " was refused: " + error);
                return Refuse(result, AuditOutcome.InvalidRequest, error);
            }

            result.Profile = profile.Id;
            result.framework = profile.framework;
            try
            {
                CollectorContext context = new CollectorContext(request.RootPath, options, cancellationToken);
                Complete(result, request, profile, context);
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("AuditRunner.Run: audit " + result.RunId + " (" + profile.Id + ") was canceled.", ex);
                return Refuse(result, AuditOutcome.Canceled, "The audit was canceled before it finished.");
            }
            catch (IOException ex)
            {
                return Incomplete(result, profile, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Incomplete(result, profile, ex);
            }
            catch (InvalidOperationException ex)
            {
                return Incomplete(result, profile, ex);
            }
            catch (ArgumentException ex)
            {
                return Incomplete(result, profile, ex);
            }

            result.Validate();
            return result;
        }

        /// <summary>
        /// A fixed description of a failure: the exception type and, when known, the project relative path. Never the
        /// exception's own message, which can hold rooted paths.
        /// </summary>
        /// <param name="ex">The exception.</param>
        /// <returns>The description.</returns>
        internal static string DescribeFailure(Exception ex)
        {
            string path = FailurePath(ex);
            return "Exception type: " + ex.GetType().Name + (path.Length > 0 ? ", file: " + path : string.Empty) + ". The tool log holds the full error.";
        }

        /// <summary>
        /// The error text for an incomplete audit: a scan-limit exception carries its own guidance, while any other
        /// failure keeps the safe description that never carries rooted paths.
        /// </summary>
        /// <param name="ex">The exception that stopped the audit.</param>
        /// <returns>The error text for the result.</returns>
        internal static string DescribeIncomplete(Exception ex)
        {
            return ex.Data.Contains(ScanLimit.LimitMarker)
                ? "The audit did not complete. " + ex.Message
                : "The audit did not complete. " + DescribeFailure(ex);
        }

        /// <summary>
        /// The project relative path a failure is about, or empty when it is not known.
        /// </summary>
        /// <param name="ex">The exception.</param>
        /// <returns>The relative path, or empty.</returns>
        internal static string FailurePath(Exception ex)
        {
            UnreadableFileException? unreadable = ex as UnreadableFileException;
            if (unreadable == null)
            {
                return string.Empty;
            }

            string path = unreadable.RelativePath.Replace('\\', '/');
            return AuditContract.IsProjectRelative(path) ? path : string.Empty;
        }

        /// <summary>
        /// Copies a finished run into the result: scope, counts, control summaries, sorted findings and new failures.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="run">The finished run.</param>
        /// <param name="request">The request, for its baseline.</param>
        internal static void Project(AuditResult result, ComplianceRun run, AuditRequest request)
        {
            result.Scope = run.Scope;
            foreach (ControlStatus status in Enum.GetValues<ControlStatus>())
            {
                if (status != ControlStatus.Unknown)
                {
                    result.Counts[status.ToString()] = run.CountWithStatus(status);
                }
            }

            foreach (ControlResult control in run.Controls)
            {
                result.Controls.Add(new AuditControlSummary
                {
                    ControlId = control.ControlId,
                    Title = control.Title,
                    status = control.status,
                    findingCount = control.Findings.Count,
                    HumanEvidenceChecklist = new List<string>(control.HumanEvidenceChecklist)
                });
                foreach (Finding finding in control.Findings)
                {
                    bool collectorFailed = string.Equals(finding.RuleId, CollectorRunner.CollectorFailedRuleId, StringComparison.Ordinal);
                    result.Findings.Add(new AuditFinding
                    {
                        ControlId = control.ControlId,
                        RuleId = finding.RuleId,
                        FilePath = finding.FilePath.Replace('\\', '/'),
                        line = finding.line,
                        severity = finding.severity,
                        Message = collectorFailed ? CollectorFailedMessage : finding.Message,
                        Remediation = finding.Remediation
                    });
                }
            }

            result.Findings.Sort(CompareFindings);
            result.NewFailingControls = NewFailures(run, request.BaselineFailingControls);
        }

        private static void AddArtifacts(AuditResult result, AuditProfileInfo profile, ComplianceRun run, AppStoreReadiness? stores)
        {
            result.Artifacts["json"] = ComplianceJson.Serialize(run);
            result.Artifacts["sarif"] = SarifExport.ToSarif(run);
            if (profile.framework == ComplianceFramework.Iso27001)
            {
                result.Artifacts["soa"] = StatementOfApplicabilityDraft.FromRun(run).ToMarkdown();
            }

            if (stores != null && string.Equals(profile.Id, AuditProfiles.AppStoreApple, StringComparison.Ordinal))
            {
                result.Artifacts["apple-privacy-label"] = stores.ApplePrivacyLabel.ToPasteText();
            }

            if (stores != null && string.Equals(profile.Id, AuditProfiles.AppStoreGoogle, StringComparison.Ordinal))
            {
                result.Artifacts["google-data-safety"] = stores.GoogleDataSafety.ToPasteText();
            }
        }

        private static int CompareFindings(AuditFinding left, AuditFinding right)
        {
            int order = string.CompareOrdinal(left.ControlId, right.ControlId);
            if (order == 0)
            {
                order = string.CompareOrdinal(left.RuleId, right.RuleId);
            }

            if (order == 0)
            {
                order = string.CompareOrdinal(left.FilePath, right.FilePath);
            }

            if (order == 0)
            {
                order = left.line.CompareTo(right.line);
            }

            return order == 0 ? string.CompareOrdinal(left.Message, right.Message) : order;
        }

        private static void Complete(AuditResult result, AuditRequest request, AuditProfileInfo profile, CollectorContext context)
        {
            AppStoreReadiness? stores = null;
            ComplianceRun run;
            if (profile.framework == ComplianceFramework.AppStores)
            {
                stores = AppStoreAuditor.Audit(context, ToolVersion);
                run = string.Equals(profile.Id, AuditProfiles.AppStoreApple, StringComparison.Ordinal) ? stores.Apple : stores.Google;
            }
            else
            {
                run = AuditFramework(profile.framework, context);
            }

            context.CancellationToken.ThrowIfCancellationRequested();
            Project(result, run, request);
            if (request.includeArtifacts)
            {
                AddArtifacts(result, profile, run, stores);
            }

            ControlResult? broken = run.Controls.Find(control => control.Findings.Exists(finding => string.Equals(finding.RuleId, CollectorRunner.CollectorFailedRuleId, StringComparison.Ordinal)));
            if (broken != null)
            {
                // A collector that threw was not evaluated, so the run rests on partial evidence and cannot pass.
                LogMessage.Warning("AuditRunner.Run: audit " + result.RunId + " is incomplete because collector " + broken.ControlId + " did not complete.");
                result.outcome = AuditOutcome.Incomplete;
                result.Error = "The control " + broken.ControlId + " could not be evaluated, so the audit is incomplete.";
                return;
            }

            result.outcome = AuditResult.OutcomeFromControls(result.Controls);
        }

        private static AuditResult Incomplete(AuditResult result, AuditProfileInfo profile, Exception ex)
        {
            LogMessage.Error("AuditRunner.Run: audit " + result.RunId + " (" + profile.Id + ") did not complete.", ex);
            return Refuse(result, AuditOutcome.Incomplete, DescribeIncomplete(ex));
        }

        private static List<string>? NewFailures(ComplianceRun run, List<string>? baseline)
        {
            if (baseline == null)
            {
                return null;
            }

            HashSet<string> known = new HashSet<string>(baseline, StringComparer.Ordinal);
            return run.Controls.FindAll(control => control.status == ControlStatus.Fail && !known.Contains(control.ControlId)).ConvertAll(control => control.ControlId);
        }

        private static AuditResult Refuse(AuditResult result, AuditOutcome outcome, string? error)
        {
            result.outcome = outcome;
            result.Error = error;
            result.Controls.Clear();
            result.Findings.Clear();
            result.Counts.Clear();
            result.Artifacts.Clear();
            result.NewFailingControls = null;
            result.Validate();
            return result;
        }

        private static string RuleSetVersion()
        {
            Version? version = typeof(AuditRunner).Assembly.GetName().Version;
            if (version == null)
            {
                throw new InvalidOperationException("The compliance library has no assembly version.");
            }
            return version.ToString(3);
        }

        private static bool TryValidate(AuditRequest request, out AuditProfileInfo? profile, out ScanOptions? options, out string? error)
        {
            options = null;
            error = null;
            if (!AuditProfiles.TryResolve(request.Profile, out profile) || profile == null)
            {
                error = "The profile '" + request.Profile + "' is not one of the ids AuditProfiles.List returns.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(request.RootPath) || !Directory.Exists(request.RootPath))
            {
                error = "The checkout to audit does not exist.";
                return false;
            }

            if (request.maxFiles < 1)
            {
                error = "The file limit must be at least 1.";
                return false;
            }

            if (request.ExcludePatterns == null)
            {
                error = "The request has no exclude list.";
                return false;
            }

            try
            {
                options = new ScanOptions(request.ExcludePatterns, request.maxFiles, ScanOptions.DefaultTextCacheBytes);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("AuditRunner.Run: an exclude glob was rejected.", ex);
                error = "An exclude glob is not valid (" + ex.GetType().Name + ").";
                return false;
            }
            return true;
        }
    }
}
