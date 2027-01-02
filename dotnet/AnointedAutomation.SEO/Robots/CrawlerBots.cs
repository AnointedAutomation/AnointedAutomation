// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.SEO.Robots
{

    /// <summary>
    /// The crawler catalog for the SEO kit, built from the one shared catalog (<c>dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs</c>) that
    /// APIMiddlewares also uses for its default good crawlers, so the robots.txt policy and crawler verification never
    /// drift. Grouped by <see cref="CrawlerCategory"/>: search engines are allowed by the default policy, and every AI
    /// crawler (training, search and citation, user triggered) is blocked (owner decision on #698, 2026-12-09).
    /// </summary>
    public static class CrawlerBots
    {
        private static readonly CrawlerBot[] ActiveCatalog = Build();
        private static readonly CrawlerBot[] AiBots = FilterAi();
        private static readonly CrawlerBot[] SearchBots = Filter(CrawlerCategory.AiSearch);
        private static readonly CrawlerBot[] SearchEngineBots = Filter(CrawlerCategory.SearchEngine);
        private static readonly CrawlerBot[] TrainingBots = Filter(CrawlerCategory.AiTraining);
        private static readonly CrawlerBot[] UserFetcherBots = Filter(CrawlerCategory.AiUserFetcher);

        /// <summary>Every AI crawler and fetcher: <see cref="Training"/>, <see cref="Search"/> and <see cref="UserFetchers"/>.</summary>
        public static IReadOnlyList<CrawlerBot> Ai { get { return AiBots; } }

        /// <summary>Every catalogued crawler, search engines first.</summary>
        public static IReadOnlyList<CrawlerBot> All { get { return ActiveCatalog; } }

        /// <summary>The AI crawlers that answer queries and cite pages (OAI-SearchBot, Claude-SearchBot, PerplexityBot).</summary>
        public static IReadOnlyList<CrawlerBot> Search { get { return SearchBots; } }

        /// <summary>The search engine crawlers (Googlebot, Bingbot, Applebot, YandexBot, Baiduspider).</summary>
        public static IReadOnlyList<CrawlerBot> SearchEngines { get { return SearchEngineBots; } }

        /// <summary>The AI crawlers that train models (GPTBot, ClaudeBot, Google-Extended, CCBot and others).</summary>
        public static IReadOnlyList<CrawlerBot> Training { get { return TrainingBots; } }

        /// <summary>The AI fetchers that load a page when a person asks (ChatGPT-User, Claude-User, Perplexity-User).</summary>
        public static IReadOnlyList<CrawlerBot> UserFetchers { get { return UserFetcherBots; } }

        /// <summary>
        /// Finds the crawler a User-Agent header belongs to. When several fragments match, the longest wins, so
        /// <c>Applebot-Extended</c> is not taken for <c>Applebot</c>.
        /// </summary>
        /// <param name="userAgent">The request's User-Agent header.</param>
        /// <returns>The matching entry, or null when nothing matches.</returns>
        public static CrawlerBot? Find(string? userAgent)
        {
            CrawlerBot? best = null;
            int bestLength = 0;
            for (int i = 0; i < ActiveCatalog.Length; i++)
            {
                int length = ActiveCatalog[i].MatchLength(userAgent);
                if (length > bestLength)
                {
                    best = ActiveCatalog[i];
                    bestLength = length;
                }
            }
            return best;
        }

        private static CrawlerBot[] Build()
        {
            IReadOnlyList<CrawlerEntry> entries = CrawlerCatalog.All;
            CrawlerBot[] bots = new CrawlerBot[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                bots[i] = new CrawlerBot(entries[i]);
            }
            return bots;
        }

        private static CrawlerBot[] Filter(CrawlerCategory category)
        {
            List<CrawlerBot> bots = new List<CrawlerBot>();
            for (int i = 0; i < ActiveCatalog.Length; i++)
            {
                if (ActiveCatalog[i].Category == category)
                {
                    bots.Add(ActiveCatalog[i]);
                }
            }
            return bots.ToArray();
        }

        private static CrawlerBot[] FilterAi()
        {
            List<CrawlerBot> bots = new List<CrawlerBot>();
            for (int i = 0; i < ActiveCatalog.Length; i++)
            {
                if (ActiveCatalog[i].IsAi)
                {
                    bots.Add(ActiveCatalog[i]);
                }
            }
            return bots.ToArray();
        }
    }
}
