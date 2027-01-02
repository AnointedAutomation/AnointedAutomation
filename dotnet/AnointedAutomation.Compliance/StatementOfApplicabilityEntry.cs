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
}
