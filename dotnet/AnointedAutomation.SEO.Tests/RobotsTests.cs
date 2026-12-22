// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.Audit;
using AnointedAutomation.SEO.Robots;
using AnointedAutomation.WebCrawling;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers #698: the robots.txt policy builder with AI presets and Content Signals.</summary>
    public class RobotsTests
    {

        [Fact]
        public void AllowAndDisallowNeedAPath()
        {
            RobotsGroup group = new RobotsGroup("*");

            Assert.Throws<ArgumentException>(() => group.Allow(" "));
            Assert.Throws<ArgumentException>(() => group.Disallow(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => group.WithCrawlDelay(-1));
        }

        [Fact]
        public void AllowEverythingWritesTheWildcardGroup()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder().AllowEverything().Build();

            Assert.Equal("User-agent: *\nAllow: /\n", policy.ToText());
        }

        [Fact]
        public void AuditCountsOnlyAiBotsAsAnAiPolicy()
        {
            SeoReport searchOnly = new SeoReport();
            AgentFileChecks.CheckRobots("User-agent: Googlebot\nAllow: /\n", "/robots.txt", searchOnly);
            SeoReport namedAi = new SeoReport();
            AgentFileChecks.CheckRobots("User-agent: Bytespider\nDisallow: /\n", "/robots.txt", namedAi);

            Assert.Contains(searchOnly.Findings, finding => string.Equals(finding.Code, "robots.ai-policy.missing", StringComparison.Ordinal));
            Assert.DoesNotContain(namedAi.Findings, finding => string.Equals(finding.Code, "robots.ai-policy.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void CatalogFindsAUserAgentFragments()
        {
            CrawlerBot? gptBot = CrawlerBots.Find("Mozilla/5.0 (compatible; GPTBot/1.2; +https://openai.com)");
            CrawlerBot? userFetcher = CrawlerBots.Find("ChatGPT-User/1.0");
            CrawlerBot? googlebot = CrawlerBots.Find("Mozilla/5.0 (compatible; Googlebot/2.1)");
            CrawlerBot? appleExtended = CrawlerBots.Find("Applebot-Extended/1.0");
            Assert.NotNull(gptBot);
            Assert.NotNull(userFetcher);
            Assert.NotNull(googlebot);
            Assert.NotNull(appleExtended);
            Assert.Equal("GPTBot", gptBot.Name);
            Assert.Equal(CrawlerCategory.AiUserFetcher, userFetcher.Category);
            Assert.Equal(CrawlerCategory.SearchEngine, googlebot.Category);
            Assert.Equal("Applebot-Extended", appleExtended.Name);
            Assert.Null(CrawlerBots.Find("Mozilla/5.0 (Windows NT 10.0) Firefox/130.0"));
            Assert.Null(CrawlerBots.Find(null));
        }

        [Fact]
        public void CatalogGroupsCrawlersByCategory()
        {
            Assert.Equal(18, CrawlerBots.All.Count);
            Assert.Equal(5, CrawlerBots.SearchEngines.Count);
            Assert.Equal(13, CrawlerBots.Ai.Count);
            Assert.Equal(7, CrawlerBots.Training.Count);
            Assert.Equal(3, CrawlerBots.Search.Count);
            Assert.Equal(3, CrawlerBots.UserFetchers.Count);
            Assert.Equal(CrawlerBots.Ai.Count, CrawlerBots.Training.Count + CrawlerBots.Search.Count + CrawlerBots.UserFetchers.Count);
            for (int i = 0; i < CrawlerBots.SearchEngines.Count; i++)
            {
                Assert.False(CrawlerBots.SearchEngines[i].IsAi);
                Assert.NotEmpty(CrawlerBots.SearchEngines[i].HostSuffixes);
            }
            for (int i = 0; i < CrawlerBots.Ai.Count; i++)
            {
                Assert.True(CrawlerBots.Ai[i].IsAi);
            }
        }

        [Fact]
        public void CrawlDelayIsRenderedInvariantly()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .StartGroup("*").Allow("/").CrawlDelay(1.5)
                .Build();

            Assert.Contains("Crawl-delay: 1.5\n", policy.ToText(), StringComparison.Ordinal);
        }

        [Fact]
        public void CrawlerBotsComeFromTheSharedCatalog()
        {
            IReadOnlyList<CrawlerEntry> shared = CrawlerCatalog.All;

            Assert.Equal(shared.Count, CrawlerBots.All.Count);
            for (int i = 0; i < shared.Count; i++)
            {
                CrawlerBot bot = CrawlerBots.All[i];
                Assert.Equal(shared[i].Name, bot.Name);
                Assert.Equal(new[] { shared[i].UserAgentToken }, bot.UserAgentFragments);
                Assert.Equal(shared[i].HostSuffixes, bot.HostSuffixes);
                Assert.Equal(shared[i].IsAi, bot.IsAi);
                Assert.Equal(shared[i].Kind.ToString(), bot.Category.ToString());
            }
        }

        [Fact]
        public void DefaultPolicyAllowsOnlySearchEnginesAndBlocksEveryAiCrawler()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .SearchEnginesOnly()
                .Sitemap("https://example.com/sitemap.xml")
                .Build();

            Assert.Equal(3, policy.Groups.Count);
            Assert.Equal(new[] { "Googlebot", "Bingbot", "Applebot", "YandexBot", "Baiduspider" }, policy.Groups[0].UserAgents);
            Assert.Equal(new[] { "/" }, policy.Groups[0].Allows);
            Assert.Empty(policy.Groups[0].Disallows);
            Assert.Equal(CrawlerBots.Ai.Count, policy.Groups[1].UserAgents.Count);
            Assert.Equal(new[] { "/" }, policy.Groups[1].Disallows);
            Assert.Empty(policy.Groups[1].Allows);
            Assert.Equal(new[] { "*" }, policy.Groups[2].UserAgents);
            Assert.Equal(new[] { "/" }, policy.Groups[2].Disallows);
            Assert.Equal(ContentSignalValue.Yes, policy.search);
            Assert.Equal(ContentSignalValue.No, policy.aiInput);
            Assert.Equal(ContentSignalValue.No, policy.aiTrain);
            Assert.True(policy.Validate().Passed);
        }

        [Fact]
        public void DefaultPolicyNamesEveryBotTheOwnerListed()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder().SearchEnginesOnly().Build();
            string[] ownerListed = { "GPTBot", "ClaudeBot", "Google-Extended", "CCBot", "OAI-SearchBot", "Claude-SearchBot", "PerplexityBot", "ChatGPT-User" };

            for (int i = 0; i < ownerListed.Length; i++)
            {
                Assert.Contains(ownerListed[i], policy.Groups[1].UserAgents);
                Assert.DoesNotContain(ownerListed[i], policy.Groups[0].UserAgents);
            }
            string text = policy.ToText();
            Assert.Contains("User-agent: Googlebot\nUser-agent: Bingbot\n", text, StringComparison.Ordinal);
            Assert.Contains("User-agent: PerplexityBot\nUser-agent: ChatGPT-User\n", text, StringComparison.Ordinal);
            Assert.Contains("Content-Signal: search=yes, ai-input=no, ai-train=no\n", text, StringComparison.Ordinal);
        }

        [Fact]
        public void EmptyPolicyIsWarned()
        {
            SeoReport report = new RobotsPolicy().Validate();

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "robots.policy.empty", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "robots.sitemap.missing", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "robots.content-signal.missing", StringComparison.Ordinal));
            Assert.True(report.Passed);
        }

        [Fact]
        public void GroupCannotBeStartedWithoutUserAgent()
        {
            Assert.Throws<ArgumentException>(() => new RobotsGroup());
        }

        [Fact]
        public void GroupWithoutRulesIsAnError()
        {
            RobotsPolicy policy = new RobotsPolicy();
            policy.AddGroup("*");

            SeoReport report = policy.Validate();

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "robots.group.no-rules", StringComparison.Ordinal));
            Assert.False(report.Passed);
        }

        [Fact]
        public void LongCrawlDelayWarns()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .StartGroup("*").Allow("/").CrawlDelay(500)
                .Build();

            Assert.Contains(policy.Validate().Findings, finding => string.Equals(finding.Code, "robots.crawl-delay.long", StringComparison.Ordinal));
        }

        [Fact]
        public void PointAgentsToAddsACommentNotADirective()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .PointAgentsTo("https://api.example.com/mcp")
                .SearchEnginesOnly()
                .Build();

            Assert.StartsWith("# AI agents: use https://api.example.com/mcp instead of crawling this site.\n", policy.ToText(), StringComparison.Ordinal);
            Assert.Throws<ArgumentException>(() => new RobotsPolicyBuilder().PointAgentsTo(" "));
        }
        [Fact]
        public void PolicyRendersGroupsSitemapsAndSignals()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .Comment("Generated by AnointedAutomation.SEO")
                .StartGroup("*").Disallow("/private").Allow("/")
                .StartGroup("GPTBot").Disallow("/")
                .Sitemap("https://example.com/sitemap.xml")
                .ContentSignals(ContentSignalValue.Yes, ContentSignalValue.None, ContentSignalValue.No)
                .Build();

            string expected = "# Generated by AnointedAutomation.SEO\n"
                + "\nUser-agent: *\nDisallow: /private\nAllow: /\n"
                + "\nUser-agent: GPTBot\nDisallow: /\n"
                + "\nSitemap: https://example.com/sitemap.xml\n"
                + "\nUser-agent: *\nContent-Signal: search=yes, ai-train=no\n";
            Assert.Equal(expected, policy.ToText());
        }

        [Fact]
        public void RelativeSitemapIsAnError()
        {
            RobotsPolicy policy = new RobotsPolicy();
            policy.AddSitemap("/sitemap.xml");

            SeoReport report = policy.Validate();

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "robots.sitemap.relative", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        [Fact]
        public void SearchPresetAllowsCitationCrawlers()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .AllowSearchAndCitationBots()
                .Build();

            Assert.Equal(3, policy.Groups.Count);
            Assert.Equal("OAI-SearchBot", policy.Groups[0].UserAgents[0]);
            Assert.Equal("PerplexityBot", policy.Groups[2].UserAgents[0]);
            Assert.Equal(ContentSignalValue.Yes, policy.search);
            Assert.Contains("Allow: /", policy.ToText(), StringComparison.Ordinal);
        }

        [Fact]
        public void SeoAndApiMiddlewaresLinkTheSameCatalogFile()
        {
            DirectoryInfo dotnet = FindDotnetRoot();
            string seo = File.ReadAllText(Path.Combine(dotnet.FullName, "AnointedAutomation.SEO", "AnointedAutomation.SEO.csproj"));
            string middlewares = File.ReadAllText(Path.Combine(dotnet.FullName, "AnointedAutomation.APIMiddlewares", "AnointedAutomation.APIMiddlewares.csproj"));
            const string link = "<ProjectReference Include=\"../AnointedAutomation.WebCrawling/AnointedAutomation.WebCrawling.csproj\" />";

            Assert.Contains(link, seo, StringComparison.Ordinal);
            Assert.Contains(link, middlewares, StringComparison.Ordinal);
            Assert.DoesNotContain("AnointedAutomation.APIMiddlewares", seo, StringComparison.Ordinal);
            Assert.DoesNotContain("AnointedAutomation.SEO", middlewares, StringComparison.Ordinal);
        }

        [Fact]
        public void TrainingPresetBlocksEveryTrainingCrawler()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .BlockTrainingBots()
                .Sitemap("https://example.com/sitemap.xml")
                .Build();

            Assert.Equal(CrawlerBots.Training.Count, policy.Groups.Count);
            Assert.Equal("GPTBot", policy.Groups[0].UserAgents[0]);
            Assert.Equal("ClaudeBot", policy.Groups[1].UserAgents[0]);
            Assert.Equal("Google-Extended", policy.Groups[2].UserAgents[0]);
            Assert.Equal(ContentSignalValue.No, policy.aiTrain);
            Assert.Contains("Disallow: /", policy.ToText(), StringComparison.Ordinal);
            Assert.Contains("Content-Signal: ai-train=no", policy.ToText(), StringComparison.Ordinal);
            Assert.True(policy.Validate().Passed);
        }

        [Fact]
        public void UserTriggeredFetchersAreANoteNotARule()
        {
            RobotsPolicy policy = new RobotsPolicyBuilder()
                .NoteUserTriggeredFetchers()
                .Build();

            string text = policy.ToText();
            Assert.Contains("# ChatGPT-User fetches only when a person asks for the page", text, StringComparison.Ordinal);
            Assert.Empty(policy.Groups);
            Assert.DoesNotContain("User-agent: ChatGPT-User", text, StringComparison.Ordinal);
        }

        private static DirectoryInfo FindDotnetRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "AnointedAutomation.WebCrawling", "CrawlerCatalog.cs")))
                {
                    return directory;
                }
                directory = directory.Parent;
            }
            throw new InvalidOperationException("dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs was not found above the test output.");
        }
    }
}
