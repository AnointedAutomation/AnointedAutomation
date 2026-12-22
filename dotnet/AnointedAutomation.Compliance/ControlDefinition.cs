// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>Describes a control and its required evidence.</summary>
    public abstract class ControlDefinition
    {
        /// <summary>
        /// The stable id of the control, which is also the rule id of its findings.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// True when the control always reports <see cref="ControlStatus.NeedsHumanEvidence"/>, because no code can
        /// prove a policy, a training record, a contract or physical security.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public bool NeedsHumanEvidence { get; set; }

        /// <summary>
        /// What the owner must change when the control fails.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The framework criterion or clause the control maps to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Title { get; set; } = string.Empty;
    }
}
