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
        /// <summary>The rule id of the finding that says a page was cut at the byte cap, shared with the crawler.</summary>
        public const string TruncatedPageRuleId = CrawlerFindingIds.PageTruncated;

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
        /// <param name="importedFindings">Findings imported from axe-core JSON, or null for none.</param>
        /// <param name="cancellationToken">Cancels the audit.</param>
        /// <returns>The site result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="fetcher"/> is null.</exception>
        public static async Task<A11ySiteResult> RunAsync(
            string startUrl,
            CrawlOptions options,
            GuardedFetcher fetcher,
            IReadOnlyList<A11yFinding>? importedFindings,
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
                IReadOnlyList<A11yFinding> native = A11yEngine.EvaluatePage(page.Body, context);
                IReadOnlyList<A11yFinding> merged = native;
                if (importedFindings != null && importedFindings.Count > 0)
                {
                    List<A11yFinding> forThisPage = new List<A11yFinding>();
                    for (int f = 0; f < importedFindings.Count; f++)
                    {
                        if (string.Equals(importedFindings[f].PageUrl, context.PageUrl, StringComparison.Ordinal)
                            || string.Equals(importedFindings[f].PageUrl, page.Url, StringComparison.Ordinal))
                        {
                            forThisPage.Add(importedFindings[f]);
                        }
                    }

                    if (forThisPage.Count > 0)
                    {
                        merged = AxeReportImporter.Merge(native, forThisPage);
                    }
                }

                pages.Add(new A11yPageResult(
                    page.Url,
                    page.FinalUrl,
                    page.statusCode,
                    page.ContentType,
                    page.bytesRead,
                    page.truncated,
                    null,
                    merged));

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

            if (parsed.Count > 0)
            {
                siteFindings.AddRange(A11yEngine.EvaluateSite(parsed.AsReadOnly()));
            }

            return new A11ySiteResult(
                startUrl,
                pages.AsReadOnly(),
                siteFindings.AsReadOnly(),
                crawl.pagesSkippedByCap,
                crawl.pagesSkippedByRobots);
        }
    }
}
