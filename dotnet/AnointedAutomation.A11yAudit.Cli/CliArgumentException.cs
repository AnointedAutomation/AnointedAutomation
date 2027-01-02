// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Crawl;

namespace AnointedAutomation.A11yAudit.Cli
{

    /// <summary>A bad argument: the call cannot run, and the tool answers with exit code 2.</summary>
    public sealed class CliArgumentException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">The message for the user.</param>
        public CliArgumentException(string message)
            : base(message)
        {
        }
    }
}
