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
    /// The outcome of one run: the exit code and, when an error ended the run, its cause. The cause is returned rather
    /// than kept in a static, so two runs at the same time cannot read each other's error.
    /// </summary>
    internal sealed class CliRunResult
    {
        /// <summary>Creates the outcome.</summary>
        /// <param name="exitCode">The process exit code.</param>
        /// <param name="cause">The message of the error that ended the run, or null when no error ended it.</param>
        internal CliRunResult(int exitCode, string? cause)
        {
            ExitCode = exitCode;
            Cause = cause;
        }

        /// <summary>The cause of the error that ended the run, or null when the run ended normally.</summary>
        internal string? Cause { get; }

        /// <summary>The process exit code: 0 passed, 1 failed, 2 invalid arguments.</summary>
        internal int ExitCode { get; }
    }
}
