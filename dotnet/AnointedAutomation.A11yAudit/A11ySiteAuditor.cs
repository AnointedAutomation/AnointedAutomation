// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Axe;
using AnointedAutomation.A11yAudit.Crawl;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Runs a whole audit in one call: crawl the site with the guarded fetcher, run the native page rules on every page,
    /// merge any imported axe-core results, run the site rules and return one typed result. A page that cannot be read is
    /// a page result with a failure, never a throw, so one bad link cannot stop a report.
    /// </summary>
    public static class A11ySiteAuditor
    {
        /// <summary>The rule id of the finding that says a page was cut at the byte cap.</summary>
        public const string TruncatedPageRuleId = "page-truncated";

        /// <summary>Runs a site audit with the default crawl options.</summary>
        /// <param name="startUrl">The absolute http or https URL to start from.</param>
        /// <param name="fetcher">The guarded fetcher. Not null.</param>
        /// <param name="cancellationToken">Cancels the audit.</param>
        /// <returns>The site result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="fetcher"/> is null.</exception>
        public static Task<A11ySiteResult> RunAsync(string startUrl, GuardedFetcher fetcher, CancellationToken cancellationToken)
        {
            return RunAsync(startUrl, new CrawlOptions(), fetcher, null, cancellationToken);
        }

        /// <summary>Runs a site audit.</summary>
        /// <param name="startUrl">The absolute http or https URL to start from.</param>
        /// <param name="options">How far to crawl. Not null.</param>
        /// <param name="fetcher">The guarded fetcher. Not null.</param>
        /// <param name="imports">
        /// The axe-core results to merge, or null for none. The audit runs first and the pages are matched by URL, so an
        /// import for a page the crawl did not read is added as a new page.
        /// </param>
        /// <param name="cancellationToken">Cancels the audit.</param>
        /// <returns>The site result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="fetcher"/> is null.</exception>
        public static async Task<A11ySiteResult> RunAsync(
            string startUrl,
            CrawlOptions options,
            GuardedFetcher fetcher,
            IReadOnlyList<AxePageResults>? imports,
            CancellationToken cancellationToken)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (fetcher == null)
            {
                throw new ArgumentNullException(nameof(fetcher));
            }

            CrawlOutcome crawl = await new SiteCrawler(fetcher)
                .CrawlAsync(startUrl, options, cancellationToken)
                .ConfigureAwait(false);

            List<A11yFinding> siteFindings = new List<A11yFinding>();
            List<A11yPageResult> pages = new List<A11yPageResult>(crawl.Pages.Count);
            List<(PageContext Context, string Html)> parsed = new List<(PageContext, string)>();
            EvaluatePages(crawl, pages, siteFindings, parsed);

            if (parsed.Count > 0)
            {
                siteFindings.AddRange(A11yEngine.EvaluateSite(parsed.AsReadOnly()));
            }

            A11ySiteResult site = new A11ySiteResult(
                startUrl,
                pages.AsReadOnly(),
                siteFindings.AsReadOnly(),
                crawl.pagesSkippedByCap,
                crawl.pagesSkippedByRobots);

            if (imports != null && imports.Count > 0)
            {
                return AxeResultsImporter.Merge(site, imports);
            }

            return site;
        }

        /// <summary>Evaluates every crawled page and adds the truncated-page finding.</summary>
        /// <param name="crawl">The pages the crawl read.</param>
        /// <param name="pages">The page results to fill.</param>
        /// <param name="siteFindings">The site findings to fill.</param>
        /// <param name="parsed">The parsed pages the site rules read.</param>
        private static void EvaluatePages(
            CrawlOutcome crawl,
            List<A11yPageResult> pages,
            List<A11yFinding> siteFindings,
            List<(PageContext Context, string Html)> parsed)
        {
            for (int i = 0; i < crawl.Pages.Count; i++)
            {
                GuardedFetchResult page = crawl.Pages[i];
                if (!page.IsHtml())
                {
                    pages.Add(new A11yPageResult(
                        page.Url,
                        page.FinalUrl,
                        page.statusCode,
                        page.ContentType,
                        page.bytesRead,
                        page.truncated,
                        page.Failure == null ? "The page is not HTML, so no rule could read it." : page.Failure,
                        Array.Empty<A11yFinding>()));
                    continue;
                }

                PageContext context = new PageContext(page.FinalUrl == null ? page.Url : page.FinalUrl, page.truncated);
                IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(page.Body, context);

                pages.Add(new A11yPageResult(
                    page.Url,
                    page.FinalUrl,
                    page.statusCode,
                    page.ContentType,
                    page.bytesRead,
                    page.truncated,
                    null,
                    findings));

                if (page.truncated)
                {
                    siteFindings.Add(new A11yFinding(
                        TruncatedPageRuleId,
                        A11yStatus.NeedsReview,
                        A11yImpact.Minor,
                        context.PageUrl,
                        "html > body",
                        "<body>",
                        "The page was longer than the byte cap, so the rules read only its first part. Raise the byte cap to check the rest.",
                        1,
                        1,
                        A11ySource.Native));
                }

                parsed.Add((context, page.Body));
            }
        }
    }
}
