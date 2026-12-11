// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>
    /// Where the multi-page audit gets its page URLs. There is no undetermined member: the caller must choose a source,
    /// so no hidden default picks the mode (<see cref="PageAuditOptions.Source"/> is nullable and must be set).
    /// </summary>
    public enum PageSource
    {
        /// <summary>Read the URLs from the site's XML sitemap, in document order.</summary>
        Sitemap = 1,

        /// <summary>Use the explicit URL list the caller gave.</summary>
        List = 2
    }
}
