// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.WebCrawling;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.BotDefense
{
    /// <summary>Covers #698: the default good crawlers come from the one crawler catalog the SEO robots policy also uses.</summary>
    public class CrawlerCatalogTests
    {

        [Fact]
        public void DefaultGoodCrawlersAreFreshCopies()
        {
            List<GoodCrawler> first = BotDefenseOptions.DefaultGoodCrawlers();
            first[0].HostSuffixes.Add(".evil.example");

            List<GoodCrawler> second = BotDefenseOptions.DefaultGoodCrawlers();

            Assert.DoesNotContain(".evil.example", second[0].HostSuffixes);
            Assert.DoesNotContain(".evil.example", CrawlerCatalog.All[0].HostSuffixes);
        }
        [Fact]
        public void DefaultGoodCrawlersAreTheCatalogSearchEngines()
        {
            List<GoodCrawler> defaults = BotDefenseOptions.DefaultGoodCrawlers();
            CrawlerEntry[] searchEngines = CrawlerCatalog.OfKind(CrawlerKind.SearchEngine);

            Assert.Equal(searchEngines.Length, defaults.Count);
            for (int i = 0; i < searchEngines.Length; i++)
            {
                Assert.Equal(searchEngines[i].Name, defaults[i].Name);
                Assert.Equal(searchEngines[i].UserAgentToken, defaults[i].UserAgentFragment);
                Assert.Equal(searchEngines[i].HostSuffixes, defaults[i].HostSuffixes);
                Assert.Equal(searchEngines[i].SignatureAgentOrigins, defaults[i].SignatureAgentOrigins);
            }
        }

        [Fact]
        public void DefaultGoodCrawlersKeepTheirReverseDnsSuffixes()
        {
            List<GoodCrawler> defaults = BotDefenseOptions.DefaultGoodCrawlers();

            Assert.Equal(new[] { "Googlebot", "Bingbot", "Applebot", "YandexBot", "Baiduspider" }, Names(defaults));
            Assert.Equal(new[] { ".googlebot.com", ".google.com" }, defaults[0].HostSuffixes);
            Assert.Equal("bingbot", defaults[1].UserAgentFragment);
            Assert.Equal(new[] { ".search.msn.com" }, defaults[1].HostSuffixes);
            Assert.Equal(new[] { ".applebot.apple.com" }, defaults[2].HostSuffixes);
            Assert.Equal(new[] { ".yandex.ru", ".yandex.net", ".yandex.com" }, defaults[3].HostSuffixes);
            Assert.Equal(new[] { ".baidu.com", ".baidu.jp" }, defaults[4].HostSuffixes);
        }

        [Fact]
        public void DefaultGoodCrawlersPassValidation()
        {
            BotDefenseOptions options = new BotDefenseOptions();
            options.UserAgent.Enabled = true;

            options.Validate();

            Assert.Equal(5, options.UserAgent.ResolveGoodCrawlers().Count);
        }

        [Fact]
        public void NoAiCrawlerIsAGoodCrawler()
        {
            List<GoodCrawler> defaults = BotDefenseOptions.DefaultGoodCrawlers();
            CrawlerEntry[] ai = CrawlerCatalog.Ai();

            Assert.NotEmpty(ai);
            for (int i = 0; i < ai.Length; i++)
            {
                Assert.DoesNotContain(defaults, crawler => string.Equals(crawler.Name, ai[i].Name, StringComparison.OrdinalIgnoreCase));
            }
        }

        private static string[] Names(List<GoodCrawler> crawlers)
        {
            string[] names = new string[crawlers.Count];
            for (int i = 0; i < crawlers.Count; i++)
            {
                names[i] = crawlers[i].Name;
            }
            return names;
        }
    }
}
