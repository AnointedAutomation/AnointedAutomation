// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using System;
using System.Linq;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO
{

    /// <summary>The session status API answered something this package cannot read.</summary>
    public class AnointedSessionStatusException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What was wrong.</param>
        public AnointedSessionStatusException(string message) : base(message)
        {
        }
    }

}
