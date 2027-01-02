// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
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
}
