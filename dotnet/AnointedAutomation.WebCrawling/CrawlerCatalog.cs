// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.WebCrawling
{

    /// <summary>
    /// The one crawler catalog shared by the SEO kit (robots.txt policy) and APIMiddlewares (crawler verification).
    /// Owner decision on #698 (2026-12-09): robots.txt allows only search engines and blocks every AI crawler, and AI
    /// agents use the Anointed API or MCP server instead of crawling. Compiled into each package as a linked source
    /// file, so neither package references the other. The JS kit (<c>js/anointed-seo/src/robots.js</c>) mirrors this
    /// list and a parity test reads this file, so keep one entry per line in the form below.
    /// </summary>
    internal static class CrawlerCatalog
    {
        private static readonly string[] EmptyTokens = Array.Empty<string>();

        private static readonly CrawlerEntry[] Entries =
        {
            new CrawlerEntry("Googlebot", "Googlebot", CrawlerKind.SearchEngine, new[] { ".googlebot.com", ".google.com" }, EmptyTokens),
            new CrawlerEntry("Bingbot", "bingbot", CrawlerKind.SearchEngine, new[] { ".search.msn.com" }, EmptyTokens),
            new CrawlerEntry("Applebot", "Applebot", CrawlerKind.SearchEngine, new[] { ".applebot.apple.com" }, EmptyTokens),
            new CrawlerEntry("YandexBot", "YandexBot", CrawlerKind.SearchEngine, new[] { ".yandex.ru", ".yandex.net", ".yandex.com" }, EmptyTokens),
            new CrawlerEntry("Baiduspider", "Baiduspider", CrawlerKind.SearchEngine, new[] { ".baidu.com", ".baidu.jp" }, EmptyTokens),
            new CrawlerEntry("GPTBot", "GPTBot", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("ClaudeBot", "ClaudeBot", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Google-Extended", "Google-Extended", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Applebot-Extended", "Applebot-Extended", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("CCBot", "CCBot", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Bytespider", "Bytespider", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Meta-ExternalAgent", "meta-externalagent", CrawlerKind.AiTraining, EmptyTokens, EmptyTokens),
            new CrawlerEntry("OAI-SearchBot", "OAI-SearchBot", CrawlerKind.AiSearch, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Claude-SearchBot", "Claude-SearchBot", CrawlerKind.AiSearch, EmptyTokens, EmptyTokens),
            new CrawlerEntry("PerplexityBot", "PerplexityBot", CrawlerKind.AiSearch, EmptyTokens, EmptyTokens),
            new CrawlerEntry("ChatGPT-User", "ChatGPT-User", CrawlerKind.AiUserFetcher, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Claude-User", "Claude-User", CrawlerKind.AiUserFetcher, EmptyTokens, EmptyTokens),
            new CrawlerEntry("Perplexity-User", "Perplexity-User", CrawlerKind.AiUserFetcher, EmptyTokens, EmptyTokens),
        };

        /// <summary>Every catalogued crawler, search engines first, in catalog order.</summary>
        internal static IReadOnlyList<CrawlerEntry> All { get { return Entries; } }

        /// <summary>Every AI crawler and fetcher, in catalog order.</summary>
        /// <returns>A new array.</returns>
        internal static CrawlerEntry[] Ai()
        {
            List<CrawlerEntry> entries = new List<CrawlerEntry>();
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].IsAi)
                {
                    entries.Add(Entries[i]);
                }
            }
            return entries.ToArray();
        }

        /// <summary>The entries of one kind, in catalog order.</summary>
        /// <param name="kind">The kind to keep.</param>
        /// <returns>A new array.</returns>
        internal static CrawlerEntry[] OfKind(CrawlerKind kind)
        {
            List<CrawlerEntry> entries = new List<CrawlerEntry>();
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Kind == kind)
                {
                    entries.Add(Entries[i]);
                }
            }
            return entries.ToArray();
        }
    }
}
