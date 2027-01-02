// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Crawling;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;

using static AnointedAutomation.SEO.Audit.AuditUrls;

namespace AnointedAutomation.SEO.Audit
{

    /// <summary>Which resources the audit asks for. The defaults are the conventional paths.</summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class SeoAuditOptions
    {
        /// <summary>
        /// When true, loopback and private network targets are fetched. Off by default, so a URL from an untrusted
        /// source cannot make the audit read the local network or a cloud metadata service.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [System.Runtime.Serialization.DataMember(Order = 13)]
        public bool AllowPrivateHosts { get; set; }

        /// <summary>When true, checks every sitemap URL and canonical target for status, redirects and loops.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [System.Runtime.Serialization.DataMember(Order = 12)]
        public bool CheckLinks { get; set; } = true;

        /// <summary>When true, sends <c>Accept: text/markdown</c> and checks the negotiated answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [System.Runtime.Serialization.DataMember(Order = 5)]
        public bool CheckMarkdown { get; set; } = true;

        /// <summary>How many link integrity requests may be in flight at once (1 to 16).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [System.Runtime.Serialization.DataMember(Order = 11)]
        public int Concurrency { get; set; } = 4;

        /// <summary>Candidate product feed paths; the first one that answers 200 is reported as present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [System.Runtime.Serialization.DataMember(Order = 4)]
        public string[] FeedPaths { get; set; } = new[] { "/openai.json", "/feed.json", "/products.jsonl" };

        /// <summary>
        /// The handler every request goes through. It must not follow redirects itself, because the audit follows
        /// each one and re-checks the target; the default handler does not. When null, the audit creates and disposes
        /// its own handler, which also resolves once in a connect callback, refuses a non-public answer there and
        /// connects to the address it validated. A supplied handler owns that connect-time guard.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [System.Runtime.Serialization.DataMember(Order = 15)]
        public HttpMessageHandler? Handler { get; set; }

        /// <summary>Path of the machine readable llms.json file.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public string LlmsJsonPath { get; set; } = "/llms.json";

        /// <summary>Path of the llms.txt file.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public string LlmsPath { get; set; } = "/llms.txt";

        /// <summary>
        /// Maximum bytes read from each agent file or feed other than the sitemap. A longer file is reported as over the
        /// cap and is not validated.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [System.Runtime.Serialization.DataMember(Order = 7)]
        public int MaxFileBytes { get; set; } = 4000000;

        /// <summary>Maximum bytes read from the audited page; a longer body is cut at the limit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [System.Runtime.Serialization.DataMember(Order = 6)]
        public int MaxPageBytes { get; set; } = 400000;

        /// <summary>Maximum redirects followed; every hop is re-checked against the host guard.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [System.Runtime.Serialization.DataMember(Order = 9)]
        public int MaxRedirects { get; set; } = 5;

        /// <summary>
        /// Maximum bytes read from the sitemap: the sitemaps.org protocol limit of 50 MB
        /// (<see cref="SitemapBuilder.ProtocolMaxBytes"/>). A longer sitemap is reported as over the cap and is not validated.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [System.Runtime.Serialization.DataMember(Order = 8)]
        public int MaxSitemapBytes { get; set; } = SitemapBuilder.ProtocolMaxBytes;

        /// <summary>
        /// How many sitemap URLs the link integrity step checks, in sitemap order. <c>0</c> turns the step off; a
        /// negative value is refused. Redirect and canonical targets are fetched in addition, each URL at most once.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [System.Runtime.Serialization.DataMember(Order = 10)]
        public int MaxUrls { get; set; } = 50;

        /// <summary>Resolves a host name for the host guard. Defaults to the system resolver; tests replace it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [System.Runtime.Serialization.DataMember(Order = 14)]
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>Path of the robots policy.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public string RobotsPath { get; set; } = "/robots.txt";

        /// <summary>Path of the XML sitemap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public string SitemapPath { get; set; } = "/sitemap.xml";
    }
}
