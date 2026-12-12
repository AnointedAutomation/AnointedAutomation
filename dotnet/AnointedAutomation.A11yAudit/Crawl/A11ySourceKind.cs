// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// Where a crawl gets its page URLs. <see cref="None"/> is the undetermined value and is refused, so no hidden
    /// default picks the mode for the person running the audit; the caller names the source.
    /// </summary>
    public enum A11ySourceKind
    {
        /// <summary>Not determined; a crawl refuses it.</summary>
        None = 0,

        /// <summary>Read the URLs from the site's XML sitemap, in document order.</summary>
        Sitemap = 1,

        /// <summary>Use the exact URL list the caller gave, in the order given.</summary>
        UrlList = 2
    }
}
