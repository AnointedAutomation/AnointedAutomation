// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// Writes a caught DNS failure to <see cref="Trace"/> at warning level before the resolver handles it. The package
    /// takes no logging dependency, so <see cref="Trace"/> is the BCL channel a host can listen to.
    /// </summary>
    internal static class DnsLog
    {
        /// <summary>Logs a failed query with its name, type and nameserver.</summary>
        /// <param name="name">The name queried.</param>
        /// <param name="type">The record type queried.</param>
        /// <param name="server">The nameserver that was asked.</param>
        /// <param name="error">The caught exception.</param>
        internal static void Warning(string name, ushort type, IPAddress server, Exception error)
        {
            string message = "The DNS " + TypeName(type) + " query for " + name + " at "
                + server.ToString() + " failed: " + error.Message;
            Trace.TraceWarning(message);
        }

        /// <summary>Logs a rejected answer with its name and type.</summary>
        /// <param name="name">The name queried.</param>
        /// <param name="type">The record type queried.</param>
        /// <param name="reason">What was wrong with the answer.</param>
        internal static void Warning(string name, ushort type, string reason)
        {
            Trace.TraceWarning("The DNS " + TypeName(type) + " answer for " + name + " was rejected: " + reason);
        }

        /// <summary>The wire type as a name, for the message.</summary>
        /// <param name="type">The record type.</param>
        /// <returns>The name, or the number when it is not one the resolver asks for.</returns>
        private static string TypeName(ushort type)
        {
            switch (type)
            {
                case 1: return "A";
                case 5: return "CNAME";
                case 12: return "PTR";
                case 15: return "MX";
                case 16: return "TXT";
                case 28: return "AAAA";
                default: return type.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}
