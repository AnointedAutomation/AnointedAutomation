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
}
