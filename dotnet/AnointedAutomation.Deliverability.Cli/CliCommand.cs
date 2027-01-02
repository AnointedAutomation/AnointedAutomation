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
    /// <summary>The command a run carries out. <see cref="None"/> is the undetermined value and a run never dispatches it.</summary>
    internal enum CliCommand
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Check a sending domain.</summary>
        Check = 1,

        /// <summary>Check the unsubscribe headers of a message.</summary>
        Headers = 2,

        /// <summary>Check a 10DLC campaign registration.</summary>
        Sms = 3
    }
}
