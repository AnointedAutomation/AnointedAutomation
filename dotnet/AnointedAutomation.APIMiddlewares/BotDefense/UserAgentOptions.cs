// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>User-Agent rules.</summary>
    public class UserAgentOptions
    {
        /// <summary>Gets or sets extra User-Agent fragments to block (case-insensitive).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<string> BlockedFragments { get; set; } = new List<string>();

        /// <summary>Gets or sets whether a request with no User-Agent is blocked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool BlockEmpty { get; set; }

        /// <summary>Gets or sets whether the built-in list of scanner tools (<see cref="BotDefenseOptions.KnownBadUserAgents"/>) is blocked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool BlockKnownBad { get; set; } = true;

        /// <summary>Gets or sets whether User-Agent rules are active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets crawlers that pass every rule when reverse DNS confirms them; a claimed crawler that fails is
        /// blocked as spoofed. Leave empty for <see cref="BotDefenseOptions.DefaultGoodCrawlers"/>; anything listed REPLACES the defaults.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public List<GoodCrawler> GoodCrawlers { get; set; } = new List<GoodCrawler>();

        /// <summary>Gets the crawlers in effect.</summary>
        /// <returns>The configured crawlers, or the defaults.</returns>
        public List<GoodCrawler> ResolveGoodCrawlers()
        {
            return GoodCrawlers == null || GoodCrawlers.Count == 0 ? BotDefenseOptions.DefaultGoodCrawlers() : new List<GoodCrawler>(GoodCrawlers);
        }
    }
}
