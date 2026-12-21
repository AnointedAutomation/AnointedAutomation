// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One audited site: the page results, the counts a report and a CI gate need, and the site-level findings of rules
    /// that compare pages (for example <c>consistent-help</c>) or of the crawler itself (for example
    /// <c>page.truncated</c>). The counts are computed from the pages, so they never disagree with them.
    /// </summary>
    public sealed class A11ySiteResult
    {
        private readonly Dictionary<A11yImpact, int> _failedByImpact;
        private readonly List<A11yRule> _importedRules;
        private readonly List<A11yPageResult> _pages;
        private readonly List<A11yFinding> _siteFindings;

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
            : this(siteUrl, pages, siteFindings, pagesSkippedByCap, pagesSkippedByRobots, Array.Empty<A11yRule>())
        {
        }

        /// <summary>Creates a site result with the imported rules of an axe-core merge, and computes its counts.</summary>
        /// <param name="siteUrl">The absolute URL the audit started from. Not null or blank.</param>
        /// <param name="pages">The audited pages, in crawl order, then any page an axe import added. Not null.</param>
        /// <param name="siteFindings">
        /// The site-level and crawler findings, in document order then rule id. Not null; use an empty list for none.
        /// </param>
        /// <param name="pagesSkippedByCap">How many pages the crawl stopped before because of its page cap. Not negative.</param>
        /// <param name="pagesSkippedByRobots">How many pages robots.txt kept out of the crawl. Not negative.</param>
        /// <param name="importedRules">The rules an axe-core import registered; empty for a native-only run. Not null.</param>
        /// <exception cref="ArgumentException">
        /// The URL is blank, a list is null, or a skipped count is negative.
        /// </exception>
        public A11ySiteResult(
            string siteUrl,
            IReadOnlyList<A11yPageResult> pages,
            IReadOnlyList<A11yFinding> siteFindings,
            int pagesSkippedByCap,
            int pagesSkippedByRobots,
            IReadOnlyList<A11yRule> importedRules)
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
            if (importedRules == null)
            {
                throw new ArgumentException("A site result needs an imported rule list; use an empty one for none.", nameof(importedRules));
            }

            _pages = new List<A11yPageResult>(pages);
            _siteFindings = new List<A11yFinding>(siteFindings);
            _importedRules = new List<A11yRule>(importedRules);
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
        }

        /// <summary>How many failed findings there are per impact, over the pages and the site findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyDictionary<A11yImpact, int> FailedByImpact { get { return _failedByImpact; } }

        /// <summary>The rules an axe-core import registered, one per axe id; empty when no axe results were merged.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyList<A11yRule> ImportedRules { get { return _importedRules.AsReadOnly(); } }

        /// <summary>How many findings on the pages and the site need a person to look.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int needsReviewCount { get; }

        /// <summary>The audited pages, in crawl order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<A11yPageResult> Pages { get { return _pages.AsReadOnly(); } }

        /// <summary>How many pages were audited, including pages that failed to fetch.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int pagesAudited { get { return _pages.Count; } }

        /// <summary>How many pages could not be read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int pagesFailed { get; }

        /// <summary>How many pages the crawl stopped before because of its page cap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int pagesSkippedByCap { get; }

        /// <summary>How many pages robots.txt kept out of the crawl.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int pagesSkippedByRobots { get; }

        /// <summary>The site-level and crawler findings, in document order then rule id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public IReadOnlyList<A11yFinding> SiteFindings { get { return _siteFindings.AsReadOnly(); } }

        /// <summary>The absolute URL the audit started from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string SiteUrl { get; }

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
