// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.SEO.Robots
{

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
}
