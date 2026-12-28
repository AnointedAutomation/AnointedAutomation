// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.SEO.Robots
{
    /// <summary>What a crawler does with a page, which decides how robots.txt treats it.</summary>
    public enum CrawlerCategory
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A search engine crawler that indexes pages for search results (Googlebot, Bingbot). The default policy allows it.</summary>
        SearchEngine = 1,

        /// <summary>An AI crawler that collects pages to train models. The default policy blocks it.</summary>
        AiTraining = 2,

        /// <summary>An AI crawler that answers queries and cites pages. The default policy blocks it.</summary>
        AiSearch = 3,

        /// <summary>An AI fetcher that loads a page when a person asks an assistant (ChatGPT-User). The default policy blocks it.</summary>
        AiUserFetcher = 4
    }

    /// <summary>
    /// One catalogued crawler: the token robots.txt uses in a User-agent line, what it does, the user agent fragments
    /// that identify it on the wire and, for search engines, the reverse DNS host suffixes that prove its address.
    /// </summary>
    public sealed class CrawlerBot
    {
        private readonly List<string> _hostSuffixes = new List<string>();
        private readonly List<string> _userAgentFragments = new List<string>();

        internal CrawlerBot(CrawlerEntry entry)
            : this(entry.Name, ToCategory(entry.Kind), entry.UserAgentToken)
        {
            _hostSuffixes.AddRange(entry.HostSuffixes);
        }

        /// <summary>Creates a crawler entry.</summary>
        /// <param name="name">The robots.txt token, for example <c>GPTBot</c>. Not null or empty.</param>
        /// <param name="category">What the crawler does. <see cref="CrawlerCategory.None"/> is rejected.</param>
        /// <param name="userAgentFragments">
        /// Fragments matched against the User-Agent header, case-insensitively. None given means the name is the fragment.
        /// </param>
        /// <exception cref="ArgumentException">The name is null or empty, the category is None, or a fragment is empty.</exception>
        public CrawlerBot(string name, CrawlerCategory category, params string[] userAgentFragments)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A crawler needs a name.", nameof(name));
            }
            if (category == CrawlerCategory.None)
            {
                throw new ArgumentException("A crawler needs a category.", nameof(category));
            }
            Name = name.Trim();
            Category = category;

            if (userAgentFragments == null || userAgentFragments.Length == 0)
            {
                _userAgentFragments.Add(Name);
                return;
            }
            for (int i = 0; i < userAgentFragments.Length; i++)
            {
                string fragment = userAgentFragments[i];
                if (string.IsNullOrWhiteSpace(fragment))
                {
                    throw new ArgumentException("A user agent fragment cannot be empty.", nameof(userAgentFragments));
                }
                _userAgentFragments.Add(fragment.Trim());
            }
        }

        /// <summary>What the crawler does with a page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public CrawlerCategory Category { get; }

        /// <summary>The reverse DNS host suffixes that prove a search engine's address; empty for the others.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> HostSuffixes { get { return _hostSuffixes; } }

        /// <summary>True for every AI crawler or fetcher (training, search and citation, user triggered).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool IsAi
        {
            get { return Category == CrawlerCategory.AiTraining || Category == CrawlerCategory.AiSearch || Category == CrawlerCategory.AiUserFetcher; }
        }

        /// <summary>The robots.txt token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>The User-Agent fragments that identify this crawler.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string> UserAgentFragments { get { return _userAgentFragments; } }

        /// <summary>True when a User-Agent header belongs to this crawler (case-insensitive fragment match).</summary>
        /// <param name="userAgent">The request's User-Agent header.</param>
        /// <returns>True when a fragment is contained in the header.</returns>
        public bool Matches(string? userAgent)
        {
            return MatchLength(userAgent) > 0;
        }

        /// <summary>The length of the longest fragment the header contains, or 0 when none matches.</summary>
        internal int MatchLength(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return 0;
            }
            string header = userAgent;
            int longest = 0;
            for (int i = 0; i < _userAgentFragments.Count; i++)
            {
                string fragment = _userAgentFragments[i];
                if (fragment.Length > longest && header.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    longest = fragment.Length;
                }
            }
            return longest;
        }

        private static CrawlerCategory ToCategory(CrawlerKind kind)
        {
            switch (kind)
            {
                case CrawlerKind.SearchEngine:
                    return CrawlerCategory.SearchEngine;
                case CrawlerKind.AiTraining:
                    return CrawlerCategory.AiTraining;
                case CrawlerKind.AiSearch:
                    return CrawlerCategory.AiSearch;
                case CrawlerKind.AiUserFetcher:
                    return CrawlerCategory.AiUserFetcher;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), "The crawler catalog has an entry with no kind.");
            }
        }
    }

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
