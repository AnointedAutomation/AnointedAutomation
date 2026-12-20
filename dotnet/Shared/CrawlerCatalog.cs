// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shared
{
    /// <summary>What a catalogued crawler does with a page.</summary>
    internal enum CrawlerKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A search engine crawler that indexes pages for search results (Googlebot, Bingbot).</summary>
        SearchEngine = 1,

        /// <summary>An AI crawler that collects pages to train models (GPTBot, ClaudeBot).</summary>
        AiTraining = 2,

        /// <summary>An AI crawler that answers queries and cites pages (OAI-SearchBot, PerplexityBot).</summary>
        AiSearch = 3,

        /// <summary>An AI fetcher that loads a page when a person asks an assistant about it (ChatGPT-User).</summary>
        AiUserFetcher = 4
    }

    /// <summary>One catalogued crawler.</summary>
    internal sealed class CrawlerEntry
    {
        /// <summary>Creates an entry.</summary>
        /// <param name="name">The robots.txt token.</param>
        /// <param name="userAgentToken">The fragment that identifies the crawler in a User-Agent header.</param>
        /// <param name="kind">What the crawler does.</param>
        /// <param name="hostSuffixes">The reverse DNS host suffixes that prove the crawler's address; empty when it does not verify that way.</param>
        /// <param name="signatureAgentOrigins">The Web Bot Auth Signature-Agent origins that prove the crawler; empty when none is published.</param>
        internal CrawlerEntry(string name, string userAgentToken, CrawlerKind kind, string[] hostSuffixes, string[] signatureAgentOrigins)
        {
            Name = name;
            UserAgentToken = userAgentToken;
            Kind = kind;
            HostSuffixes = hostSuffixes;
            SignatureAgentOrigins = signatureAgentOrigins;
        }

        /// <summary>The reverse DNS host suffixes that prove the crawler's address.</summary>
        internal IReadOnlyList<string> HostSuffixes { get; }

        /// <summary>True for every AI crawler or fetcher (training, search and citation, user triggered).</summary>
        internal bool IsAi
        {
            get { return Kind == CrawlerKind.AiTraining || Kind == CrawlerKind.AiSearch || Kind == CrawlerKind.AiUserFetcher; }
        }

        /// <summary>What the crawler does.</summary>
        internal CrawlerKind Kind { get; }

        /// <summary>The robots.txt token, for example <c>GPTBot</c>.</summary>
        internal string Name { get; }

        /// <summary>The Web Bot Auth Signature-Agent origins that prove the crawler.</summary>
        internal IReadOnlyList<string> SignatureAgentOrigins { get; }

        /// <summary>The User-Agent fragment that identifies the crawler (matched case-insensitively).</summary>
        internal string UserAgentToken { get; }
    }

    /// <summary>
    /// The one crawler catalog shared by the SEO kit (robots.txt policy) and APIMiddlewares (crawler verification).
    /// Owner decision on #698 (2026-12-09): robots.txt allows only search engines and blocks every AI crawler, and AI
    /// agents use the Anointed API or MCP server instead of crawling. Compiled into each package as a linked source
    /// file, so neither package references the other. The JS kit (<c>js/anointed-seo/src/robots.js</c>) mirrors this
    /// list and a parity test reads this file, so keep one entry per line in the form below.
    /// </summary>
    internal static class CrawlerCatalog
    {

        private static readonly CrawlerEntry[] Entries =
        {
            new CrawlerEntry("Googlebot", "Googlebot", CrawlerKind.SearchEngine, new[] { ".googlebot.com", ".google.com" }, Array.Empty<string>()),
            new CrawlerEntry("Bingbot", "bingbot", CrawlerKind.SearchEngine, new[] { ".search.msn.com" }, Array.Empty<string>()),
            new CrawlerEntry("Applebot", "Applebot", CrawlerKind.SearchEngine, new[] { ".applebot.apple.com" }, Array.Empty<string>()),
            new CrawlerEntry("YandexBot", "YandexBot", CrawlerKind.SearchEngine, new[] { ".yandex.ru", ".yandex.net", ".yandex.com" }, Array.Empty<string>()),
            new CrawlerEntry("Baiduspider", "Baiduspider", CrawlerKind.SearchEngine, new[] { ".baidu.com", ".baidu.jp" }, Array.Empty<string>()),
            new CrawlerEntry("GPTBot", "GPTBot", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("ClaudeBot", "ClaudeBot", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Google-Extended", "Google-Extended", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Applebot-Extended", "Applebot-Extended", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("CCBot", "CCBot", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Bytespider", "Bytespider", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Meta-ExternalAgent", "meta-externalagent", CrawlerKind.AiTraining, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("OAI-SearchBot", "OAI-SearchBot", CrawlerKind.AiSearch, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Claude-SearchBot", "Claude-SearchBot", CrawlerKind.AiSearch, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("PerplexityBot", "PerplexityBot", CrawlerKind.AiSearch, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("ChatGPT-User", "ChatGPT-User", CrawlerKind.AiUserFetcher, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Claude-User", "Claude-User", CrawlerKind.AiUserFetcher, Array.Empty<string>(), Array.Empty<string>()),
            new CrawlerEntry("Perplexity-User", "Perplexity-User", CrawlerKind.AiUserFetcher, Array.Empty<string>(), Array.Empty<string>()),
        };

        /// <summary>Every catalogued crawler, search engines first, in catalog order.</summary>
        internal static IReadOnlyList<CrawlerEntry> All { get { return Entries; } }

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
    }
}
