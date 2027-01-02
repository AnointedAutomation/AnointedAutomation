// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Crawl;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>The report format a call asks for.</summary>
    internal enum ReportFormat
    {
        /// <summary>Plain text for a terminal or a plain file.</summary>
        Text = 1,

        /// <summary>Markdown for a pull request or a wiki page.</summary>
        Markdown = 2,

        /// <summary>One HTML page for a person who does not read a terminal.</summary>
        Html = 3,

        /// <summary>The run as JSON, in the shape the npm kit writes.</summary>
        Json = 4,

        /// <summary>SARIF 2.1.0 for code scanning.</summary>
        Sarif = 5
    }
}
