// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Deliverability.Dns;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Deliverability.Dkim
{
    internal static class DnsNames
    {
        /// <summary>Normalizes a DNS name: trimmed, one trailing dot removed, lower case.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The normalized name.</returns>
        internal static string NormalizeName(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }
    }
}
