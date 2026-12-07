// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The result of one control in a run: its status, what failed and what proves it was checked.
    /// </summary>
    public sealed class ControlResult
    {
        /// <summary>
        /// The id of the control in its framework.
        /// </summary>
        [JsonProperty("controlId")]
        public string ControlId { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// The outcome of the control.
        /// </summary>
        [JsonProperty("status")]
        public ControlStatus status { get; set; }

        /// <summary>
        /// The problems the control found.
        /// </summary>
        [JsonProperty("findings")]
        public List<Finding> Findings { get; set; } = new List<Finding>();

        /// <summary>
        /// The evidence gathered for the control.
        /// </summary>
        [JsonProperty("evidence")]
        public List<EvidenceItem> Evidence { get; set; } = new List<EvidenceItem>();

        /// <summary>
        /// The documents or attestations a person must supply for the control.
        /// </summary>
        [JsonProperty("humanEvidenceChecklist")]
        public List<string> HumanEvidenceChecklist { get; set; } = new List<string>();

        /// <summary>
        /// Throws when the result contradicts itself: a pass with problems, or a status that was never set.
        /// </summary>
        /// <exception cref="InvalidOperationException">The result is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ControlId))
            {
                throw new InvalidOperationException("A control has no id.");
            }

            if (status == ControlStatus.Unknown)
            {
                throw new InvalidOperationException($"Control {ControlId} has no status.");
            }

            if (status == ControlStatus.Pass && Findings.Count > 0)
            {
                throw new InvalidOperationException($"Control {ControlId} is Pass but has findings.");
            }

            if (status == ControlStatus.Pass && HumanEvidenceChecklist.Count > 0)
            {
                throw new InvalidOperationException($"Control {ControlId} is Pass but needs human evidence.");
            }

            if (status == ControlStatus.NeedsHumanEvidence && HumanEvidenceChecklist.Count == 0)
            {
                throw new InvalidOperationException($"Control {ControlId} needs human evidence but has no checklist.");
            }
        }
    }
}
