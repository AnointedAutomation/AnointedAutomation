// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// A DNS lookup that could not be answered: the name does not exist, the server refused or timed out, or the answer
    /// exceeded the implementation's limits. A check turns this into a finding for a normal audit outcome; it is
    /// thrown only by a resolver.
    /// </summary>
    public sealed class DnsResolutionException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What failed and for which name or address.</param>
        public DnsResolutionException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception with an underlying cause.</summary>
        /// <param name="message">What failed and for which name or address.</param>
        /// <param name="innerException">The underlying DNS or socket failure.</param>
        public DnsResolutionException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
