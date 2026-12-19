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
        /// <summary>The default wait between two page reads, in milliseconds: the politeness floor of #860.</summary>
        public const int DefaultDelayMs = 250;

        /// <summary>The default page cap.</summary>
        public const int DefaultMaxPages = 50;

        /// <summary>The longest wait between two page reads, in milliseconds.</summary>
        public const int MaxDelayMs = 600000;

        /// <summary>The largest page cap a crawl accepts, so a mistake cannot read a whole site.</summary>
        public const int MaxPageCeiling = 500;

        private readonly List<string> _pageUrls;

        /// <summary>Creates crawl options.</summary>
        /// <param name="maxPages">How many pages to audit at most, 1 to <see cref="MaxPageCeiling"/>.</param>
        /// <param name="respectRobots">True to keep out the paths robots.txt disallows.</param>
        /// <param name="useSitemap">True to add the pages of <c>/sitemap.xml</c> to the crawl.</param>
        /// <param name="pageUrls">Extra pages to audit, in the order given. Not null.</param>
        /// <param name="delayMs">Milliseconds to wait between two page reads, 0 to <see cref="MaxDelayMs"/>. The default is <see cref="DefaultDelayMs"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">The cap or the delay is outside its range.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="pageUrls"/> is null.</exception>
        public CrawlOptions(
            int maxPages = DefaultMaxPages,
            bool respectRobots = true,
            bool useSitemap = true,
            IReadOnlyList<string>? pageUrls = null,
            int delayMs = DefaultDelayMs)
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
            if (pageUrls == null)
            {
                pageUrls = Array.Empty<string>();
            }

            this.maxPages = maxPages;
            this.respectRobots = respectRobots;
            this.useSitemap = useSitemap;
            this.delayMs = delayMs;
            _pageUrls = new List<string>(pageUrls);
        }

        /// <summary>Milliseconds to wait between two page reads; 0 reads without a pause.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int delayMs { get; }

        /// <summary>How many pages to audit at most.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int maxPages { get; }

        /// <summary>Extra pages to audit, in the order given.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> PageUrls { get { return _pageUrls.AsReadOnly(); } }

        /// <summary>True to keep out the paths robots.txt disallows.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool respectRobots { get; }

        /// <summary>True to add the pages of <c>/sitemap.xml</c> to the crawl.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool useSitemap { get; }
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
            (Queue<string> queue, HashSet<string> queued) = await BuildQueueAsync(start, startUri, options, cancellationToken).ConfigureAwait(false);
            RobotsText robots = await ReadRobotsForAsync(startUri, options, cancellationToken).ConfigureAwait(false);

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

                await WaitBetweenPagesAsync(pages, options, cancellationToken).ConfigureAwait(false);

                GuardedFetchResult page = await _fetcher.FetchAsync(url, cancellationToken).ConfigureAwait(false);
                pages.Add(page);

                if (!page.IsHtml() || page.Body.Length == 0)
                {
                    continue;
                }

                HtmlDocument document = HtmlDocument.Parse(page.Body);
                EnqueueLinks(document, url, queue, queued);
            }

            return new CrawlOutcome(pages.AsReadOnly(), skippedByCap, skippedByRobots);
        }

        /// <summary>Builds the initial queue from the start page, the caller's pages and the sitemap.</summary>
        /// <param name="start">The normalized start URL.</param>
        /// <param name="startUri">The parsed start URL.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the sitemap read.</param>
        /// <returns>The queue and the set of every URL ever queued.</returns>
        private async Task<(Queue<string> Queue, HashSet<string> Queued)> BuildQueueAsync(
            string start,
            Uri startUri,
            CrawlOptions options,
            CancellationToken cancellationToken)
        {
            Queue<string> queue = new Queue<string>();
            HashSet<string> queued = new HashSet<string>(StringComparer.Ordinal);
            Enqueue(queue, queued, start);
            EnqueueRequestedPages(queue, queued, start, options);

            if (options.useSitemap)
            {
                foreach (string page in await ReadSitemapAsync(startUri, cancellationToken).ConfigureAwait(false))
                {
                    Enqueue(queue, queued, page);
                }
            }

            return (queue, queued);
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

        /// <summary>Adds every same-host page link in a document to the queue.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="url">The URL the page was read from.</param>
        /// <param name="queue">The crawl queue.</param>
        /// <param name="queued">Every URL ever queued.</param>
        private static void EnqueueLinks(HtmlDocument document, string url, Queue<string> queue, HashSet<string> queued)
        {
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

        /// <summary>Adds the caller's extra pages to the queue in the order given.</summary>
        /// <param name="queue">The crawl queue.</param>
        /// <param name="queued">Every URL ever queued.</param>
        /// <param name="start">The normalized start URL.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        private static void EnqueueRequestedPages(Queue<string> queue, HashSet<string> queued, string start, CrawlOptions options)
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

        /// <summary>Reads the site's robots.txt rules unless the crawl was told to ignore them.</summary>
        /// <param name="start">The start URL, whose origin holds robots.txt.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The site's rules, or the allow-all rule when robots are ignored.</returns>
        private async Task<RobotsText> ReadRobotsForAsync(Uri start, CrawlOptions options, CancellationToken cancellationToken)
        {
            if (!options.respectRobots)
            {
                return RobotsText.AllowAll;
            }

            return await ReadRobotsAsync(start, cancellationToken).ConfigureAwait(false);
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

        /// <summary>Waits the politeness delay between two page reads, but not before the first.</summary>
        /// <param name="pages">The pages already read.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the wait.</param>
        private static async Task WaitBetweenPagesAsync(List<GuardedFetchResult> pages, CrawlOptions options, CancellationToken cancellationToken)
        {
            if (pages.Count == 0 || options.delayMs == 0)
            {
                return;
            }

            await Task.Delay(options.delayMs, cancellationToken).ConfigureAwait(false);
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
                string line = CleanLine(lines[i]);
                if (line.Length == 0)
                {
                    continue;
                }

                if (!TrySplitDirective(line, out string key, out string value))
                {
                    continue;
                }

                if (string.Equals(key, "user-agent", StringComparison.Ordinal))
                {
                    // Consecutive user-agent lines name one group, so the group applies when any of them is ours.
                    applies = AppliesToAgent(applies, lastLineWasAgent, value);
                    inAgentBlock = true;
                    lastLineWasAgent = true;
                    continue;
                }

                lastLineWasAgent = false;

                if (inAgentBlock && applies)
                {
                    AddRule(key, value, rules);
                }
            }

            return new RobotsText(rules);
        }

        /// <summary>Adds a Disallow or Allow rule when a directive names one with a non-empty value.</summary>
        /// <param name="key">The lower-case directive key.</param>
        /// <param name="value">The trimmed directive value.</param>
        /// <param name="rules">The rule list to add to.</param>
        private static void AddRule(string key, string value, List<KeyValuePair<bool, string>> rules)
        {
            if (value.Length == 0)
            {
                return;
            }
            if (string.Equals(key, "disallow", StringComparison.Ordinal))
            {
                rules.Add(new KeyValuePair<bool, string>(false, value));
            }
            else if (string.Equals(key, "allow", StringComparison.Ordinal))
            {
                rules.Add(new KeyValuePair<bool, string>(true, value));
            }
        }

        /// <summary>Tells whether a user-agent line keeps the current group applying to this crawler.</summary>
        /// <param name="applies">True when the previous agent in the group already matched.</param>
        /// <param name="lastLineWasAgent">True when the previous line was another user-agent line.</param>
        /// <param name="value">The user-agent value.</param>
        /// <returns>True when the group applies to this crawler.</returns>
        private static bool AppliesToAgent(bool applies, bool lastLineWasAgent, string value)
        {
            if (!lastLineWasAgent)
            {
                applies = false;
            }

            return applies
                || string.Equals(value, "*", StringComparison.Ordinal)
                || value.ToLowerInvariant().Contains(AgentName, StringComparison.Ordinal);
        }

        /// <summary>Removes a comment and trims whitespace from one robots.txt line.</summary>
        /// <param name="line">The raw line.</param>
        /// <returns>The cleaned line.</returns>
        private static string CleanLine(string line)
        {
            int comment = line.IndexOf('#');
            if (comment >= 0)
            {
                line = line.Substring(0, comment);
            }

            return line.Trim();
        }

        /// <summary>Splits a robots.txt line at its first colon into a lower-case key and trimmed value.</summary>
        /// <param name="line">The cleaned line.</param>
        /// <param name="key">The lower-case directive key.</param>
        /// <param name="value">The trimmed directive value.</param>
        /// <returns>False when the line has no colon with text before it.</returns>
        private static bool TrySplitDirective(string line, out string key, out string value)
        {
            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                key = string.Empty;
                value = string.Empty;
                return false;
            }

            key = line.Substring(0, colon).Trim().ToLowerInvariant();
            value = line.Substring(colon + 1).Trim();
            return true;
        }
    }
}
