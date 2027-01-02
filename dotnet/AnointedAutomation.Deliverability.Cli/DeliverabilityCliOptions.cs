// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Ptr;
using AnointedAutomation.Deliverability.Readiness;
using AnointedAutomation.Deliverability.Spf;
using AnointedAutomation.Deliverability.TenDlc;
using AnointedAutomation.Deliverability.Unsubscribe;
using AnointedAutomation.Logging;

using static AnointedAutomation.Utility.CommandLine.ExitCodes;

using static AnointedAutomation.Utility.CommandLine.CommandArguments;

namespace AnointedAutomation.Deliverability.Cli
{

    /// <summary>
    /// The parsed command line. Every value has meaning: <see cref="Profile"/> is marketing or transactional and is never
    /// chosen by the tool, and a null <see cref="SpamRatePercent"/> or <see cref="TimeoutMs"/> means the caller did not
    /// give them, not a hidden default.
    /// </summary>
    internal sealed class DeliverabilityCliOptions
    {
        internal bool Bulk { get; set; }

        internal CliCommand Command { get; set; }

        internal bool DiscoverSelectors { get; set; }

        internal int? FailUnder { get; set; }

        internal bool Help { get; set; }

        internal bool Json { get; set; }

        internal List<string> Nameservers { get; } = new List<string>();

        internal MessageKind Profile { get; set; }

        internal bool ProfileGiven { get; set; }

        internal List<string> Selectors { get; } = new List<string>();

        internal List<string> SenderIps { get; } = new List<string>();

        internal decimal? SpamRatePercent { get; set; }

        internal string? Target { get; set; }

        internal int? TimeoutMs { get; set; }

        internal bool Version { get; set; }
    }
}
