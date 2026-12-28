// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using AnointedAutomation.SEO.Meta;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace AnointedAutomation.SEO.Audit
{
    internal static class AuditUrls
    {
        /// <summary>True when the value is an absolute http or https URL.</summary>
        internal static bool IsHttpUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
                && (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }
    }
}
