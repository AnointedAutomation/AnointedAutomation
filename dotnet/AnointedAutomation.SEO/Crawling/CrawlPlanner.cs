// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>
    /// Turns a candidate URL list into a crawl plan: same-origin URLs only, each URL once, in the order they were given,
    /// cut at the page cap. The cap has a hard ceiling, so no caller can plan an unbounded crawl.
    /// </summary>
    public static class CrawlPlanner
    {
        /// <summary>The most pages one plan may hold, whatever the caller asks for.</summary>
        public const int HardPageCeiling = 500;

        /// <summary>Plans a crawl of the given candidate URLs.</summary>
        /// <param name="siteUrl">The absolute http or https site URL whose origin bounds the crawl.</param>
        /// <param name="candidateUrls">The URLs to consider, in the order they were read.</param>
        /// <param name="maxPages">How many pages to plan, from 1 to <see cref="HardPageCeiling"/>.</param>
        /// <returns>The plan: the URLs to read, the foreign-origin URLs and the count the cap skipped.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="candidateUrls"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="siteUrl"/> is not an absolute http or https URL.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPages"/> is outside 1 to <see cref="HardPageCeiling"/>.</exception>
        public static CrawlPlan Plan(string siteUrl, IReadOnlyList<string> candidateUrls, int maxPages)
        {
            if (candidateUrls == null)
            {
                throw new ArgumentNullException(nameof(candidateUrls));
            }
            if (!IsAbsoluteHttpUrl(siteUrl))
            {
                throw new ArgumentException("The site URL must be an absolute http or https URL.", nameof(siteUrl));
            }
            if (maxPages < 1 || maxPages > HardPageCeiling)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPages), "maxPages must be from 1 to " + HardPageCeiling + ".");
            }
            Uri site = new Uri(siteUrl);
            List<string> sameOrigin = new List<string>();
            List<string> foreign = new List<string>();
            CollectCandidates(candidateUrls, site, sameOrigin, foreign);
            int take = sameOrigin.Count < maxPages ? sameOrigin.Count : maxPages;
            List<string> urls = new List<string>();
            for (int i = 0; i < take; i++)
            {
                urls.Add(sameOrigin[i]);
            }
            return new CrawlPlan(urls, foreign, sameOrigin.Count - take);
        }

        private static void CollectCandidates(IReadOnlyList<string> candidateUrls, Uri site, List<string> sameOrigin, List<string> foreign)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> seenForeign = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < candidateUrls.Count; i++)
            {
                string url = candidateUrls[i];
                if (IsSameOrigin(url, site))
                {
                    if (seen.Add(url))
                    {
                        sameOrigin.Add(url);
                    }
                    continue;
                }
                if (seenForeign.Add(url))
                {
                    foreign.Add(url);
                }
            }
        }

        private static bool IsAbsoluteHttpUrl(string? url)
        {
            Uri? parsed;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed))
            {
                return false;
            }
            return string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);
        }

        /// <summary>True when a URL has the scheme, host and port of the site, so it is the same origin.</summary>
        private static bool IsSameOrigin(string url, Uri site)
        {
            Uri? target;
            if (!Uri.TryCreate(url, UriKind.Absolute, out target))
            {
                return false;
            }
            return string.Equals(target.Scheme, site.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(target.DnsSafeHost, site.DnsSafeHost, StringComparison.OrdinalIgnoreCase)
                && target.Port == site.Port;
        }
    }
}
