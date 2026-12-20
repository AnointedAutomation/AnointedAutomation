// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One Annex A control in a Statement of Applicability draft: whether it applies, how it is implemented and the
    /// justification a person reviews before approving the statement.
    /// </summary>
    public sealed class StatementOfApplicabilityEntry
    {
        private const string ApplicabilityEntryPrefix = "The statement of applicability entry ";

        /// <summary>
        /// True when the control applies to this checkout. A control reported <see cref="ControlStatus.NotApplicable"/>
        /// is an exclusion a person must justify.
        /// </summary>
        [JsonProperty("applicable", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool applicable { get; set; }

        /// <summary>
        /// The id of the control, which is also the id of its result in the run.
        /// </summary>
        [JsonProperty("controlId", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ControlId { get; set; } = string.Empty;

        /// <summary>
        /// The evidence the run gathered for the control, one line each.
        /// </summary>
        [JsonProperty("evidence", Order = 6)]
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public List<string> Evidence { get; set; } = new List<string>();

        /// <summary>
        /// Why the control applies or does not, and what the run found. A person must confirm it before approval.
        /// </summary>
        [JsonProperty("justification", Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Justification { get; set; } = string.Empty;

        /// <summary>
        /// The Annex A clause or ISMS clause the control maps to.
        /// </summary>
        [JsonProperty("requirement", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The status the automated run reported, for example <c>Pass</c> or <c>NeedsHumanEvidence</c>.
        /// </summary>
        [JsonProperty("status", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [JsonProperty("title", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Throws when the entry cannot appear in a statement: no id, requirement, title or justification, an unknown
        /// status, or an exclusion that the run did not report as not applicable.
        /// </summary>
        /// <exception cref="InvalidOperationException">The entry is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ControlId))
            {
                throw new InvalidOperationException("A statement of applicability entry has no control id.");
            }

            if (string.IsNullOrWhiteSpace(Requirement))
            {
                throw new InvalidOperationException(ApplicabilityEntryPrefix + ControlId + " has no requirement.");
            }

            if (string.IsNullOrWhiteSpace(Title))
            {
                throw new InvalidOperationException(ApplicabilityEntryPrefix + ControlId + " has no title.");
            }

            if (string.IsNullOrWhiteSpace(Status))
            {
                throw new InvalidOperationException(ApplicabilityEntryPrefix + ControlId + " has no status.");
            }

            if (string.IsNullOrWhiteSpace(Justification))
            {
                throw new InvalidOperationException(ApplicabilityEntryPrefix + ControlId + " has no justification.");
            }

            if (Evidence == null)
            {
                throw new InvalidOperationException(ApplicabilityEntryPrefix + ControlId + " has no evidence list.");
            }

            if (!applicable && !string.Equals(Status, ControlStatus.NotApplicable.ToString(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    ApplicabilityEntryPrefix + ControlId + " is excluded but the run reported " + Status + ".");
            }
        }
    }

    /// <summary>
    /// A draft of the ISO/IEC 27001:2022 Statement of Applicability generated from a readiness run. It is a draft
    /// because only a person can confirm the justifications, approve the exclusions and sign the statement.
    /// </summary>
    public sealed class StatementOfApplicabilityDraft
    {
        /// <summary>
        /// The statement every draft carries, so a reader never mistakes it for an approved statement.
        /// </summary>
        [JsonProperty("disclaimer", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Disclaimer
        {
            get { return ComplianceRun.DisclaimerText; }
        }

        /// <summary>
        /// One entry per control of the ISO/IEC 27001 catalog, in catalog order.
        /// </summary>
        [JsonProperty("entries", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public List<StatementOfApplicabilityEntry> Entries { get; set; } = new List<StatementOfApplicabilityEntry>();

        /// <summary>
        /// When the draft was generated.
        /// </summary>
        [JsonProperty("generatedAt", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateTimeOffset GeneratedAt { get; set; }

        /// <summary>
        /// The checkout the draft was generated from.
        /// </summary>
        [JsonProperty("rootPath", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// The version of the tool that produced the run.
        /// </summary>
        [JsonProperty("toolVersion", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// Generates the draft from a finished ISO/IEC 27001 run.
        /// </summary>
        /// <param name="run">The run to read.</param>
        /// <returns>The draft.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="run"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The run is not an ISO/IEC 27001 run.</exception>
        public static StatementOfApplicabilityDraft FromRun(ComplianceRun run)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (run.framework != ComplianceFramework.Iso27001)
            {
                throw new InvalidOperationException(
                    "A Statement of Applicability is generated from an ISO/IEC 27001 run, not a " + run.framework + " run.");
            }

            StatementOfApplicabilityDraft draft = new StatementOfApplicabilityDraft
            {
                RootPath = run.RootPath,
                ToolVersion = run.ToolVersion,
                GeneratedAt = run.finishedAt
            };

            foreach (ControlResult control in run.Controls)
            {
                FrameworkControlDefinition? definition = Iso27001ControlCatalog.Find(control.ControlId);
                StatementOfApplicabilityEntry entry = new StatementOfApplicabilityEntry
                {
                    ControlId = control.ControlId,
                    Requirement = definition == null ? string.Empty : definition.Requirement,
                    Title = control.Title,
                    applicable = control.status != ControlStatus.NotApplicable,
                    Status = control.status.ToString(),
                    Justification = Justification(control)
                };

                foreach (EvidenceItem evidence in control.Evidence)
                {
                    entry.Evidence.Add(EvidenceLine(evidence.Description, evidence.FilePath, evidence.line));
                }

                foreach (Finding finding in control.Findings)
                {
                    entry.Evidence.Add(EvidenceLine(finding.Message, finding.FilePath, finding.line));
                }

                entry.Validate();
                draft.Entries.Add(entry);
            }

            draft.Validate();
            return draft;
        }

        /// <summary>
        /// Renders the draft as a Markdown table a person can review, edit and approve.
        /// </summary>
        /// <returns>The draft as Markdown.</returns>
        public string ToMarkdown()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("# Statement of Applicability (draft)");
            text.AppendLine();
            text.AppendLine("Framework: ISO/IEC 27001:2022 Annex A");
            text.Append("Root: ");
            text.AppendLine(RootPath);
            text.Append("Tool version: ");
            text.AppendLine(ToolVersion);
            text.Append("Generated: ");
            text.AppendLine(GeneratedAt.ToString("u", CultureInfo.InvariantCulture));
            text.AppendLine();
            text.AppendLine("This is a draft generated from an automated readiness run. A person must review every justification, confirm every exclusion, approve the statement and record who approved it. Readiness only, not a certification.");
            text.AppendLine();
            text.AppendLine("| Control | Annex A reference | Applicable | Status | Justification |");
            text.AppendLine("|---|---|---|---|---|");
            foreach (StatementOfApplicabilityEntry entry in Entries)
            {
                text.Append("| ");
                text.Append(entry.ControlId);
                text.Append(" | ");
                text.Append(Escape(entry.Requirement));
                text.Append(" | ");
                text.Append(entry.applicable ? "Yes" : "No");
                text.Append(" | ");
                text.Append(entry.Status);
                text.Append(" | ");
                text.Append(Escape(entry.Justification));
                text.AppendLine(" |");
            }

            return text.ToString().TrimEnd();
        }

        /// <summary>
        /// Throws when the draft cannot be reviewed: no root, tool version or entries, a null entry, or an entry that
        /// does not validate.
        /// </summary>
        /// <exception cref="InvalidOperationException">The draft is not consistent.</exception>
        public void Validate()
        {
            if (Entries == null)
            {
                throw new InvalidOperationException("The statement of applicability has no entries.");
            }

            if (Entries.Count == 0)
            {
                throw new InvalidOperationException("The statement of applicability has no entries.");
            }

            for (int i = 0; i < Entries.Count; i++)
            {
                StatementOfApplicabilityEntry? entry = Entries[i];
                if (entry == null)
                {
                    throw new InvalidOperationException($"The statement of applicability holds a null entry at index {i}.");
                }

                entry.Validate();
            }
        }

        /// <summary>
        /// Escapes the characters that would break a Markdown table cell.
        /// </summary>
        /// <param name="text">The text to escape.</param>
        /// <returns>The escaped text.</returns>
        private static string Escape(string text)
        {
            return text.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>
        /// Formats one evidence or finding line with its location when it has one.
        /// </summary>
        /// <param name="description">The description.</param>
        /// <param name="filePath">The repository relative path, or null.</param>
        /// <param name="line">The one based line, or 0.</param>
        /// <returns>The formatted line.</returns>
        private static string EvidenceLine(string description, string? filePath, int line)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return description;
            }

            return filePath + (line > 0 ? ":" + line.ToString(CultureInfo.InvariantCulture) : string.Empty) + " " + description;
        }

        /// <summary>
        /// Builds the justification line of one control from what the run found.
        /// </summary>
        /// <param name="control">The control result.</param>
        /// <returns>The justification a person reviews.</returns>
        private static string Justification(ControlResult control)
        {
            switch (control.status)
            {
                case ControlStatus.NotApplicable:
                    return control.Evidence.Count > 0
                        ? control.Evidence[0].Description
                        : "The control does not apply to this checkout.";
                case ControlStatus.Pass:
                    return control.Evidence.Count > 0
                        ? control.Evidence[0].Description
                        : "The automated check passed on the evidence in the checkout.";
                case ControlStatus.NeedsHumanEvidence:
                    if (control.HumanEvidenceChecklist.Count > 0)
                    {
                        return "A person must supply: " + control.HumanEvidenceChecklist[0];
                    }

                    return "A person must supply the document or attestation for this control.";
                default:
                    return control.Findings.Count > 0
                        ? control.Findings[0].Message
                        : "The automated check did not pass, and no finding explains why.";
            }
        }
    }
}
