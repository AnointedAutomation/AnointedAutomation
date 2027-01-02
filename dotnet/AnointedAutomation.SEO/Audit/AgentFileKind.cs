// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Robots;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>The agent files the URL audit asks for, so one soft-404 rule covers all of them.</summary>
    internal enum AgentFileKind
    {
        /// <summary>Not specified.</summary>
        None = 0,

        /// <summary>The robots policy.</summary>
        Robots,

        /// <summary>The XML sitemap.</summary>
        Sitemap,

        /// <summary>The curated llms.txt index.</summary>
        Llms,

        /// <summary>The machine readable llms.json file.</summary>
        LlmsJson
    }
}
