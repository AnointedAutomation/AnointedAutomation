// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.SEO.Crawling;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public class CrawlPlannerTests
    {
        /// <summary>Proves a URL on another origin is kept out of the plan and reported instead.</summary>
        [Fact]
        public void Plan_ForeignHosts_Excluded()
        {
            CrawlPlan plan = CrawlPlanner.Plan(
                "https://example.com/",
                new[] { "https://example.com/one", "https://other.example/two", "https://example.com/three" },
                25);

            Assert.Equal(new[] { "https://example.com/one", "https://example.com/three" }, plan.Urls);
            Assert.Equal(new[] { "https://other.example/two" }, plan.ForeignHostUrls);
            Assert.Equal(0, plan.skippedByCap);
        }

        /// <summary>Proves a repeated URL is planned once, at its first position.</summary>
        [Fact]
        public void Plan_Duplicates_RemovedKeepingFirst()
        {
            CrawlPlan plan = CrawlPlanner.Plan(
                "https://example.com/",
                new[] { "https://example.com/one", "https://example.com/two", "https://example.com/one" },
                25);

            Assert.Equal(new[] { "https://example.com/one", "https://example.com/two" }, plan.Urls);
            Assert.Equal(0, plan.skippedByCap);
        }

        /// <summary>Proves the page cap keeps the first URLs in order and counts the rest as skipped.</summary>
        [Fact]
        public void Plan_SixtyUrlsCap25_Returns25AndSkipped35()
        {
            List<string> candidates = new List<string>();
            for (int i = 0; i < 60; i++)
            {
                candidates.Add("https://example.com/page" + i);
            }

            CrawlPlan plan = CrawlPlanner.Plan("https://example.com/", candidates, 25);

            Assert.Equal(25, plan.Urls.Count);
            Assert.Equal("https://example.com/page0", plan.Urls[0]);
            Assert.Equal("https://example.com/page24", plan.Urls[24]);
            Assert.Equal(35, plan.skippedByCap);
        }

        /// <summary>Proves a page cap above the hard ceiling is refused instead of being clamped.</summary>
        [Fact]
        public void Plan_MaxPages501_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CrawlPlanner.Plan("https://example.com/", new[] { "https://example.com/one" }, 501));
        }
    }
}
