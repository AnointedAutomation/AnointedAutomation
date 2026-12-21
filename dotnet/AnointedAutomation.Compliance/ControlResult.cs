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
        [JsonProperty("controlId", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ControlId { get; set; } = string.Empty;

        /// <summary>
        /// The evidence gathered for the control.
        /// </summary>
        [JsonProperty("evidence", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public List<EvidenceItem> Evidence { get; set; } = new List<EvidenceItem>();

        /// <summary>
        /// The problems the control found.
        /// </summary>
        [JsonProperty("findings", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<Finding> Findings { get; set; } = new List<Finding>();

        /// <summary>
        /// The documents or attestations a person must supply for the control.
        /// </summary>
        [JsonProperty("humanEvidenceChecklist", Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<string> HumanEvidenceChecklist { get; set; } = new List<string>();

        /// <summary>
        /// The outcome of the control.
        /// </summary>
        [JsonProperty("status", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ControlStatus status { get; set; }

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [JsonProperty("title", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Throws when the result contradicts itself: no id, a null title, a status that is not a defined member or was
        /// never set, a missing or null list, a null entry in a list, a finding or evidence item that does not validate, a
        /// pass with problems, or human evidence that is missing where it is needed.
        /// </summary>
        /// <exception cref="InvalidOperationException">The result or one of its findings or evidence items is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ControlId))
            {
                throw new InvalidOperationException("A control has no id.");
            }

            if (object.ReferenceEquals(Title, null))
            {
                throw new InvalidOperationException($"Control {ControlId} has a null Title.");
            }

            if (!Enum.IsDefined(typeof(ControlStatus), status))
            {
                throw new InvalidOperationException($"Control {ControlId} has status value {(int)status}, which is not defined.");
            }

            if (status == ControlStatus.Unknown)
            {
                throw new InvalidOperationException($"Control {ControlId} has no status.");
            }

            if (Findings == null)
            {
                throw new InvalidOperationException($"Control {ControlId} has no findings list.");
            }

            if (Evidence == null)
            {
                throw new InvalidOperationException($"Control {ControlId} has no evidence list.");
            }

            if (HumanEvidenceChecklist == null)
            {
                throw new InvalidOperationException($"Control {ControlId} has no human evidence checklist.");
            }

            ValidateStatus();

            ValidateItems();
        }

        private void ValidateItems()
        {
            for (int i = 0; i < Findings.Count; i++)
            {
                Finding? finding = Findings[i];
                if (finding == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} holds a null finding at index {i}.");
                }

                finding.Validate();
            }

            for (int i = 0; i < Evidence.Count; i++)
            {
                EvidenceItem? item = Evidence[i];
                if (item == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} holds a null evidence item at index {i}.");
                }

                item.Validate();
            }

            for (int i = 0; i < HumanEvidenceChecklist.Count; i++)
            {
                if (HumanEvidenceChecklist[i] == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} holds a null human evidence item at index {i}.");
                }
            }
        }

        private void ValidateStatus()
        {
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
