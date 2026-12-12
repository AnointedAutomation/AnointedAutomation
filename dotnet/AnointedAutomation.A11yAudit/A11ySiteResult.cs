// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Report;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One audited site: the page results, the counts a report and a CI gate need, and the site-level findings of rules
    /// that compare pages (for example <c>consistent-help</c>) or of the crawler itself (for example
    /// <c>page.truncated</c>). The counts are computed from the pages, so they never disagree with them.
    /// </summary>
    public sealed class A11ySiteResult
    {
        /// <summary>The largest number of rules and pages a summary lists.</summary>
        private const int SummaryLength = 10;

        private readonly List<A11yPageResult> _pages;
        private readonly List<A11yFinding> _siteFindings;
        private readonly Dictionary<A11yImpact, int> _failedByImpact;

        /// <summary>Creates a site result and computes its counts.</summary>
        /// <param name="siteUrl">The absolute URL the audit started from. Not null or blank.</param>
        /// <param name="pages">The audited pages, in crawl order. Not null.</param>
        /// <param name="siteFindings">
        /// The site-level and crawler findings, in document order then rule id. Not null; use an empty list for none.
        /// </param>
        /// <param name="pagesSkippedByCap">How many pages the crawl stopped before because of its page cap. Not negative.</param>
        /// <param name="pagesSkippedByRobots">How many pages robots.txt kept out of the crawl. Not negative.</param>
        /// <exception cref="ArgumentException">
        /// The URL is blank, the lists are null, or a skipped count is negative.
        /// </exception>
        public A11ySiteResult(
            string siteUrl,
            IReadOnlyList<A11yPageResult> pages,
            IReadOnlyList<A11yFinding> siteFindings,
            int pagesSkippedByCap,
            int pagesSkippedByRobots)
        {
            if (string.IsNullOrWhiteSpace(siteUrl))
            {
                throw new ArgumentException("A site result needs a site URL.", nameof(siteUrl));
            }
            if (pages == null)
            {
                throw new ArgumentException("A site result needs a page list; use an empty one for none.", nameof(pages));
            }
            if (siteFindings == null)
            {
                throw new ArgumentException("A site result needs a site findings list; use an empty one for none.", nameof(siteFindings));
            }
            if (pagesSkippedByCap < 0)
            {
                throw new ArgumentException("A skipped count cannot be negative.", nameof(pagesSkippedByCap));
            }
            if (pagesSkippedByRobots < 0)
            {
                throw new ArgumentException("A skipped count cannot be negative.", nameof(pagesSkippedByRobots));
            }

            _pages = new List<A11yPageResult>(pages);
            _siteFindings = new List<A11yFinding>(siteFindings);
            _failedByImpact = new Dictionary<A11yImpact, int>();

            int needsReview = 0;
            foreach (A11yPageResult page in _pages)
            {
                if (!string.IsNullOrWhiteSpace(page.Failure))
                {
                    pagesFailed++;
                }
                needsReview += CountByStatus(page.Findings, A11yStatus.NeedsReview);
                CountFailures(page.Findings);
            }

            needsReview += CountByStatus(_siteFindings, A11yStatus.NeedsReview);
            CountFailures(_siteFindings);
            needsReviewCount = needsReview;

            SiteUrl = siteUrl;
            this.pagesSkippedByCap = pagesSkippedByCap;
            this.pagesSkippedByRobots = pagesSkippedByRobots;
            TopRules = BuildTopRules();
            WorstPages = BuildWorstPages();
        }

        /// <summary>The absolute URL the audit started from.</summary>
        public string SiteUrl { get; }

        /// <summary>The audited pages, in crawl order.</summary>
        public IReadOnlyList<A11yPageResult> Pages { get { return _pages.AsReadOnly(); } }

        /// <summary>How many pages were audited, including pages that failed to fetch.</summary>
        public int pagesAudited { get { return _pages.Count; } }

        /// <summary>How many pages the crawl stopped before because of its page cap.</summary>
        public int pagesSkippedByCap { get; }

        /// <summary>How many pages robots.txt kept out of the crawl.</summary>
        public int pagesSkippedByRobots { get; }

        /// <summary>How many pages could not be read.</summary>
        public int pagesFailed { get; }

        /// <summary>How many failed findings there are per impact, over the pages and the site findings.</summary>
        public IReadOnlyDictionary<A11yImpact, int> FailedByImpact { get { return _failedByImpact; } }

        /// <summary>How many findings on the pages and the site need a person to look.</summary>
        public int needsReviewCount { get; }

        /// <summary>The site-level and crawler findings, in document order then rule id.</summary>
        public IReadOnlyList<A11yFinding> SiteFindings { get { return _siteFindings.AsReadOnly(); } }

        /// <summary>
        /// Up to ten rules with the most failed findings, most places first and then rule id, so a summary can name what
        /// to fix first.
        /// </summary>
        public IReadOnlyList<(string RuleId, int count)> TopRules { get; }

        /// <summary>
        /// Up to ten pages with the most failed findings, most problems first and then URL. A page with no failed finding
        /// is not a worst page and is left out.
        /// </summary>
        public IReadOnlyList<(string Url, int count)> WorstPages { get; }

        /// <summary>Writes the run as the JSON the npm kit writes, with no timestamp, so two runs are byte-identical.</summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            return A11yJsonReport.Write(this);
        }

        /// <summary>Counts the failed findings of every rule over the pages and the site.</summary>
        /// <returns>Up to ten rules, most failed findings first, then rule id ordinal.</returns>
        private IReadOnlyList<(string RuleId, int count)> BuildTopRules()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            CountByRule(_siteFindings, counts);
            for (int i = 0; i < _pages.Count; i++)
            {
                CountByRule(_pages[i].Findings, counts);
            }

            List<(string RuleId, int count)> rules = new List<(string RuleId, int count)>(counts.Count);
            foreach (KeyValuePair<string, int> entry in counts)
            {
                rules.Add((entry.Key, entry.Value));
            }
            rules.Sort(CompareRuleCounts);
            if (rules.Count > SummaryLength)
            {
                rules.RemoveRange(SummaryLength, rules.Count - SummaryLength);
            }

            return rules.AsReadOnly();
        }

        /// <summary>Counts the failed findings of every page.</summary>
        /// <returns>Up to ten pages, most failed findings first, then URL ordinal.</returns>
        private IReadOnlyList<(string Url, int count)> BuildWorstPages()
        {
            List<(string Url, int count)> pages = new List<(string Url, int count)>();
            for (int i = 0; i < _pages.Count; i++)
            {
                int count = CountFailed(_pages[i].Findings);
                if (count > 0)
                {
                    pages.Add((_pages[i].Url, count));
                }
            }

            pages.Sort(ComparePageCounts);
            if (pages.Count > SummaryLength)
            {
                pages.RemoveRange(SummaryLength, pages.Count - SummaryLength);
            }

            return pages.AsReadOnly();
        }

        /// <summary>Adds the failed findings of one list to the per-rule counts.</summary>
        /// <param name="findings">The findings to read.</param>
        /// <param name="counts">The counts to add to.</param>
        private static void CountByRule(IReadOnlyList<A11yFinding> findings, Dictionary<string, int> counts)
        {
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                if (finding.status != A11yStatus.Failed)
                {
                    continue;
                }

                int count;
                if (!counts.TryGetValue(finding.RuleId, out count))
                {
                    count = 0;
                }
                counts[finding.RuleId] = count + 1;
            }
        }

        /// <summary>Counts the failed findings of one list.</summary>
        /// <param name="findings">The findings to read.</param>
        /// <returns>The number of failed findings.</returns>
        private static int CountFailed(IReadOnlyList<A11yFinding> findings)
        {
            int count = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].status == A11yStatus.Failed)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Orders two rules by failed count, then by rule id.</summary>
        /// <param name="left">The first rule.</param>
        /// <param name="right">The second rule.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareRuleCounts((string RuleId, int count) left, (string RuleId, int count) right)
        {
            int byCount = right.count.CompareTo(left.count);
            if (byCount != 0)
            {
                return byCount;
            }

            return string.CompareOrdinal(left.RuleId, right.RuleId);
        }

        /// <summary>Orders two pages by failed count, then by URL.</summary>
        /// <param name="left">The first page.</param>
        /// <param name="right">The second page.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int ComparePageCounts((string Url, int count) left, (string Url, int count) right)
        {
            int byCount = right.count.CompareTo(left.count);
            if (byCount != 0)
            {
                return byCount;
            }

            return string.CompareOrdinal(left.Url, right.Url);
        }

        /// <summary>Counts findings of one status.</summary>
        /// <param name="findings">The findings to read.</param>
        /// <param name="status">The status to count.</param>
        /// <returns>The number of findings with that status.</returns>
        private static int CountByStatus(IReadOnlyList<A11yFinding> findings, A11yStatus status)
        {
            int count = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].status == status)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Adds the failed findings of one list to the per-impact counts.</summary>
        /// <param name="findings">The findings to read.</param>
        private void CountFailures(IReadOnlyList<A11yFinding> findings)
        {
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                if (finding.status != A11yStatus.Failed)
                {
                    continue;
                }

                int count;
                if (!_failedByImpact.TryGetValue(finding.impact, out count))
                {
                    count = 0;
                }
                _failedByImpact[finding.impact] = count + 1;
            }
        }
    }
}
