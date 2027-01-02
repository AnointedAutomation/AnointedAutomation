// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>
    /// Options for <see cref="BotDefenseMiddleware"/>. NOTHING IS ON BY DEFAULT: <see cref="Enabled"/>, HoneypotPaths.Enabled,
    /// UserAgent.Enabled and RateLimit.Enabled are all false, and the WordPress, Php and Recon honeypot categories are false
    /// (Secrets is true but only counts once HoneypotPaths.Enabled is on). The ban store is in memory (lost on restart, not
    /// shared across instances) unless you register your own <see cref="IBanStore"/>. The WordPress and Php categories ban real
    /// visitors on PHP sites. The client IP must come from a trusted forwarded header (<see cref="ClientIp"/>) or you may ban your proxy.
    /// </summary>
    public class BotDefenseOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "BotDefense";

        /// <summary>The messages a banned IP's later requests are answered with, used when <see cref="ReturnMessages"/> is left empty.</summary>
        public static readonly string[] DefaultReturnMessages = new string[]
        {
            "Forgiven? Yes. Unbanned? No. Go and sin no more.",
            "We turned the other cheek. That one is blocked too."
        };

        /// <summary>User-Agent fragments of well-known scanner and exploit tools. Generic HTTP clients (curl, python-requests) are deliberately not listed because API clients use them.</summary>
        public static readonly string[] KnownBadUserAgents = new string[]
        {
            "sqlmap", "nikto", "nmap", "masscan", "zgrab", "acunetix", "nessus", "dirbuster", "gobuster",
            "wpscan", "havij", "netsparker", "openvas", "nuclei", "w3af", "arachni", "burpcollaborator"
        };

        /// <summary>Gets or sets whether a ban store failure blocks the request (true) or lets it through (false). Either way the failure is logged at Error.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool BlockWhenBanStoreFails { get; set; }

        /// <summary>Gets or sets how the client IP is found behind proxies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ClientIpOptions ClientIp { get; set; } = new ClientIpOptions();

        /// <summary>Gets or sets whether bot defense is active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>Gets or sets path prefixes that skip every rule (health checks, webhooks).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public List<string> ExemptPaths { get; set; } = new List<string>();

        /// <summary>Gets or sets the honeypot route rules.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public HoneypotPathOptions HoneypotPaths { get; set; } = new HoneypotPathOptions();

        /// <summary>Gets or sets the rate limits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public RateLimitOptions RateLimit { get; set; } = new RateLimitOptions();

        /// <summary>
        /// Gets or sets the 403 messages for a banned IP's later requests, served in turn (alternating, not random). Leave
        /// empty for <see cref="DefaultReturnMessages"/>; anything listed REPLACES the defaults.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public List<string> ReturnMessages { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets an optional caller-trust hook (code only, not bound from configuration). Null (the default) changes nothing.
        /// When set it is awaited only when a request would be blocked by an existing ban, would trip a honeypot route, or would be
        /// counted by <see cref="InvalidEndpointTrackerMiddleware"/> (any uncredentialed 404, 401 or 403 response), at most once
        /// per request (the result is cached in HttpContext.Items and shared by BotDefense, the tracker and
        /// <see cref="IPBlacklistMiddleware"/>, which read this option from the request services). It returns the id of a caller that authenticated successfully (for example an API key or session owner), or null when the
        /// caller is not trusted. A trusted caller is never banned: an existing ban is not enforced (logged at Warning with the
        /// caller id and IP), and a honeypot hit answers 404 with no ban and no zip bomb. A hook that throws is logged at Error and
        /// the caller is treated as untrusted (fail closed); a cancelled request rethrows. A blank id counts as untrusted. Never allow-list IPs here: trust must
        /// come from the request's own credentials.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public Func<Microsoft.AspNetCore.Http.HttpContext, System.Threading.Tasks.Task<string?>>? TrustedCaller { get; set; }

        /// <summary>
        /// Gets or sets the path prefixes (by segment, case-insensitive, each starting with "/", for example "/api") whose banned
        /// responses carry the <see cref="UnbanRequestUrl"/> body. Only used when <see cref="UnbanRequestUrl"/> is set.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public List<string> UnbanLinkPaths { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the one exact path (starting with "/", case-insensitive) that a banned IP may still reach, so it can file its
        /// unban request. Null (the default) is none. Ban enforcement and honeypot checks are skipped for that path; User-Agent and
        /// rate-limit rules still apply.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public string? UnbanRequestPath { get; set; }

        /// <summary>
        /// Gets or sets the URL of your self-service unban request page or endpoint (absolute http(s) URL, or a path starting with "/").
        /// Null (the default) is off: banned responses are unchanged. When set, the 403 for a banned IP (the first ban and every return
        /// visit) on a request whose path is under <see cref="UnbanLinkPaths"/> or whose Accept header asks for application/json carries
        /// <c>{"message":...,"unbanRequestUrl":...,"note":...}</c>. The secrets zip bomb still wins its die roll.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string? UnbanRequestUrl { get; set; }

        /// <summary>Gets or sets the User-Agent rules.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public UserAgentOptions UserAgent { get; set; } = new UserAgentOptions();

        /// <summary>
        /// The crawlers allowed by default, verified by reverse DNS: the search engines of the shared crawler catalog
        /// (<c>dotnet/AnointedAutomation.WebCrawling/CrawlerCatalog.cs</c>, the same list the AnointedAutomation.SEO robots.txt policy uses), so
        /// Googlebot, Bingbot, Applebot, YandexBot and Baiduspider. AI crawlers are never good crawlers here: the owner
        /// decision on #698 points AI agents to the API or MCP server instead.
        /// </summary>
        /// <returns>A fresh list.</returns>
        public static List<GoodCrawler> DefaultGoodCrawlers()
        {
            CrawlerEntry[] searchEngines = CrawlerCatalog.OfKind(CrawlerKind.SearchEngine);
            List<GoodCrawler> crawlers = new List<GoodCrawler>(searchEngines.Length);
            for (int i = 0; i < searchEngines.Length; i++)
            {
                CrawlerEntry entry = searchEngines[i];
                crawlers.Add(new GoodCrawler
                {
                    Name = entry.Name,
                    UserAgentFragment = entry.UserAgentToken,
                    HostSuffixes = new List<string>(entry.HostSuffixes),
                    SignatureAgentOrigins = new List<string>(entry.SignatureAgentOrigins)
                });
            }
            return crawlers;
        }

        /// <summary>Gets the return messages in effect.</summary>
        /// <returns>The configured messages, or the defaults.</returns>
        public List<string> ResolveReturnMessages()
        {
            return ReturnMessages == null || ReturnMessages.Count == 0 ? new List<string>(DefaultReturnMessages) : new List<string>(ReturnMessages);
        }

        /// <summary>
        /// Throws when the options cannot work, so a bad configuration crashes at startup.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown for missing or non-positive values.</exception>
        /// <exception cref="ArgumentException">Thrown for a bad path.</exception>
        public void Validate()
        {
            if (!Enabled)
            {
                return;
            }
            PathExemptions.Parse(ExemptPaths);
            if (ClientIp == null || HoneypotPaths == null || UserAgent == null || RateLimit == null)
            {
                throw new InvalidOperationException("BotDefense option groups must not be null.");
            }
            ClientIp.Validate();
            ValidateUnbanRequest();
            ValidateUnbanLinks();
            ValidateHoneypot();
            if (UserAgent.Enabled)
            {
                foreach (GoodCrawler crawler in UserAgent.ResolveGoodCrawlers())
                {
                    ValidateCrawler(crawler);
                }
            }
            ValidateRateLimit();
        }

        private static bool InvalidOrigin(string origin)
        {
            return !Uri.TryCreate(origin, UriKind.Absolute, out Uri? parsed)
                || !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)
                || parsed.UserInfo.Length != 0
                || (parsed.AbsolutePath.Length > 1 && !string.Equals(parsed.AbsolutePath, "/", StringComparison.Ordinal))
                || parsed.Query.Length != 0
                || parsed.Fragment.Length != 0;
        }

        private static void ValidateCrawler(GoodCrawler crawler)
        {
            if (string.IsNullOrWhiteSpace(crawler.UserAgentFragment) || crawler.HostSuffixes == null || crawler.HostSuffixes.Count == 0)
            {
                throw new InvalidOperationException("BotDefense good crawler '" + crawler.Name + "' needs a UserAgentFragment and HostSuffixes.");
            }
            if (crawler.SignatureAgentOrigins != null && crawler.SignatureAgentOrigins.Exists(InvalidOrigin))
            {
                throw new InvalidOperationException("BotDefense good crawler '" + crawler.Name + "' has an invalid SignatureAgentOrigins entry; use an https origin such as https://agent.example.");
            }
        }

        private void ValidateHoneypot()
        {
            if (HoneypotPaths.Enabled)
            {
                HoneypotMatcher.Validate(HoneypotPaths);
                if (!HoneypotPaths.Permanent && HoneypotPaths.BanDuration <= TimeSpan.Zero)
                {
                    throw new InvalidOperationException("BotDefense HoneypotPaths.BanDuration must be positive.");
                }
                if (HoneypotPaths.ZipBombOneIn < 0)
                {
                    throw new InvalidOperationException("BotDefense HoneypotPaths.ZipBombOneIn must be 0 (off) or positive.");
                }
                IpNetworkList.Parse(HoneypotPaths.NeverBanNetworks);
                if (HoneypotPaths.ZipBombOneIn > 0 && (HoneypotPaths.ZipBombExpandedBytes <= 0 || HoneypotPaths.ZipBombExpandedBytes > ZipBomb.MaxExpandedBytes))
                {
                    throw new InvalidOperationException("BotDefense HoneypotPaths.ZipBombExpandedBytes must be between 1 and " + ZipBomb.MaxExpandedBytes + ".");
                }
                if (HoneypotPaths.ResponseStatus < 100 || HoneypotPaths.ResponseStatus > 599)
                {
                    throw new InvalidOperationException("BotDefense HoneypotPaths.ResponseStatus must be an HTTP status code.");
                }
            }
        }

        private void ValidateRateLimit()
        {
            if (RateLimit.Enabled)
            {
                if (RateLimit.PerIpLimit < 0 || (RateLimit.PerIpLimit > 0 && RateLimit.PerIpWindow <= TimeSpan.Zero))
                {
                    throw new InvalidOperationException("BotDefense RateLimit.PerIpLimit/PerIpWindow are invalid.");
                }
                if (RateLimit.PerIpLimit == 0 && (RateLimit.Routes == null || RateLimit.Routes.Count == 0))
                {
                    throw new InvalidOperationException("BotDefense RateLimit is enabled but has no PerIpLimit and no Routes.");
                }
                if (RateLimit.Routes != null)
                {
                    foreach (RouteRateLimit route in RateLimit.Routes)
                    {
                        ValidateRoute(route);
                    }
                }
            }
        }

        private static void ValidateRoute(RouteRateLimit route)
        {
            PathExemptions.Parse(new string[] { route.PathPrefix });
            if (route.Limit <= 0 || route.Window <= TimeSpan.Zero)
            {
                throw new InvalidOperationException("BotDefense route limit for '" + route.PathPrefix + "' needs a positive Limit and Window.");
            }
        }

        private void ValidateUnbanLinks()
        {
            if (UnbanLinkPaths == null)
            {
                throw new InvalidOperationException("BotDefense UnbanLinkPaths must not be null.");
            }
            if (UnbanLinkPaths.Exists(linkPath => string.IsNullOrWhiteSpace(linkPath) || !linkPath.StartsWith("/", StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("BotDefense UnbanLinkPaths entries must start with \"/\".");
            }
            if (ResolveReturnMessages().Exists(string.IsNullOrWhiteSpace))
            {
                throw new InvalidOperationException("BotDefense ReturnMessages must not contain a blank message.");
            }
        }

        private void ValidateUnbanRequest()
        {
            if (UnbanRequestUrl != null && !(Uri.TryCreate(UnbanRequestUrl, UriKind.Absolute, out Uri? unbanUri) && (string.Equals(unbanUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) || string.Equals(unbanUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)))
                && !UnbanRequestUrl.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("BotDefense UnbanRequestUrl must be an absolute http(s) URL or a path starting with \"/\".");
            }
            if (UnbanRequestPath != null && (!UnbanRequestPath.StartsWith("/", StringComparison.Ordinal) || UnbanRequestPath.Trim('/').Length == 0))
            {
                throw new InvalidOperationException("BotDefense UnbanRequestPath must start with \"/\" and must not be the site root.");
            }
        }
    }
}
