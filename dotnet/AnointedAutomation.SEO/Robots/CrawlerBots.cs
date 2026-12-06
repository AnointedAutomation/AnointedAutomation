// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Robots
{
    /// <summary>What an AI crawler does with a page, which decides how robots.txt should treat it.</summary>
    public enum CrawlerCategory
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Collects pages to train models. Blocking it is a publishing decision, not a search one.</summary>
        Training = 1,

        /// <summary>Answers search queries and cites pages; blocking it removes the site from AI answers.</summary>
        Search = 2,

        /// <summary>Fetches only when a person asks for that page (ChatGPT-User and similar).</summary>
        UserFetcher = 3
    }

    /// <summary>
    /// One catalogued crawler: the token robots.txt uses in a User-agent line, what it does and the user agent
    /// fragments that identify it on the wire.
    /// </summary>
    public sealed class CrawlerBot
    {
        private readonly List<string> _userAgentFragments = new List<string>();

        /// <summary>Creates a crawler entry.</summary>
        /// <param name="name">The robots.txt token, for example <c>GPTBot</c>. Not null or empty.</param>
        /// <param name="category">What the crawler does. <see cref="CrawlerCategory.None"/> is rejected.</param>
        /// <param name="userAgentFragments">
        /// Fragments matched against the User-Agent header, case-insensitively. None defaults to the name.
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

        /// <summary>The robots.txt token.</summary>
        public string Name { get; }

        /// <summary>What the crawler does with a page.</summary>
        public CrawlerCategory Category { get; }

        /// <summary>The User-Agent fragments that identify this crawler.</summary>
        public IReadOnlyList<string> UserAgentFragments { get { return _userAgentFragments; } }

        /// <summary>True when a User-Agent header belongs to this crawler (case-insensitive fragment match).</summary>
        /// <param name="userAgent">The request's User-Agent header.</param>
        /// <returns>True when a fragment is contained in the header.</returns>
        public bool Matches(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return false;
            }
            for (int i = 0; i < _userAgentFragments.Count; i++)
            {
                if (userAgent!.IndexOf(_userAgentFragments[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// The one AI crawler catalog for the SEO kit, grouped by <see cref="CrawlerCategory"/> so a robots policy can
    /// block training crawlers without blocking the ones that answer search queries. APIMiddlewares keeps a separate
    /// reverse-DNS allowlist: those entries prove a search crawler's address, while these entries describe AI policy.
    /// </summary>
    public static class CrawlerBots
    {
        private static readonly CrawlerBot[] Catalog =
        {
            new CrawlerBot("GPTBot", CrawlerCategory.Training, "GPTBot"),
            new CrawlerBot("ClaudeBot", CrawlerCategory.Training, "ClaudeBot"),
            new CrawlerBot("Google-Extended", CrawlerCategory.Training, "Google-Extended"),
            new CrawlerBot("CCBot", CrawlerCategory.Training, "CCBot"),
            new CrawlerBot("OAI-SearchBot", CrawlerCategory.Search, "OAI-SearchBot"),
            new CrawlerBot("Claude-SearchBot", CrawlerCategory.Search, "Claude-SearchBot"),
            new CrawlerBot("PerplexityBot", CrawlerCategory.Search, "PerplexityBot"),
            new CrawlerBot("ChatGPT-User", CrawlerCategory.UserFetcher, "ChatGPT-User"),
        };

        private static readonly CrawlerBot[] TrainingBots = Filter(CrawlerCategory.Training);
        private static readonly CrawlerBot[] SearchBots = Filter(CrawlerCategory.Search);
        private static readonly CrawlerBot[] UserFetcherBots = Filter(CrawlerCategory.UserFetcher);

        /// <summary>Every catalogued crawler.</summary>
        public static IReadOnlyList<CrawlerBot> All { get { return Catalog; } }

        /// <summary>The crawlers that train models (GPTBot, ClaudeBot, Google-Extended, CCBot).</summary>
        public static IReadOnlyList<CrawlerBot> Training { get { return TrainingBots; } }

        /// <summary>The crawlers that answer search queries (OAI-SearchBot, Claude-SearchBot, PerplexityBot).</summary>
        public static IReadOnlyList<CrawlerBot> Search { get { return SearchBots; } }

        /// <summary>The crawlers that fetch only when a person asks (ChatGPT-User).</summary>
        public static IReadOnlyList<CrawlerBot> UserFetchers { get { return UserFetcherBots; } }

        /// <summary>Finds the crawler whose fragment a User-Agent header contains.</summary>
        /// <param name="userAgent">The request's User-Agent header.</param>
        /// <returns>The matching entry, or null when nothing matches.</returns>
        public static CrawlerBot? Find(string? userAgent)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Matches(userAgent))
                {
                    return Catalog[i];
                }
            }
            return null;
        }

        private static CrawlerBot[] Filter(CrawlerCategory category)
        {
            List<CrawlerBot> bots = new List<CrawlerBot>();
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Category == category)
                {
                    bots.Add(Catalog[i]);
                }
            }
            return bots.ToArray();
        }
    }
}
