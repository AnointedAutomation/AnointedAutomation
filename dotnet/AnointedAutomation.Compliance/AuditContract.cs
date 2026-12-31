// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// How an audit through <see cref="AuditRunner"/> ended. A transport (process, HTTP, agent tool) reports its own
    /// failures separately; these values describe the audit itself.
    /// </summary>
    public enum AuditOutcome
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The scan completed; no control failed and none needs human evidence.</summary>
        Passed = 1,

        /// <summary>The scan completed and at least one control failed.</summary>
        ControlsFailed = 2,

        /// <summary>The scan completed, no control failed, and at least one control needs human evidence.</summary>
        NeedsHumanEvidence = 3,

        /// <summary>The scan did not complete (file limit, unreadable checkout, a collector that threw); never a pass.</summary>
        Incomplete = 4,

        /// <summary>The caller canceled the scan; no controls are reported.</summary>
        Canceled = 5,

        /// <summary>The request was refused before any file was read.</summary>
        InvalidRequest = 6
    }

    /// <summary>
    /// One audit request: which checkout, which profile and the existing scan options.
    /// </summary>
    public sealed class AuditRequest
    {
        /// <summary>
        /// The ids of controls already failing in a known-good run, or null for no baseline. When given, the result lists
        /// the controls that fail now and are not in this list.
        /// </summary>
        public List<string>? BaselineFailingControls { get; set; }

        /// <summary>
        /// Extra exclude globs, applied on top of <see cref="ScanOptions.DefaultExcludePatterns"/>.
        /// </summary>
        public List<string> ExcludePatterns { get; set; } = new List<string>();

        /// <summary>
        /// Whether to return the full artifacts (run JSON, SARIF and the profile's drafts) in <see cref="AuditResult.Artifacts"/>.
        /// Off by default: artifacts carry evidence lines from the checkout.
        /// </summary>
        public bool includeArtifacts { get; set; }

        /// <summary>
        /// The file limit of the scan.
        /// </summary>
        public int maxFiles { get; set; } = ScanOptions.DefaultMaxScannedFiles;

        /// <summary>
        /// The profile id or alias, see <see cref="AuditProfiles"/>.
        /// </summary>
        public string Profile { get; set; } = string.Empty;

        /// <summary>
        /// The local checkout to audit. The caller decides which directories are approved; the runner reads only under it.
        /// </summary>
        public string RootPath { get; set; } = string.Empty;
    }

    /// <summary>
    /// The summary of one control in an <see cref="AuditResult"/>.
    /// </summary>
    public sealed class AuditControlSummary
    {
        /// <summary>The stable control id.</summary>
        public string ControlId { get; set; } = string.Empty;

        /// <summary>How many findings the control has.</summary>
        public int findingCount { get; set; }

        /// <summary>The documents or attestations a person must supply; code cannot prove them.</summary>
        public List<string> HumanEvidenceChecklist { get; set; } = new List<string>();

        /// <summary>The control status. NeedsHumanEvidence is never folded into Pass or Fail.</summary>
        public ControlStatus status { get; set; }

        /// <summary>The control title.</summary>
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// One finding, flattened for paging: no evidence lines and no source text, only the project relative location.
    /// </summary>
    public sealed class AuditFinding
    {
        /// <summary>The control the finding belongs to.</summary>
        public string ControlId { get; set; } = string.Empty;

        /// <summary>The path relative to the checkout, or empty for the repository as a whole.</summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>The 1-based line, or 0 when the finding is not about one line.</summary>
        public int line { get; set; }

        /// <summary>What is wrong.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>How to fix it.</summary>
        public string Remediation { get; set; } = string.Empty;

        /// <summary>The stable rule id.</summary>
        public string RuleId { get; set; } = string.Empty;

        /// <summary>The severity.</summary>
        public FindingSeverity severity { get; set; }

        /// <summary>
        /// Throws when the finding has no rule or control id, an unknown severity, a negative line, or a path that is
        /// absolute or climbs out of the checkout.
        /// </summary>
        /// <exception cref="InvalidOperationException">The finding is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(RuleId) || string.IsNullOrWhiteSpace(ControlId))
            {
                throw new InvalidOperationException("An audit finding has no rule or control id.");
            }

            if (!Enum.IsDefined(typeof(FindingSeverity), severity) || severity == FindingSeverity.Unknown)
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has no known severity.");
            }

            if (line < 0)
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has a negative line.");
            }

            if (!AuditContract.IsProjectRelative(FilePath))
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has a path that is not relative to the checkout.");
            }
        }
    }

    /// <summary>
    /// One page of the findings of a run, in a stable order (control id, rule id, path, line, message).
    /// </summary>
    public sealed class AuditFindingPage
    {
        /// <summary>The findings on this page.</summary>
        public List<AuditFinding> Items { get; set; } = new List<AuditFinding>();

        /// <summary>The cursor of the next page, or null on the last page.</summary>
        public string? NextCursor { get; set; }

        /// <summary>The index of the first finding on this page.</summary>
        public int offset { get; set; }

        /// <summary>The run the page belongs to.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>How many findings the run has in all.</summary>
        public int total { get; set; }
    }

    /// <summary>
    /// The machine-readable result of one audit. It reports readiness only: it never claims certification, legal advice
    /// or approval, and controls that need documents stay NeedsHumanEvidence.
    /// </summary>
    public sealed class AuditResult
    {
        /// <summary>
        /// The full artifacts by name (<c>json</c>, <c>sarif</c>, <c>soa</c>, <c>apple-privacy-label</c>,
        /// <c>google-data-safety</c>), present only when the request asked for them.
        /// </summary>
        public SortedDictionary<string, string> Artifacts { get; set; } = new SortedDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The version of this contract.</summary>
        public string ContractVersion { get; set; } = AuditContract.Version;

        /// <summary>The control summaries, in run order.</summary>
        public List<AuditControlSummary> Controls { get; set; } = new List<AuditControlSummary>();

        /// <summary>How many controls have each status, by status name.</summary>
        public SortedDictionary<string, int> Counts { get; set; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>The readiness disclaimer.</summary>
        public string Disclaimer { get; set; } = ComplianceRun.DisclaimerText;

        /// <summary>Why the audit did not complete, or null when it did.</summary>
        public string? Error { get; set; }

        /// <summary>
        /// Every finding, normalized and sorted. Not serialized: read it through <see cref="Page"/>, or from the
        /// <c>json</c> artifact.
        /// </summary>
        [JsonIgnore]
        public List<AuditFinding> Findings { get; set; } = new List<AuditFinding>();

        /// <summary>The framework audited, or Unknown when the request was refused.</summary>
        public ComplianceFramework framework { get; set; }

        /// <summary>
        /// The controls failing now that the request's baseline did not list, or null when no baseline was given.
        /// </summary>
        public List<string>? NewFailingControls { get; set; }

        /// <summary>How the audit ended.</summary>
        public AuditOutcome outcome { get; set; }

        /// <summary>The profile id, or the requested name when it was unknown.</summary>
        public string Profile { get; set; } = string.Empty;

        /// <summary>The version of the rules (the library version).</summary>
        public string RuleSetVersion { get; set; } = string.Empty;

        /// <summary>The run id, unique per audit.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>What the scan excluded, skipped as oversized or could not read; null when no scan ran.</summary>
        public ScanScope? Scope { get; set; }

        /// <summary>The version of the tool that ran the audit.</summary>
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// The outcome a finished result must carry for its controls: any failing control gives ControlsFailed, else any
        /// control needing human evidence gives NeedsHumanEvidence, else Passed.
        /// </summary>
        /// <param name="controls">The control summaries.</param>
        /// <returns>The outcome the controls require.</returns>
        public static AuditOutcome OutcomeFromControls(IEnumerable<AuditControlSummary> controls)
        {
            if (controls != null && controls.Any(control => control != null && control.status == ControlStatus.Fail))
            {
                return AuditOutcome.ControlsFailed;
            }

            if (controls != null && controls.Any(control => control != null && control.status == ControlStatus.NeedsHumanEvidence))
            {
                return AuditOutcome.NeedsHumanEvidence;
            }

            return AuditOutcome.Passed;
        }

        /// <summary>
        /// Returns one page of <see cref="Findings"/>.
        /// </summary>
        /// <param name="cursor">Null for the first page, or the <see cref="AuditFindingPage.NextCursor"/> of the last one.</param>
        /// <param name="pageSize">How many findings per page, 1 to <see cref="AuditContract.MaxPageSize"/>.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageSize"/> is out of range.</exception>
        /// <exception cref="ArgumentException"><paramref name="cursor"/> belongs to another run or is malformed.</exception>
        public AuditFindingPage Page(string? cursor, int pageSize)
        {
            if (pageSize < 1 || pageSize > AuditContract.MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), "The page size must be 1 to " + AuditContract.MaxPageSize + ".");
            }

            int offset = cursor == null ? 0 : ParseCursor(cursor);
            AuditFindingPage page = new AuditFindingPage { RunId = RunId, offset = offset, total = Findings.Count };
            int end = Math.Min(Findings.Count, offset + pageSize);
            for (int i = offset; i < end; i++)
            {
                page.Items.Add(Findings[i]);
            }

            page.NextCursor = end < Findings.Count ? RunId + ":" + end.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
            return page;
        }

        /// <summary>
        /// Throws when the result is not consistent: an unknown outcome, missing versions or disclaimer, a completed
        /// outcome with no scope, an incomplete one with no error, or a control or finding that does not validate.
        /// </summary>
        /// <exception cref="InvalidOperationException">The result is not consistent.</exception>
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(AuditOutcome), outcome) || outcome == AuditOutcome.Unknown)
            {
                throw new InvalidOperationException("The audit result has no outcome.");
            }

            if (string.IsNullOrWhiteSpace(ContractVersion) || string.IsNullOrWhiteSpace(Disclaimer) || string.IsNullOrWhiteSpace(RunId))
            {
                throw new InvalidOperationException("The audit result has no contract version, disclaimer or run id.");
            }

            ValidateScope();
            ValidateControls();
            foreach (AuditFinding finding in Findings)
            {
                finding.Validate();
            }

            ValidateOutcome();
        }

        private int ParseCursor(string cursor)
        {
            string prefix = RunId + ":";
            if (!cursor.StartsWith(prefix, StringComparison.Ordinal)
                || !int.TryParse(cursor.Substring(prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int offset)
                || offset > Findings.Count)
            {
                throw new ArgumentException("The cursor does not belong to run " + RunId + ".", nameof(cursor));
            }
            return offset;
        }

        private void ValidateControls()
        {
            if (Controls == null || Counts == null || Artifacts == null || Findings == null)
            {
                throw new InvalidOperationException("The audit result is missing a list.");
            }

            foreach (AuditControlSummary control in Controls)
            {
                if (control == null || string.IsNullOrWhiteSpace(control.ControlId) || !Enum.IsDefined(typeof(ControlStatus), control.status) || control.status == ControlStatus.Unknown)
                {
                    throw new InvalidOperationException("The audit result holds a control with no id or status.");
                }
            }
        }

        private void ValidateOutcome()
        {
            bool finished = outcome == AuditOutcome.Passed || outcome == AuditOutcome.ControlsFailed || outcome == AuditOutcome.NeedsHumanEvidence;
            if (!finished)
            {
                return;
            }

            AuditOutcome expected = OutcomeFromControls(Controls);
            if (outcome != expected)
            {
                throw new InvalidOperationException("The audit result outcome does not follow from its controls.");
            }
        }

        private void ValidateScope()
        {
            bool completed = outcome == AuditOutcome.Passed || outcome == AuditOutcome.ControlsFailed || outcome == AuditOutcome.NeedsHumanEvidence;
            if (completed && Scope == null)
            {
                throw new InvalidOperationException("A completed audit result has no scan scope.");
            }

            if (!completed && string.IsNullOrWhiteSpace(Error))
            {
                throw new InvalidOperationException("An audit result that did not complete has no error.");
            }

            if (Scope != null)
            {
                Scope.Validate();
            }
        }
    }

    /// <summary>
    /// The versioned contract: its version, page bounds and the JSON form of results and pages.
    /// </summary>
    public static class AuditContract
    {
        /// <summary>The largest finding page.</summary>
        public const int MaxPageSize = 500;

        /// <summary>The contract version. A breaking change bumps the major number.</summary>
        public const string Version = "1.0";

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            Converters = new List<JsonConverter> { new StringEnumConverter { AllowIntegerValues = false } }
        };

        /// <summary>
        /// Reads a finding page from JSON and validates it.
        /// </summary>
        /// <param name="json">The JSON.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The JSON holds no page, or the page is not consistent.</exception>
        public static AuditFindingPage DeserializePage(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            AuditFindingPage? page = JsonConvert.DeserializeObject<AuditFindingPage>(json, Settings);
            if (page == null)
            {
                throw new InvalidOperationException("Not an audit finding page.");
            }

            if (string.IsNullOrWhiteSpace(page.RunId))
            {
                throw new InvalidOperationException("The audit finding page has no run id.");
            }

            if (page.Items == null)
            {
                throw new InvalidOperationException("The audit finding page has no findings list.");
            }

            if (page.offset < 0)
            {
                throw new InvalidOperationException("The audit finding page has a negative offset.");
            }

            if (page.total < 0)
            {
                throw new InvalidOperationException("The audit finding page has a negative total.");
            }

            foreach (AuditFinding finding in page.Items)
            {
                if (finding == null)
                {
                    throw new InvalidOperationException("The audit finding page holds a null finding.");
                }

                finding.Validate();
            }

            return page;
        }

        /// <summary>
        /// Reads a result from JSON and validates it.
        /// </summary>
        /// <param name="json">The JSON.</param>
        /// <returns>The result. Its <see cref="AuditResult.Findings"/> is empty, because findings travel as pages.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The JSON holds no result, or the result is not consistent.</exception>
        public static AuditResult DeserializeResult(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            AuditResult? result = JsonConvert.DeserializeObject<AuditResult>(json, Settings);
            if (result == null)
            {
                throw new InvalidOperationException("Not an audit result.");
            }

            result.Validate();
            return result;
        }

        /// <summary>
        /// Validates a result and writes it as JSON.
        /// </summary>
        /// <param name="result">The result.</param>
        /// <returns>The JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The result is not consistent.</exception>
        public static string Serialize(AuditResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            result.Validate();
            return JsonConvert.SerializeObject(result, Settings);
        }

        /// <summary>
        /// Validates every finding on a page and writes it as JSON.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <returns>The JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="page"/> is null.</exception>
        /// <exception cref="InvalidOperationException">A finding is not consistent.</exception>
        public static string Serialize(AuditFindingPage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException(nameof(page));
            }

            foreach (AuditFinding finding in page.Items)
            {
                finding.Validate();
            }
            return JsonConvert.SerializeObject(page, Settings);
        }

        /// <summary>
        /// Tells whether a path is empty or relative to the checkout without climbing out of it.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>True for an empty or project relative path.</returns>
        internal static bool IsProjectRelative(string? path)
        {
            if (path == null)
            {
                return false;
            }

            if (path.Length == 0)
            {
                return true;
            }

            if (Path.IsPathRooted(path) || path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("\\", StringComparison.Ordinal)
                || (path.Length > 1 && path[1] == ':'))
            {
                return false;
            }

            return Array.TrueForAll(path.Replace('\\', '/').Split('/'), segment => !string.Equals(segment, "..", StringComparison.Ordinal));
        }
    }
}
