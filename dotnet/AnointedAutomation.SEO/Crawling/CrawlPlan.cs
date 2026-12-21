// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>
    /// What a crawl will read: the same-origin URLs in plan order up to the page cap, the URLs that were left out
    /// because they belong to another origin, and how many same-origin URLs the cap skipped.
    /// </summary>
    public sealed class CrawlPlan
    {
        /// <summary>Creates a plan.</summary>
        /// <param name="urls">The URLs to read, in plan order.</param>
        /// <param name="foreignHostUrls">The URLs on another origin, in input order.</param>
        /// <param name="skippedByCap">How many same-origin URLs the page cap skipped.</param>
        internal CrawlPlan(IReadOnlyList<string> urls, IReadOnlyList<string> foreignHostUrls, int skippedByCap)
        {
            Urls = urls;
            ForeignHostUrls = foreignHostUrls;
            this.skippedByCap = skippedByCap;
        }

        /// <summary>The URLs that belong to another origin, in input order, each one once.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> ForeignHostUrls { get; }

        /// <summary>How many same-origin URLs the page cap skipped.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int skippedByCap { get; }

        /// <summary>The URLs to read, in plan order, never more than the page cap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> Urls { get; }
    }
}
