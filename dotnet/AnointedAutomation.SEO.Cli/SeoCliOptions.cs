// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.SEO.Audit;

using static AnointedAutomation.Utility.CommandLine.ExitCodes;

using static AnointedAutomation.Utility.CommandLine.CommandArguments;

namespace AnointedAutomation.SEO.Cli
{
    /// <summary>The parsed command line.</summary>
    internal sealed class SeoCliOptions
    {
        internal bool AllowPrivateHosts { get; set; }

        internal bool CheckLinks { get; set; } = true;

        internal bool CheckMarkdown { get; set; } = true;

        internal int Concurrency { get; set; } = 4;

        internal int? FailUnder { get; set; }

        internal bool Help { get; set; }

        internal bool Json { get; set; }

        internal int MaxPages { get; set; } = 25;

        internal int MaxUrls { get; set; } = 50;

        internal bool Pages { get; set; }

        internal List<string> PageUrls { get; } = new List<string>();

        internal bool Quiet { get; set; }

        internal string? Target { get; set; }

        internal TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

        internal string? UrlFile { get; set; }

        internal bool Version { get; set; }
    }
}
