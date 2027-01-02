// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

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
}
