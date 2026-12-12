// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// The finding ids the crawler itself reports. They are not WCAG rules: a page the crawler could not read says
    /// nothing about a success criterion, so these ids stay out of <see cref="RuleRegistry"/> and keep the audit honest.
    /// </summary>
    public static class CrawlerFindingIds
    {
        /// <summary>A page on another host was left out and never requested.</summary>
        public const string ForeignHost = "foreign-host";

        /// <summary>A page was skipped because its content type is not HTML.</summary>
        public const string PageNotHtml = "page.not-html";

        /// <summary>A page could not be read: a status of 400 or more, a blocked host or a failed request.</summary>
        public const string PageFailed = "page.failed";

        /// <summary>A page was longer than the byte cap, so the rules read only its first part.</summary>
        public const string PageTruncated = "page.truncated";

        /// <summary>robots.txt keeps a page out of the crawl.</summary>
        public const string RobotsDisallowed = "robots.disallowed";

        /// <summary>robots.txt could not be read, so no page was read at all.</summary>
        public const string RobotsUnavailable = "robots.unavailable";
    }
}
