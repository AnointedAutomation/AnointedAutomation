// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>How much of a site a crawl reads, and from where.</summary>
    public sealed class CrawlOptions
    {
        /// <summary>The largest page cap a crawl accepts, so a mistake cannot read a whole site.</summary>
        public const int MaxPageCeiling = 500;

        /// <summary>The default page cap.</summary>
        public const int DefaultMaxPages = 50;

        /// <summary>The longest wait between two page reads, in milliseconds.</summary>
        public const int MaxDelayMs = 600000;

        /// <summary>The most page reads a crawl may have open at once.</summary>
        public const int MaxConcurrency = 16;

        private readonly List<string> _pageUrls;

        /// <summary>Creates crawl options.</summary>
        /// <param name="maxPages">How many pages to audit at most, 1 to <see cref="MaxPageCeiling"/>.</param>
        /// <param name="respectRobots">True to keep out the paths robots.txt disallows.</param>
        /// <param name="useSitemap">True to add the pages of <c>/sitemap.xml</c> to the crawl.</param>
        /// <param name="pageUrls">Extra pages to audit, in the order given. Not null.</param>
        /// <param name="delayMs">
        /// Milliseconds to wait before each page read starts after the first read of the crawl, 0 to
        /// <see cref="MaxDelayMs"/>; 0 reads without waiting.
        /// </param>
        /// <param name="concurrency">How many page reads may be open at once, 1 to <see cref="MaxConcurrency"/>.</param>
        /// <param name="followLinks">True to add every same-host link of a page to the crawl.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The cap is below 1 or above the ceiling, the delay is outside its range, or the concurrency is outside its range.
        /// </exception>
        /// <exception cref="ArgumentNullException"><paramref name="pageUrls"/> is null.</exception>
        public CrawlOptions(
            int maxPages = DefaultMaxPages,
            bool respectRobots = true,
            bool useSitemap = true,
            IReadOnlyList<string>? pageUrls = null,
            int delayMs = 0,
            int concurrency = 1,
            bool followLinks = true)
        {
            if (maxPages < 1 || maxPages > MaxPageCeiling)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxPages),
                    "The page cap must be between 1 and " + MaxPageCeiling.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (delayMs < 0 || delayMs > MaxDelayMs)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(delayMs),
                    "The delay must be between 0 and " + MaxDelayMs.ToString(CultureInfo.InvariantCulture) + " milliseconds.");
            }
            if (concurrency < 1 || concurrency > MaxConcurrency)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(concurrency),
                    "The concurrency must be between 1 and " + MaxConcurrency.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (pageUrls == null)
            {
                pageUrls = Array.Empty<string>();
            }

            this.maxPages = maxPages;
            this.respectRobots = respectRobots;
            this.useSitemap = useSitemap;
            this.delayMs = delayMs;
            this.concurrency = concurrency;
            this.followLinks = followLinks;
            _pageUrls = new List<string>(pageUrls);
        }

        /// <summary>How many pages to audit at most.</summary>
        public int maxPages { get; }

        /// <summary>True to keep out the paths robots.txt disallows.</summary>
        public bool respectRobots { get; }

        /// <summary>True to add the pages of <c>/sitemap.xml</c> to the crawl.</summary>
        public bool useSitemap { get; }

        /// <summary>Extra pages to audit, in the order given.</summary>
        public IReadOnlyList<string> PageUrls { get { return _pageUrls.AsReadOnly(); } }

        /// <summary>
        /// Milliseconds to wait before each page read starts after the first read of the crawl; 0 reads without a pause.
        /// </summary>
        public int delayMs { get; }

        /// <summary>How many page reads may be open at once, 1 to <see cref="MaxConcurrency"/>.</summary>
        public int concurrency { get; }

        /// <summary>True to add every same-host link of a page to the crawl.</summary>
        public bool followLinks { get; }
    }

    /// <summary>What a crawl read: the pages in crawl order and why it stopped before more.</summary>
    public sealed class CrawlOutcome
    {
        /// <summary>Creates an outcome; the crawler calls this.</summary>
        /// <param name="pages">The pages read, in crawl order.</param>
        /// <param name="pagesSkippedByCap">How many pages the cap kept out.</param>
        /// <param name="pagesSkippedByRobots">How many pages robots.txt kept out.</param>
        internal CrawlOutcome(IReadOnlyList<GuardedFetchResult> pages, int pagesSkippedByCap, int pagesSkippedByRobots)
        {
            Pages = pages;
            this.pagesSkippedByCap = pagesSkippedByCap;
            this.pagesSkippedByRobots = pagesSkippedByRobots;
        }

        /// <summary>The pages read, in crawl order.</summary>
        public IReadOnlyList<GuardedFetchResult> Pages { get; }

        /// <summary>How many pages the cap kept out.</summary>
        public int pagesSkippedByCap { get; }

        /// <summary>How many pages robots.txt kept out.</summary>
        public int pagesSkippedByRobots { get; }
    }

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
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            string start = UrlGuard.Normalize(startUrl);
            Uri startUri = new Uri(start, UriKind.Absolute);

            Queue<string> queue = new Queue<string>();
            HashSet<string> queued = new HashSet<string>(StringComparer.Ordinal);
            Enqueue(queue, queued, start);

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
            int readsStarted = 0;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);

            while (queue.Count > 0)
            {
                int capacity = options.maxPages - pages.Count;
                List<string> batch = new List<string>();
                while (batch.Count < options.concurrency && batch.Count < capacity && queue.Count > 0)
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

                    batch.Add(url);
                }

                if (batch.Count == 0)
                {
                    skippedByCap = queue.Count;
                    break;
                }

                GuardedFetchResult[] answers = await FetchBatchAsync(
                    batch,
                    options.delayMs,
                    readsStarted,
                    cancellationToken).ConfigureAwait(false);
                readsStarted += answers.Length;
                for (int i = 0; i < answers.Length; i++)
                {
                    pages.Add(answers[i]);
                    if (options.followLinks)
                    {
                        EnqueueLinks(answers[i], queue, queued);
                    }
                }
            }

            return new CrawlOutcome(pages.AsReadOnly(), skippedByCap, skippedByRobots);
        }

        /// <summary>
        /// Reads the pages of one batch, so a crawl that may run more than one read at once does so. The delay runs
        /// before each read start, except the first read of the whole crawl.
        /// </summary>
        /// <param name="batch">The URLs to read, in crawl order.</param>
        /// <param name="delayMs">How long to wait before each read start after the first, in milliseconds.</param>
        /// <param name="firstReadIndex">How many reads the crawl started before this batch.</param>
        /// <param name="cancellationToken">Cancels the reads.</param>
        /// <returns>The answers, in batch order.</returns>
        private async Task<GuardedFetchResult[]> FetchBatchAsync(
            IReadOnlyList<string> batch,
            int delayMs,
            int firstReadIndex,
            CancellationToken cancellationToken)
        {
            Task<GuardedFetchResult>[] reads = new Task<GuardedFetchResult>[batch.Count];
            for (int i = 0; i < batch.Count; i++)
            {
                // Space the starts out, so a batch of reads does not open every read at the same moment.
                if (delayMs > 0 && firstReadIndex + i > 0)
                {
                    await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
                }

                reads[i] = _fetcher.FetchAsync(batch[i], cancellationToken);
            }

            return await Task.WhenAll(reads).ConfigureAwait(false);
        }

        /// <summary>Adds every same-host link of one page to the queue, in document order.</summary>
        /// <param name="page">The page just read.</param>
        /// <param name="queue">The crawl queue.</param>
        /// <param name="queued">Every URL ever queued.</param>
        private static void EnqueueLinks(GuardedFetchResult page, Queue<string> queue, HashSet<string> queued)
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

                string? link = UrlGuard.ResolveLink(page.Url, href);
                if (link != null)
                {
                    Enqueue(queue, queued, link);
                }
            }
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
    }

    /// <summary>
    /// The part of robots.txt the crawler obeys: the <c>Disallow</c> and <c>Allow</c> rules of the <c>*</c> group and
    /// of our own user agent group, with the longest match winning, so a site that lets a path back in is respected.
    /// </summary>
    internal sealed class RobotsText
    {
        /// <summary>The agent token the crawler names itself with.</summary>
        internal const string AgentName = "anointed-a11y-audit";

        /// <summary>The rules of a site that has no robots.txt, which allow everything.</summary>
        internal static readonly RobotsText AllowAll = new RobotsText(new List<KeyValuePair<bool, string>>());

        private readonly List<KeyValuePair<bool, string>> _rules;

        private RobotsText(List<KeyValuePair<bool, string>> rules)
        {
            _rules = rules;
        }

        /// <summary>Parses robots.txt.</summary>
        /// <param name="text">The file's text.</param>
        /// <returns>The rules of the <c>*</c> and our own agent groups.</returns>
        internal static RobotsText Parse(string text)
        {
            List<KeyValuePair<bool, string>> rules = new List<KeyValuePair<bool, string>>();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool applies = false;
            bool inAgentBlock = false;
            bool lastLineWasAgent = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int comment = line.IndexOf('#');
                if (comment >= 0)
                {
                    line = line.Substring(0, comment);
                }
                line = line.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                int colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();

                if (string.Equals(key, "user-agent", StringComparison.Ordinal))
                {
                    // Consecutive user-agent lines name one group, so the group applies when any of them is ours.
                    if (!lastLineWasAgent)
                    {
                        applies = false;
                    }

                    applies = applies
                        || string.Equals(value, "*", StringComparison.Ordinal)
                        || value.ToLowerInvariant().Contains(AgentName, StringComparison.Ordinal);
                    inAgentBlock = true;
                    lastLineWasAgent = true;
                    continue;
                }

                lastLineWasAgent = false;

                if (!inAgentBlock || !applies)
                {
                    continue;
                }

                if (string.Equals(key, "disallow", StringComparison.Ordinal) && value.Length > 0)
                {
                    rules.Add(new KeyValuePair<bool, string>(false, value));
                }
                else if (string.Equals(key, "allow", StringComparison.Ordinal) && value.Length > 0)
                {
                    rules.Add(new KeyValuePair<bool, string>(true, value));
                }
            }

            return new RobotsText(rules);
        }

        /// <summary>Tells whether the crawler may read a path.</summary>
        /// <param name="pathAndQuery">The path and query of the URL, for example <c>/about?x=1</c>.</param>
        /// <returns>True when no rule, or a longer Allow rule, covers the path.</returns>
        internal bool IsAllowed(string pathAndQuery)
        {
            int bestLength = -1;
            bool allowed = true;
            for (int i = 0; i < _rules.Count; i++)
            {
                KeyValuePair<bool, string> rule = _rules[i];
                if (rule.Value.Length == 0)
                {
                    continue;
                }

                if (!pathAndQuery.StartsWith(rule.Value, StringComparison.Ordinal))
                {
                    continue;
                }

                if (rule.Value.Length > bestLength)
                {
                    bestLength = rule.Value.Length;
                    allowed = rule.Key;
                }
            }

            return allowed;
        }
    }
}
