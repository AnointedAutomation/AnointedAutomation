// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One control in the app-store audit catalog: what it checks, which store it belongs to and how to fix it.
    /// </summary>
    public sealed class AppStoreControlDefinition
    {
        /// <summary>
        /// The stable id of the control, which is also the rule id of its findings.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// True when the control always needs a person to submit or attest something in the store console.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public bool NeedsHumanEvidence { get; set; }

        /// <summary>
        /// The store the control belongs to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public AppStoreProfile profile { get; set; }

        /// <summary>
        /// What the owner must change when the control fails.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The published requirement the control maps to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Title { get; set; } = string.Empty;
    }
}
