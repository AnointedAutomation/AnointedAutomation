// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// One MX resource record: the preference and the mail exchange host, as the forward DNS and MX checks
    /// (Google and Yahoo require valid forward and reverse DNS) read them.
    /// </summary>
    public sealed class DnsMxRecord
    {
        /// <summary>Creates an MX record.</summary>
        /// <param name="preference">The record preference. Not negative.</param>
        /// <param name="exchange">The mail exchange host name. Not null or empty.</param>
        /// <exception cref="ArgumentException">The preference is negative, or the exchange is missing.</exception>
        public DnsMxRecord(int preference, string exchange)
        {
            if (preference < 0)
            {
                throw new ArgumentException("An MX record preference must not be negative.", nameof(preference));
            }
            if (string.IsNullOrWhiteSpace(exchange))
            {
                throw new ArgumentException("An MX record needs an exchange host.", nameof(exchange));
            }

            Preference = preference;
            Exchange = exchange;
        }

        /// <summary>The record preference.</summary>
        public int Preference { get; }

        /// <summary>The mail exchange host name.</summary>
        public string Exchange { get; }
    }
}
