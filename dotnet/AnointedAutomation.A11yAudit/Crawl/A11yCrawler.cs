// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Crawl
{
    /// <summary>
    /// Collects the pages a site owner asked for, from a sitemap or an explicit list, reads every one through the shared
    /// guarded fetcher, runs the rules on each HTML page and returns one deterministic site result. The crawl never
    /// follows a link, never leaves the site host and never reads a page robots.txt disallows, so two runs over the same
    /// site read the same pages in the same order.
    /// </summary>
    public static class A11yCrawler
    {
        /// <summary>Crawls a site named by <paramref name="siteUrl"/> and audits its pages.</summary>
        /// <param name="siteUrl">The absolute http or https site URL. It is stored on the options.</param>
        /// <param name="options">How to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the crawl.</param>
        /// <returns>The site result, in plan order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The options do not name a usable crawl.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An option is outside its range.</exception>
        public static Task<A11ySiteResult> RunAsync(string siteUrl, A11yCrawlOptions options, CancellationToken cancellationToken)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            options.SiteUrl = siteUrl;
            return RunAsync(options, cancellationToken);
        }

        /// <summary>Crawls the site the options name and audits its pages.</summary>
        /// <param name="options">How to crawl. Not null.</param>
        /// <param name="cancellationToken">Cancels the crawl.</param>
        /// <returns>The site result, in plan order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The options do not name a usable crawl.</exception>
        /// <exception cref="ArgumentOutOfRangeException">An option is outside its range.</exception>
        public static async Task<A11ySiteResult> RunAsync(A11yCrawlOptions options, CancellationToken cancellationToken)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            options.Validate();

            string start = UrlGuard.Normalize(options.SiteUrl);
            Uri startUri = new Uri(start, UriKind.Absolute);
            string origin = startUri.GetLeftPart(UriPartial.Authority);
            List<A11yFinding> siteFindings = new List<A11yFinding>();

            GuardedFetcher fetcher = CreateFetcher(options);
            RobotsRules robots = await ReadRobotsAsync(fetcher, options, origin, siteFindings, cancellationToken)
                .ConfigureAwait(false);

            List<string> candidates = await ReadCandidatesAsync(fetcher, options, siteFindings, cancellationToken)
                .ConfigureAwait(false);

            List<string> planned = new List<string>();
            int skippedByCap = Plan(startUri, candidates, options.maxPages, planned, siteFindings);

            int skippedByRobots = 0;
            List<string> allowed = new List<string>();
            for (int i = 0; i < planned.Count; i++)
            {
                Uri page = new Uri(planned[i], UriKind.Absolute);
                if (!robots.IsAllowed(page.PathAndQuery))
                {
                    skippedByRobots++;
                    siteFindings.Add(Finding(
                        CrawlerFindingIds.RobotsDisallowed,
                        A11yStatus.NeedsReview,
                        A11yImpact.Minor,
                        planned[i],
                        "The robot rule file of the site keeps this page out of the check."));
                    continue;
                }

                allowed.Add(planned[i]);
            }

            GuardedFetchResult[] answers = await FetchPagesAsync(fetcher, options, allowed, cancellationToken)
                .ConfigureAwait(false);

            List<A11yPageResult> pages = new List<A11yPageResult>(allowed.Count);
            List<(PageContext Context, string Html)> parsed = new List<(PageContext, string)>();
            for (int i = 0; i < answers.Length; i++)
            {
                AuditPage(answers[i], pages, parsed, siteFindings);
            }

            if (parsed.Count > 0)
            {
                siteFindings.AddRange(A11yEngine.EvaluateSite(parsed.AsReadOnly()));
            }

            return new A11ySiteResult(
                options.SiteUrl,
                pages.AsReadOnly(),
                siteFindings.AsReadOnly(),
                skippedByCap,
                skippedByRobots);
        }

        /// <summary>Builds the shared guarded fetcher from the options, so this kit has no HTTP code of its own.</summary>
        /// <param name="options">The crawl options.</param>
        /// <returns>The fetcher to read through.</returns>
        private static GuardedFetcher CreateFetcher(A11yCrawlOptions options)
        {
            TimeSpan timeout = TimeSpan.FromSeconds(options.timeoutSeconds);
            if (options.Handler == null)
            {
                return GuardedFetcher.Create(options.UserAgent, timeout, options.maxPageBytes, options.maxRedirects, options.allowPrivateHosts);
            }

            return new GuardedFetcher(
                options.Handler,
                timeout,
                options.maxPageBytes,
                options.maxRedirects,
                options.allowPrivateHosts,
                options.UserAgent);
        }

        /// <summary>
        /// Reads robots.txt once, and turns an unreadable file into a full disallow, because RFC 9309 treats an
        /// unreachable robots.txt as "no page may be read".
        /// </summary>
        /// <param name="fetcher">The fetcher.</param>
        /// <param name="options">The crawl options.</param>
        /// <param name="origin">The site origin, which holds robots.txt.</param>
        /// <param name="siteFindings">The site findings to add to.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The rules of the site.</returns>
        private static async Task<RobotsRules> ReadRobotsAsync(
            GuardedFetcher fetcher,
            A11yCrawlOptions options,
            string origin,
            List<A11yFinding> siteFindings,
            CancellationToken cancellationToken)
        {
            if (!options.respectRobots)
            {
                return RobotsRules.AllowAll();
            }

            string robotsUrl = origin + "/robots.txt";
            GuardedFetchResult answer = await fetcher.FetchAsync(robotsUrl, cancellationToken).ConfigureAwait(false);
            bool unavailable = answer.Failure != null
                && (answer.statusCode == null || answer.statusCode.Value >= 500);
            if (answer.statusCode != null && answer.statusCode.Value >= 500)
            {
                unavailable = true;
            }

            if (unavailable)
            {
                LogMessage.Warning(
                    "A11yCrawler.ReadRobotsAsync: robots.txt could not be read for " + origin
                    + ", so no page is read: " + answer.Failure);
                siteFindings.Add(Finding(
                    CrawlerFindingIds.RobotsUnavailable,
                    A11yStatus.NeedsReview,
                    A11yImpact.Serious,
                    robotsUrl,
                    "The robot rule file could not be read, so no page was checked. RFC 9309 treats an unreachable "
                    + "robots.txt as a full disallow."));
                return RobotsRules.DisallowAll();
            }

            return RobotsRules.Parse(answer.Body, ProductToken(options.UserAgent));
        }

        /// <summary>
        /// Reads the page URLs from the sitemap or the list the caller gave, in the order it names them.
        /// </summary>
        /// <param name="fetcher">The fetcher.</param>
        /// <param name="options">The crawl options.</param>
        /// <param name="siteFindings">The site findings to add to.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The candidate URLs, in order.</returns>
        private static async Task<List<string>> ReadCandidatesAsync(
            GuardedFetcher fetcher,
            A11yCrawlOptions options,
            List<A11yFinding> siteFindings,
            CancellationToken cancellationToken)
        {
            List<string> candidates = new List<string>();
            if (options.sourceKind == A11ySourceKind.UrlList)
            {
                if (options.Urls != null)
                {
                    for (int i = 0; i < options.Urls.Count; i++)
                    {
                        candidates.Add(options.Urls[i]);
                    }
                }
                return candidates;
            }

            string sitemapUrl = options.SitemapUrl == null ? string.Empty : options.SitemapUrl;
            GuardedFetchResult sitemap = await fetcher.FetchAsync(sitemapUrl, cancellationToken).ConfigureAwait(false);
            if (sitemap.Failure != null)
            {
                LogMessage.Warning("A11yCrawler.ReadCandidatesAsync: the sitemap " + sitemapUrl + " failed: " + sitemap.Failure);
                siteFindings.Add(Finding(
                    CrawlerFindingIds.PageFailed,
                    A11yStatus.Failed,
                    A11yImpact.Serious,
                    sitemapUrl,
                    "The sitemap could not be read, so no page was found to check: " + sitemap.Failure));
                return candidates;
            }

            IReadOnlyList<string> locations = SitemapLocations(sitemap.Body);
            for (int i = 0; i < locations.Count; i++)
            {
                candidates.Add(locations[i]);
            }

            return candidates;
        }

        /// <summary>
        /// Turns the candidate URLs into the plan: one entry per exact URL, in sitemap or list order, never leaving the
        /// site host and never reading more than the page cap.
        /// </summary>
        /// <param name="startUri">The site URL, whose host the plan must stay on.</param>
        /// <param name="candidates">The URLs the sitemap or the caller named.</param>
        /// <param name="maxPages">The page cap.</param>
        /// <param name="planned">The plan to fill.</param>
        /// <param name="siteFindings">The site findings to add to.</param>
        /// <returns>How many candidates the page cap left out.</returns>
        private static int Plan(
            Uri startUri,
            List<string> candidates,
            int maxPages,
            List<string> planned,
            List<A11yFinding> siteFindings)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int skippedByCap = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                string url;
                if (!TryNormalize(candidates[i], out url))
                {
                    LogMessage.Warning(
                        "A11yCrawler.Plan: the page URL '" + candidates[i]
                        + "' is not an absolute http or https URL, so the crawl left it out.");
                    continue;
                }

                Uri page = new Uri(url, UriKind.Absolute);
                bool isPrivate = UrlGuard.IsBlockedAddress(page.Host);
                if (!isPrivate && !string.Equals(page.Host, startUri.Host, StringComparison.OrdinalIgnoreCase))
                {
                    siteFindings.Add(Finding(
                        CrawlerFindingIds.ForeignHost,
                        A11yStatus.NeedsReview,
                        A11yImpact.Minor,
                        url,
                        "The page address is on another host, so the crawl did not read it."));
                    continue;
                }

                if (!seen.Add(url))
                {
                    continue;
                }
                if (planned.Count >= maxPages)
                {
                    skippedByCap++;
                    continue;
                }

                planned.Add(url);
            }

            return skippedByCap;
        }

        /// <summary>
        /// Reads every planned page: at once up to the concurrency, or one at a time with the delay between them. The
        /// answers are stored by plan index, so the completion order cannot change the result.
        /// </summary>
        /// <param name="fetcher">The fetcher.</param>
        /// <param name="options">The crawl options.</param>
        /// <param name="urls">The planned URLs.</param>
        /// <param name="cancellationToken">Cancels the reads.</param>
        /// <returns>One answer per URL, in plan order.</returns>
        private static async Task<GuardedFetchResult[]> FetchPagesAsync(
            GuardedFetcher fetcher,
            A11yCrawlOptions options,
            List<string> urls,
            CancellationToken cancellationToken)
        {
            GuardedFetchResult[] answers = new GuardedFetchResult[urls.Count];
            if (urls.Count == 0)
            {
                return answers;
            }

            if (options.delayBetweenRequestsMs > 0)
            {
                for (int i = 0; i < urls.Count; i++)
                {
                    answers[i] = await FetchPageAsync(fetcher, options, urls[i], cancellationToken).ConfigureAwait(false);
                    if (i + 1 < urls.Count)
                    {
                        await Task.Delay(options.delayBetweenRequestsMs, cancellationToken).ConfigureAwait(false);
                    }
                }

                return answers;
            }

            using (SemaphoreSlim gate = new SemaphoreSlim(options.concurrency, options.concurrency))
            {
                Task[] workers = new Task[urls.Count];
                for (int i = 0; i < urls.Count; i++)
                {
                    workers[i] = FetchIntoAsync(i, urls[i], fetcher, options, gate, answers, cancellationToken);
                }

                await Task.WhenAll(workers).ConfigureAwait(false);
            }

            return answers;
        }

        /// <summary>Reads one page while holding a slot of the concurrency gate.</summary>
        /// <param name="index">The plan index of the page.</param>
        /// <param name="url">The URL to read.</param>
        /// <param name="fetcher">The fetcher.</param>
        /// <param name="options">The crawl options.</param>
        /// <param name="gate">The concurrency gate.</param>
        /// <param name="answers">The answers to fill.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>A task that ends when the page is read.</returns>
        private static async Task FetchIntoAsync(
            int index,
            string url,
            GuardedFetcher fetcher,
            A11yCrawlOptions options,
            SemaphoreSlim gate,
            GuardedFetchResult[] answers,
            CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                answers[index] = await FetchPageAsync(fetcher, options, url, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        /// Reads one page, after the caller's resolver has had a chance to show that the host is a private address.
        /// </summary>
        /// <param name="fetcher">The fetcher.</param>
        /// <param name="options">The crawl options.</param>
        /// <param name="url">The URL to read.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The answer, or a typed failure when the guard refused the host.</returns>
        private static async Task<GuardedFetchResult> FetchPageAsync(
            GuardedFetcher fetcher,
            A11yCrawlOptions options,
            string url,
            CancellationToken cancellationToken)
        {
            if (options.ResolveHost != null && !options.allowPrivateHosts)
            {
                IReadOnlyList<IPAddress> addresses = await options.ResolveHost(url, cancellationToken).ConfigureAwait(false);
                if (addresses != null)
                {
                    for (int i = 0; i < addresses.Count; i++)
                    {
                        if (UrlGuard.IsBlockedAddress(addresses[i].ToString()))
                        {
                            return new GuardedFetchResult(
                                url,
                                null,
                                null,
                                null,
                                string.Empty,
                                0,
                                false,
                                "The host of " + url + " resolves to the private address " + addresses[i]
                                    + ", so the crawler will not read it.");
                        }
                    }
                }
            }

            return await fetcher.FetchAsync(url, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Turns one answer into a page result: a failed page, a page that is not HTML, or a page the rules read.
        /// </summary>
        /// <param name="answer">The answer.</param>
        /// <param name="pages">The page results to add to.</param>
        /// <param name="parsed">The HTML pages the site rules read.</param>
        /// <param name="siteFindings">The site findings to add to.</param>
        private static void AuditPage(
            GuardedFetchResult answer,
            List<A11yPageResult> pages,
            List<(PageContext Context, string Html)> parsed,
            List<A11yFinding> siteFindings)
        {
            if (answer.Failure != null)
            {
                LogMessage.Warning("A11yCrawler.AuditPage: the page " + answer.Url + " failed: " + answer.Failure);
                pages.Add(new A11yPageResult(
                    answer.Url,
                    answer.FinalUrl,
                    answer.statusCode,
                    answer.ContentType,
                    answer.bytesRead,
                    answer.truncated,
                    answer.Failure,
                    Array.Empty<A11yFinding>()));
                siteFindings.Add(Finding(
                    CrawlerFindingIds.PageFailed,
                    A11yStatus.Failed,
                    A11yImpact.Serious,
                    answer.Url,
                    "The page could not be read: " + answer.Failure));
                return;
            }

            if (!IsHtml(answer))
            {
                pages.Add(new A11yPageResult(
                    answer.Url,
                    answer.FinalUrl,
                    answer.statusCode,
                    answer.ContentType,
                    answer.bytesRead,
                    answer.truncated,
                    "The page is not HTML, so no rule could read it.",
                    Array.Empty<A11yFinding>()));
                siteFindings.Add(Finding(
                    CrawlerFindingIds.PageNotHtml,
                    A11yStatus.NeedsReview,
                    A11yImpact.Minor,
                    answer.Url,
                    "The page is not HTML, so the rules left it out. Check the file yourself."));
                return;
            }

            string finalUrl = answer.FinalUrl == null ? answer.Url : answer.FinalUrl;
            PageContext context = new PageContext(finalUrl, answer.truncated);
            pages.Add(new A11yPageResult(
                answer.Url,
                answer.FinalUrl,
                answer.statusCode,
                answer.ContentType,
                answer.bytesRead,
                answer.truncated,
                null,
                A11yEngine.EvaluatePage(answer.Body, context)));
            parsed.Add((context, answer.Body));

            if (answer.truncated)
            {
                siteFindings.Add(Finding(
                    CrawlerFindingIds.PageTruncated,
                    A11yStatus.NeedsReview,
                    A11yImpact.Moderate,
                    finalUrl,
                    "The page was longer than the byte cap, so the rules read only its first part. Raise the byte cap to "
                    + "check the rest, or expect problems past the cut."));
            }
        }

        /// <summary>Tells whether an answer carries an HTML page a rule can read.</summary>
        /// <param name="answer">The answer.</param>
        /// <returns>True for a text/html or application/xhtml+xml answer, or an HTML body when no type is given.</returns>
        private static bool IsHtml(GuardedFetchResult answer)
        {
            if (string.IsNullOrWhiteSpace(answer.ContentType))
            {
                return answer.Body.TrimStart().StartsWith("<", StringComparison.Ordinal);
            }

            string type = answer.ContentType.Trim();
            return type.StartsWith("text/html", StringComparison.OrdinalIgnoreCase)
                || type.StartsWith("application/xhtml+xml", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Reads the URLs a sitemap names, in document order.</summary>
        /// <param name="xml">The sitemap text.</param>
        /// <returns>The locations, in order, or an empty list when it names none.</returns>
        private static IReadOnlyList<string> SitemapLocations(string xml)
        {
            List<string> locations = new List<string>();
            int index = 0;
            while (index < xml.Length)
            {
                int open = xml.IndexOf("<loc>", index, StringComparison.OrdinalIgnoreCase);
                if (open < 0)
                {
                    break;
                }

                int close = xml.IndexOf("</loc>", open, StringComparison.OrdinalIgnoreCase);
                if (close < 0)
                {
                    break;
                }

                string location = WebUtility.HtmlDecode(xml.Substring(open + 5, close - open - 5).Trim());
                index = close + 6;
                if (location.Length > 0)
                {
                    locations.Add(location);
                }
            }

            return locations;
        }

        /// <summary>Normalizes a candidate URL, and says whether it is one the crawl may read.</summary>
        /// <param name="candidate">The URL as the sitemap or the caller gave it.</param>
        /// <param name="url">The normalized URL, or an empty string.</param>
        /// <returns>True for an absolute http or https URL.</returns>
        private static bool TryNormalize(string candidate, out string url)
        {
            Uri? parsed;
            if (string.IsNullOrWhiteSpace(candidate)
                || !Uri.TryCreate(candidate.Trim(), UriKind.Absolute, out parsed)
                || parsed == null
                || (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    && !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                url = string.Empty;
                return false;
            }

            url = UrlGuard.Normalize(candidate);
            return true;
        }

        /// <summary>Reads the product token of a user agent, which is the part before the first space or slash.</summary>
        /// <param name="userAgent">The user agent. Not null or blank.</param>
        /// <returns>The product token, lower case.</returns>
        private static string ProductToken(string userAgent)
        {
            string trimmed = userAgent.Trim();
            int end = trimmed.Length;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] == ' ' || trimmed[i] == '/' || trimmed[i] == '(')
                {
                    end = i;
                    break;
                }
            }

            string token = trimmed.Substring(0, end);
            if (token.Length == 0)
            {
                return RobotsRules.DefaultAgentToken;
            }

            return token.ToLowerInvariant();
        }

        /// <summary>Builds a crawler finding, which is not a WCAG rule and carries no selector of a page element.</summary>
        /// <param name="ruleId">The crawler finding id.</param>
        /// <param name="status">Failed or NeedsReview.</param>
        /// <param name="impact">How much it matters.</param>
        /// <param name="url">The URL it concerns.</param>
        /// <param name="message">Plain-language explanation and fix.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(
            string ruleId,
            A11yStatus status,
            A11yImpact impact,
            string url,
            string message)
        {
            return new A11yFinding(ruleId, status, impact, url, "site", "<site>", message, 1, 1, A11ySource.Native);
        }
    }
}
