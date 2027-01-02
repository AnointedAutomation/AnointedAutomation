// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// One page of the findings of a run, in a stable order (control id, rule id, path, line, message).
    /// </summary>
    public sealed class AuditFindingPage
    {
        /// <summary>The findings on this page.</summary>
        public List<AuditFinding> Items { get; set; } = new List<AuditFinding>();

        /// <summary>The cursor of the next page, or null on the last page.</summary>
        public string? NextCursor { get; set; }

        /// <summary>The index of the first finding on this page.</summary>
        public int offset { get; set; }

        /// <summary>The run the page belongs to.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>How many findings the run has in all.</summary>
        public int total { get; set; }
    }
}
