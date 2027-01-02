// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.WebCrawling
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
}
