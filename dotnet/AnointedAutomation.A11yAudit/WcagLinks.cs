// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit
{
    internal static class WcagLinks
    {
        private static readonly Uri Standard = new UriBuilder(Uri.UriSchemeHttps, "www.w3.org", -1, "WAI/WCAG22/").Uri;

        internal static string QuickReference { get; } = new Uri(Standard, "quickref/").AbsoluteUri;

        internal static string Understanding { get; } = new Uri(Standard, "Understanding/").AbsoluteUri;
    }
}
