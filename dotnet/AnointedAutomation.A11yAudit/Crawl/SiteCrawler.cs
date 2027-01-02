// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Crawl
{

    /// <summary>
    /// Collects the pages of one site: the start page, the pages the caller names and the pages of the sitemap, then
    /// every same-host link in document order, breadth first. It reads through <see cref="GuardedFetcher"/>, stops at
    /// the page cap, keeps out what robots.txt disallows and fetches each page once, so two runs over one site read the
    /// same pages in the same order.
    /// </summary>
    public sealed class SiteCrawler
    {
        private readonly GuardedFetcher _fetcher;

        /// <summary>Creates a crawler over a guarded fetcher.</summary>
        /// <param name="fetcher">The fetcher. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="fetcher"/> is null.</exception>
        public SiteCrawler(GuardedFetcher fetcher)
        {
            if (fetcher == null)
            {
                throw new ArgumentNullException(nameof(fetcher));
            }

            _fetcher = fetcher;
        }

        /// <summary>Crawls one site.</summary>
        /// <param name="startUrl">The absolute http or https URL to start from.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the crawl.</param>
        /// <returns>The pages and the skip counts.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The start URL is blank or is not http or https.</exception>
        public async Task<CrawlOutcome> CrawlAsync(string startUrl, CrawlOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);

            string start = UrlGuard.Normalize(startUrl);
            Uri startUri = new Uri(start, UriKind.Absolute);

            Queue<string> queue = new Queue<string>();
            HashSet<string> queued = new HashSet<string>(StringComparer.Ordinal);
            Enqueue(queue, queued, start);

            EnqueueConfiguredPages(queue, queued, start, options);

            if (options.useSitemap)
            {
                foreach (string page in await ReadSitemapAsync(startUri, cancellationToken).ConfigureAwait(false))
                {
                    Enqueue(queue, queued, page);
                }
            }

            RobotsText robots = options.respectRobots
                ? await ReadRobotsAsync(startUri, cancellationToken).ConfigureAwait(false)
                : RobotsText.AllowAll;

            List<GuardedFetchResult> pages = new List<GuardedFetchResult>();
            int skippedByCap = 0;
            int skippedByRobots = 0;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);

            while (queue.Count > 0)
            {
                string url = queue.Dequeue();
                if (!visited.Add(url))
                {
                    continue;
                }

                Uri uri = new Uri(url, UriKind.Absolute);
                if (!robots.IsAllowed(uri.PathAndQuery))
                {
                    skippedByRobots++;
                    continue;
                }

                if (pages.Count >= options.maxPages)
                {
                    skippedByCap = queue.Count + 1;
                    break;
                }

                if (pages.Count > 0 && options.delayMs > 0)
                {
                    await WaitBetweenPagesAsync(options.delayMs, cancellationToken).ConfigureAwait(false);
                }

                GuardedFetchResult page = await _fetcher.FetchAsync(url, cancellationToken).ConfigureAwait(false);
                pages.Add(page);

                EnqueueLinks(queue, queued, url, page);
            }

            return new CrawlOutcome(pages.AsReadOnly(), skippedByCap, skippedByRobots);
        }

        /// <summary>Adds a URL to the queue when it is not already waiting.</summary>
        /// <param name="queue">The crawl queue.</param>
        /// <param name="queued">Every URL ever queued.</param>
        /// <param name="url">The URL to add.</param>
        private static void Enqueue(Queue<string> queue, HashSet<string> queued, string url)
        {
            if (queued.Add(url))
            {
                queue.Enqueue(url);
            }
        }

        private static void EnqueueConfiguredPages(Queue<string> queue, HashSet<string> queued, string start, CrawlOptions options)
        {
            for (int i = 0; i < options.PageUrls.Count; i++)
            {
                string? resolved = UrlGuard.ResolveLink(start, options.PageUrls[i]);
                if (resolved == null && IsAbsoluteHttp(options.PageUrls[i]))
                {
                    resolved = UrlGuard.Normalize(options.PageUrls[i]);
                }
                if (resolved != null)
                {
                    Enqueue(queue, queued, resolved);
                }
            }
        }

        private static void EnqueueLinks(Queue<string> queue, HashSet<string> queued, string url, GuardedFetchResult page)
        {
            if (!page.IsHtml() || page.Body.Length == 0)
            {
                return;
            }

            HtmlDocument document = HtmlDocument.Parse(page.Body);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!string.Equals(element.TagName, "a", StringComparison.Ordinal))
                {
                    continue;
                }

                string? href = element.GetAttribute("href");
                if (href == null)
                {
                    continue;
                }

                string? link = UrlGuard.ResolveLink(url, href);
                if (link != null)
                {
                    Enqueue(queue, queued, link);
                }
            }
        }

        /// <summary>Tells whether a URL is absolute http or https, so a caller's page list can name another host.</summary>
        /// <param name="url">The URL to read.</param>
        /// <returns>True when the URL is absolute http or https.</returns>
        private static bool IsAbsoluteHttp(string url)
        {
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri!)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        /// <summary>Reads robots.txt for the site, or the allow-all rule when the site has none.</summary>
        /// <param name="start">The start URL, whose origin holds robots.txt.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The site's rules.</returns>
        private async Task<RobotsText> ReadRobotsAsync(Uri start, CancellationToken cancellationToken)
        {
            string robotsUrl = start.GetLeftPart(UriPartial.Authority) + "/robots.txt";
            GuardedFetchResult robots = await _fetcher.FetchAsync(robotsUrl, cancellationToken).ConfigureAwait(false);
            if (robots.Failure != null || robots.Body.Length == 0)
            {
                return RobotsText.AllowAll;
            }

            return RobotsText.Parse(robots.Body);
        }

        /// <summary>Reads the pages a sitemap names, in the order it names them.</summary>
        /// <param name="start">The start URL, whose origin holds the sitemap.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The same-host pages of the sitemap, or an empty list when there is no usable sitemap.</returns>
        private async Task<IReadOnlyList<string>> ReadSitemapAsync(Uri start, CancellationToken cancellationToken)
        {
            List<string> pages = new List<string>();
            string sitemapUrl = start.GetLeftPart(UriPartial.Authority) + "/sitemap.xml";
            GuardedFetchResult sitemap = await _fetcher.FetchAsync(sitemapUrl, cancellationToken).ConfigureAwait(false);
            if (sitemap.Failure != null || sitemap.Body.Length == 0)
            {
                return pages;
            }

            int index = 0;
            while (index < sitemap.Body.Length)
            {
                int open = sitemap.Body.IndexOf("<loc>", index, StringComparison.OrdinalIgnoreCase);
                if (open < 0)
                {
                    break;
                }

                int close = sitemap.Body.IndexOf("</loc>", open, StringComparison.OrdinalIgnoreCase);
                if (close < 0)
                {
                    break;
                }

                string loc = sitemap.Body.Substring(open + 5, close - open - 5).Trim();
                index = close + 6;

                if (!IsAbsoluteHttp(loc))
                {
                    continue;
                }

                Uri uri = new Uri(loc, UriKind.Absolute);
                if (!string.Equals(uri.Host, start.Host, StringComparison.OrdinalIgnoreCase)
                    || UrlGuard.IsBlockedAddress(uri.Host))
                {
                    continue;
                }

                pages.Add(UrlGuard.Normalize(loc));
                if (pages.Count >= CrawlOptions.MaxPageCeiling)
                {
                    break;
                }
            }

            return pages;
        }

        private static async Task WaitBetweenPagesAsync(int delayMs, CancellationToken cancellationToken)
        {
            // A timer may fire before the requested interval has elapsed.
            long start = Stopwatch.GetTimestamp();
            int remaining = delayMs;
            do
            {
                await Task.Delay(remaining, cancellationToken).ConfigureAwait(false);
                remaining = delayMs - (int)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            while (remaining > 0);
        }
    }
}
