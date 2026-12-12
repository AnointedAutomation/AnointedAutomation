// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// How a crawl collects its pages: where the URLs come from, how many it reads at once, whether robots.txt is
    /// obeyed, and the limits of the shared guarded fetcher. Every value is checked before any request, and an
    /// out-of-range value throws instead of being clamped, so a mistake cannot quietly read a whole site.
    /// </summary>
    public sealed class A11yCrawlOptions
    {
        /// <summary>The largest page cap a crawl accepts, so a mistake cannot read a whole site.</summary>
        public const int MaxPageCeiling = 500;

        /// <summary>The default page cap.</summary>
        public const int DefaultMaxPages = 25;

        /// <summary>The largest number of page requests in flight at once.</summary>
        public const int MaxConcurrency = 16;

        /// <summary>The default number of page requests in flight at once.</summary>
        public const int DefaultConcurrency = 4;

        /// <summary>The largest pause between two requests, in milliseconds.</summary>
        public const int MaxDelayMs = 60000;

        /// <summary>The default byte cap of one page body.</summary>
        public const int DefaultMaxPageBytes = 2000000;

        /// <summary>The default number of redirects one page may take.</summary>
        public const int DefaultMaxRedirects = 5;

        /// <summary>The largest number of redirects one page may take.</summary>
        public const int MaxRedirects = 10;

        /// <summary>The default timeout of one read, in seconds.</summary>
        public const int DefaultTimeoutSeconds = 20;

        /// <summary>The user agent the crawl names itself with, so a site owner can recognise it in a log.</summary>
        public const string DefaultUserAgent = "anointed-a11y-audit/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)";

        /// <summary>The absolute http or https URL the crawl starts from. Required.</summary>
        public string SiteUrl { get; set; } = string.Empty;

        /// <summary>Where the page URLs come from. <see cref="A11ySourceKind.None"/> is refused.</summary>
        public A11ySourceKind sourceKind { get; set; }

        /// <summary>
        /// The absolute http or https sitemap URL, on the same host as <see cref="SiteUrl"/>. Required when
        /// <see cref="sourceKind"/> is <see cref="A11ySourceKind.Sitemap"/> and refused for the other kind.
        /// </summary>
        public string? SitemapUrl { get; set; }

        /// <summary>
        /// The pages to read, in order. Required and non-empty when <see cref="sourceKind"/> is
        /// <see cref="A11ySourceKind.UrlList"/> and refused for the other kind.
        /// </summary>
        public IReadOnlyList<string>? Urls { get; set; }

        /// <summary>How many pages to read at most, 1 to <see cref="MaxPageCeiling"/>. Default 25.</summary>
        public int maxPages { get; set; } = DefaultMaxPages;

        /// <summary>How many page requests may be in flight at once, 1 to 16. Default 4.</summary>
        public int concurrency { get; set; } = DefaultConcurrency;

        /// <summary>True to keep out the paths robots.txt disallows. Default true.</summary>
        public bool respectRobots { get; set; } = true;

        /// <summary>
        /// How long to wait between two page requests, in milliseconds, 0 to 60000. Default 0. A value above 0 reads the
        /// pages one at a time, so <see cref="concurrency"/> does not apply.
        /// </summary>
        public int delayBetweenRequestsMs { get; set; }

        /// <summary>The byte cap of one page body. Default 2000000; more than 0.</summary>
        public int maxPageBytes { get; set; } = DefaultMaxPageBytes;

        /// <summary>How many redirects one page may take, 0 to 10. Default 5.</summary>
        public int maxRedirects { get; set; } = DefaultMaxRedirects;

        /// <summary>How long one read may take, in seconds, 1 to 120. Default 20.</summary>
        public int timeoutSeconds { get; set; } = DefaultTimeoutSeconds;

        /// <summary>
        /// True to let the crawl read a loopback, private or link-local address. Default false: the guarded fetcher
        /// refuses such a host, so a crawl cannot reach a server behind the firewall.
        /// </summary>
        public bool allowPrivateHosts { get; set; }

        /// <summary>
        /// The user agent the crawler sends and the product token robots.txt is matched against. Not blank. Default
        /// <see cref="DefaultUserAgent"/>.
        /// </summary>
        public string UserAgent { get; set; } = DefaultUserAgent;

        /// <summary>
        /// The transport to read through, or null for the real HTTP client. A test passes a fake transport here, so it
        /// runs offline.
        /// </summary>
        public CrawlHttpHandler? Handler { get; set; }

        /// <summary>
        /// Resolves a URL's host to its addresses before the read, or null to skip the lookup. When it is set and any
        /// address is loopback, private or link-local, the page is not requested at all.
        /// </summary>
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>
        /// Checks every option before the first request. A bad value throws and names the option, so no default is
        /// substituted for it and no range is clamped.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// The site URL is blank or is not http or https, the source kind is not Sitemap or UrlList, the sitemap URL or
        /// the URL list is missing, blank or on another host, or the user agent is blank.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The page cap is outside 1 to 500, the concurrency is outside 1 to 16, the delay is outside 0 to 60000, the
        /// byte cap is not positive, the redirect count is outside 0 to 10, or the timeout is outside 1 to 120.
        /// </exception>
        public void Validate()
        {
            Uri? site;
            if (string.IsNullOrWhiteSpace(SiteUrl))
            {
                throw new ArgumentException("A crawl needs the site URL.", nameof(SiteUrl));
            }
            if (!TryAbsoluteHttp(SiteUrl, out site) || site == null)
            {
                throw new ArgumentException("The site URL '" + SiteUrl + "' is not an absolute http or https URL.", nameof(SiteUrl));
            }
            if (sourceKind != A11ySourceKind.Sitemap && sourceKind != A11ySourceKind.UrlList)
            {
                throw new ArgumentException("A crawl needs a source of Sitemap or UrlList.", nameof(sourceKind));
            }
            if (maxPages < 1 || maxPages > MaxPageCeiling)
            {
                throw new ArgumentOutOfRangeException(
                    "maxPages",
                    "The page cap must be from 1 to " + MaxPageCeiling.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (concurrency < 1 || concurrency > MaxConcurrency)
            {
                throw new ArgumentOutOfRangeException(
                    "concurrency",
                    "The concurrency must be from 1 to " + MaxConcurrency.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (delayBetweenRequestsMs < 0 || delayBetweenRequestsMs > MaxDelayMs)
            {
                throw new ArgumentOutOfRangeException(
                    "delayBetweenRequestsMs",
                    "The delay must be from 0 to " + MaxDelayMs.ToString(CultureInfo.InvariantCulture) + " milliseconds.");
            }
            if (maxPageBytes < 1)
            {
                throw new ArgumentOutOfRangeException("maxPageBytes", "The byte cap must be positive.");
            }
            if (maxRedirects < 0 || maxRedirects > MaxRedirects)
            {
                throw new ArgumentOutOfRangeException(
                    "maxRedirects",
                    "The redirect count must be from 0 to " + MaxRedirects.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (timeoutSeconds < 1 || timeoutSeconds > 120)
            {
                throw new ArgumentOutOfRangeException("timeoutSeconds", "The timeout must be from 1 to 120 seconds.");
            }
            if (string.IsNullOrWhiteSpace(UserAgent))
            {
                throw new ArgumentException("A crawl needs a user agent that names it.", nameof(UserAgent));
            }

            if (sourceKind == A11ySourceKind.Sitemap)
            {
                ValidateSitemap(site);
                return;
            }

            ValidateUrls();
        }

        /// <summary>Checks the sitemap URL of a sitemap crawl.</summary>
        /// <param name="site">The site URL.</param>
        /// <exception cref="ArgumentException">The sitemap URL is missing, is not http or https, or is on another host.</exception>
        private void ValidateSitemap(Uri site)
        {
            if (HasUrlList())
            {
                throw new ArgumentException(
                    "A sitemap crawl reads SitemapUrl, so Urls must be left empty.",
                    nameof(Urls));
            }
            if (string.IsNullOrWhiteSpace(SitemapUrl))
            {
                throw new ArgumentException("A sitemap crawl needs the sitemap URL.", nameof(SitemapUrl));
            }

            Uri? sitemap;
            if (!TryAbsoluteHttp(SitemapUrl, out sitemap) || sitemap == null)
            {
                throw new ArgumentException(
                    "The sitemap URL '" + SitemapUrl + "' is not an absolute http or https URL.",
                    nameof(SitemapUrl));
            }
            if (!string.Equals(sitemap.Host, site.Host, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "The sitemap URL must be on the site host " + site.Host + ", not " + sitemap.Host + ".",
                    nameof(SitemapUrl));
            }
        }

        /// <summary>Checks the URL list of a list crawl.</summary>
        /// <exception cref="ArgumentException">The list is missing or empty, or a URL is not http or https.</exception>
        private void ValidateUrls()
        {
            if (!string.IsNullOrWhiteSpace(SitemapUrl))
            {
                throw new ArgumentException(
                    "A URL list crawl reads Urls, so SitemapUrl must be left empty.",
                    nameof(SitemapUrl));
            }
            if (Urls == null || Urls.Count == 0)
            {
                throw new ArgumentException("A URL list crawl needs at least one page URL.", nameof(Urls));
            }

            for (int i = 0; i < Urls.Count; i++)
            {
                Uri? page;
                if (string.IsNullOrWhiteSpace(Urls[i]) || !TryAbsoluteHttp(Urls[i], out page))
                {
                    throw new ArgumentException(
                        "Every page URL must be an absolute http or https URL: " + Urls[i],
                        nameof(Urls));
                }
            }
        }

        /// <summary>Tells whether the URL list is set and holds a URL, so a sitemap crawl can refuse it.</summary>
        /// <returns>True when the list is set and not empty.</returns>
        private bool HasUrlList()
        {
            return Urls != null && Urls.Count > 0;
        }

        /// <summary>Tells whether a string is an absolute http or https URL.</summary>
        /// <param name="url">The string to read.</param>
        /// <param name="uri">The parsed URL, or null.</param>
        /// <returns>True for an absolute http or https URL.</returns>
        private static bool TryAbsoluteHttp(string url, out Uri? uri)
        {
            Uri? parsed;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out parsed) || parsed == null)
            {
                uri = null;
                return false;
            }
            if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                && !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                uri = null;
                return false;
            }

            uri = parsed;
            return true;
        }
    }
}
