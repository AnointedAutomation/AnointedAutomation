// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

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
}
