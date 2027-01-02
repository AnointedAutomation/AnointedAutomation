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
}
