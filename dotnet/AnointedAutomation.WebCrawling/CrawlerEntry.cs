// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.WebCrawling
{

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
}
