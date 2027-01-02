// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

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
}
