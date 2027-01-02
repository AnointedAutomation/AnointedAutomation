// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>A crawler that is allowed when it proves who it is.</summary>
    public sealed class GoodCrawler
    {
        /// <summary>Gets or sets the host name suffixes the crawler's reverse DNS must end with (for example ".googlebot.com").</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<string> HostSuffixes { get; set; } = new List<string>();

        /// <summary>Gets or sets a label for logs.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string Name { get; set; }

        /// <summary>
        /// Gets or sets the Signature-Agent origins that may claim this crawler when Web Bot Auth is the verifier
        /// (for example <c>https://agent.bot.goog</c>). Empty by default: an origin that verifies but is not listed
        /// here does not pass as this crawler. A web bot signature proves the agent origin, not the User-Agent.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<string> SignatureAgentOrigins { get; set; } = new List<string>();

        /// <summary>Gets or sets the User-Agent fragment that claims to be this crawler (case-insensitive).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public required string UserAgentFragment { get; set; }
    }
}
