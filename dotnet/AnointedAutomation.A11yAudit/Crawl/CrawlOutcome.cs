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
}
