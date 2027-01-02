// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace AnointedAutomation.Deliverability.Dns
{

    /// <summary>
    /// A response that cannot be trusted: a bad id or question, a cut message, a forward or looping compression pointer
    /// or an over-long name. The resolver turns it into <see cref="DnsStatus.ServerFail"/> at its own boundary.
    /// </summary>
    public sealed class DnsParseException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong with the response.</param>
        internal DnsParseException(string message)
            : base(message)
        {
        }
    }
}
