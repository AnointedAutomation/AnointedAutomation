// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Honeypot route rules: a hit bans the IP.</summary>
    public class HoneypotPathOptions
    {
        /// <summary>The message answered on the first (banning) honeypot hit when <see cref="FirstBanMessage"/> is left empty.</summary>
        public const string DefaultFirstBanMessage = "Thou shalt not covet thy neighbor's credentials. Banned.";

        /// <summary>Gets or sets how long a tripped IP stays banned. Ignored when <see cref="Permanent"/> is true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public TimeSpan BanDuration { get; set; } = TimeSpan.FromHours(24);

        /// <summary>Gets or sets whether the honeypot routes are active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets path prefixes (by segment, case-insensitive, each starting with "/") that are NEVER a honeypot, applied
        /// after the categories and the extra <see cref="Paths"/> and <see cref="FileNames"/>. Use it for the one route
        /// of a category you do serve, for example "/wp-content/uploads".
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public List<string> Exclude { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets extra names that are honeypots as ANY segment of the path, at any depth (for example "secret.txt"
        /// matches /x/secret.txt). A trailing "*" makes it a prefix match. ADDED to the enabled categories.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public List<string> FileNames { get; set; } = new List<string>();

        /// <summary>Gets or sets the message answered on the first honeypot hit, the one that bans. Leave empty for <see cref="DefaultFirstBanMessage"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? FirstBanMessage { get; set; }

        /// <summary>
        /// Gets or sets whether an address inside a known CDN edge range (Cloudflare, Fastly, CloudFront) is never banned.
        /// A CDN edge seen as the client is not the visitor; the real client, read from a trusted forwarded header, is
        /// still banned. On by default.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public bool NeverBanCdnEdges { get; set; } = true;

        /// <summary>
        /// Gets or sets extra CIDR ranges that are never banned. Loopback, private, link-local and carrier-grade NAT
        /// addresses are never banned regardless.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public List<string> NeverBanNetworks { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets extra path prefixes nobody legitimate requests (matched by segment, case-insensitive, each starting
        /// with "/"). These are ADDED to the enabled categories; they never replace them. The list starts empty so
        /// configuration binding appends to it.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<string> Paths { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets whether a tripped IP is banned permanently. When true, <see cref="IBanStore.BanAsync"/> receives
        /// <see cref="TimeSpan.MaxValue"/> (stores must treat it as never expiring) and <see cref="BanDuration"/> is not used.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool Permanent { get; set; }

        /// <summary>
        /// Gets or sets whether the Php category is a honeypot: /phpmyadmin, /cgi-bin, info.php, phpinfo.php, style.php and
        /// zwso.php (common web shells). Off by default: turn it on only when your site serves no PHP.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Php { get; set; }

        /// <summary>
        /// Gets or sets whether the Recon category is a honeypot: /actuator, /debug/default/view, /v2/_catalog, /ecp and
        /// /server-status. Off by default: turn it on only when you serve none of them.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Recon { get; set; }

        /// <summary>Gets or sets the status code the bot sees on the honeypot request (a JSON body carries <see cref="FirstBanMessage"/>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public int ResponseStatus { get; set; } = 403;

        /// <summary>
        /// Gets or sets whether the Secrets category is a honeypot: names ".env*" (prefix match, so .env.local and .env.production
        /// too), ".git", ".aws", ".svn", ".vscode" and ".DS_Store" as ANY path segment. On by default (when <see cref="Enabled"/>).
        /// A ban caused by a hit in this category is the only ban the zip bomb is ever served to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Secrets { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the WordPress category is a honeypot: /wp-admin, /wp-login.php, /xmlrpc.php, /wp-content,
        /// /wp-includes and wlwmanifest.xml. Off by default: turn it on only when your site is not WordPress.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool WordPress { get; set; }

        /// <summary>Gets or sets the expanded size of the zip bomb in bytes (default 512 MiB; about 0.5 MB on the wire).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public long ZipBombExpandedBytes { get; set; } = 512L * 1024 * 1024;

        /// <summary>
        /// Gets or sets how often ANY later request (whatever path it asks for now) from an IP banned by a Secrets-category
        /// honeypot hit is served the zip bomb (<see cref="ZipBomb"/>) instead of the alternating 403 message: 1 in this many
        /// requests (3 = 1 in 3). The default is 0, which keeps the zip bomb off. A manual ban, a ban from another category and the first (banning)
        /// hit never get it.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public int ZipBombOneIn { get; set; } = 0;

        /// <summary>Gets the first-ban message in effect.</summary>
        /// <returns>The configured message, or the default.</returns>
        public string ResolveFirstBanMessage()
        {
            return string.IsNullOrWhiteSpace(FirstBanMessage) ? DefaultFirstBanMessage : FirstBanMessage;
        }
    }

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

    /// <summary>One path-specific rate limit.</summary>
    public class RouteRateLimit
    {
        /// <summary>Gets or sets the requests allowed per window per IP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Limit { get; set; }

        /// <summary>Gets or sets the path prefix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string PathPrefix { get; set; }

        /// <summary>Gets or sets the window length.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
    }

    /// <summary>Rate limiting.</summary>
    public class RateLimitOptions
    {
        /// <summary>Gets or sets whether rate limiting is active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>Gets or sets requests per IP per window across all paths (0 disables the global limit).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int PerIpLimit { get; set; }

        /// <summary>Gets or sets the global window length.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan PerIpWindow { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>Gets or sets per-route limits; the longest matching prefix applies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<RouteRateLimit> Routes { get; set; } = new List<RouteRateLimit>();
    }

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
                // Validate the configured extra paths and exclusions.
                PathExemptions.Parse(HoneypotPaths.Paths);
                PathExemptions.Parse(HoneypotPaths.Exclude);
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
