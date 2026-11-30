// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-02 00:00:00 Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>
    /// Opt-in bot defense: temporary bans, honeypot routes, User-Agent rules with reverse-DNS verified good
    /// crawlers, and per-IP / per-route rate limits. Every block is logged at Warning with the IP, rule and path.
    /// Order: exempt paths, verified crawlers, ban check, honeypot routes, User-Agent rules, rate limits. The optional
    /// <see cref="BotDefenseOptions.TrustedCaller"/> hook runs before a ban is enforced or a honeypot hit bans: a trusted caller is never banned.
    /// </summary>
    public class BotDefenseMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly BotDefenseOptions _options;
        private readonly IBanStore _bans;
        private readonly ICrawlerVerifier _crawlers;
        private readonly FixedWindowRateLimiter _limiter;
        private readonly PathExemptions _exemptions;
        private readonly IpNetworkList _trustedProxies;
        private static readonly string[] NonRoutable = new string[]
        {
            "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "169.254.0.0/16", "100.64.0.0/10",
            "::1/128", "fc00::/7", "fe80::/10"
        };
        private readonly HoneypotMatcher _honeypot;
        private readonly IpNetworkList _neverBan;
        private readonly List<string> _returnMessages;
        private readonly Func<int, int> _random;
        private long _returnCounter;
        private const string UnbanNote = "You may file exactly one unban request.";
        private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private readonly List<string> _badFragments = new List<string>();
        private readonly List<GoodCrawler> _goodCrawlers;

        /// <summary>
        /// Initializes a new instance of the <see cref="BotDefenseMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="bans">The ban store.</param>
        /// <param name="crawlers">The crawler verifier.</param>
        /// <param name="limiter">The rate limiter.</param>
        [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
        public BotDefenseMiddleware(RequestDelegate next, IOptions<BotDefenseOptions> options, IBanStore bans, ICrawlerVerifier crawlers, FixedWindowRateLimiter limiter)
            : this(next, options, bans, crawlers, limiter, Random.Shared.Next)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BotDefenseMiddleware"/> class with an injectable random source (tests).
        /// </summary>
        /// <param name="next">The next middleware.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="bans">The ban store.</param>
        /// <param name="crawlers">The crawler verifier.</param>
        /// <param name="limiter">The rate limiter.</param>
        /// <param name="random">Returns a value in [0, maxExclusive); drives the zip bomb die roll.</param>
        public BotDefenseMiddleware(RequestDelegate next, IOptions<BotDefenseOptions> options, IBanStore bans, ICrawlerVerifier crawlers, FixedWindowRateLimiter limiter, Func<int, int> random)
        {
            ArgumentNullException.ThrowIfNull(next);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(bans);
            ArgumentNullException.ThrowIfNull(crawlers);
            ArgumentNullException.ThrowIfNull(limiter);
            ArgumentNullException.ThrowIfNull(random);
            _random = random;
            _next = next;
            _options = options.Value;
            _bans = bans;
            _crawlers = crawlers;
            _limiter = limiter;
            _options.Validate();
            _exemptions = new PathExemptions(_options.ExemptPaths);
            _trustedProxies = _options.ClientIp.BuildTrustedProxies();
            _honeypot = new HoneypotMatcher(_options.HoneypotPaths);
            List<string> neverBan = new List<string>(NonRoutable);
            if (_options.HoneypotPaths.NeverBanCdnEdges)
            {
                foreach (string provider in IpProviderPresets.Names)
                {
                    neverBan.AddRange(IpProviderPresets.GetShippedRanges(provider));
                }
            }
            neverBan.AddRange(_options.HoneypotPaths.NeverBanNetworks);
            _neverBan = IpNetworkList.Parse(neverBan);
            _returnMessages = _options.ResolveReturnMessages();
            if (_options.HoneypotPaths.Enabled && _options.HoneypotPaths.Secrets && _options.HoneypotPaths.ZipBombOneIn > 0)
            {
                WarmZipBomb();
            }
            _goodCrawlers = _options.UserAgent.ResolveGoodCrawlers();
            if (_options.UserAgent.BlockKnownBad)
            {
                _badFragments.AddRange(BotDefenseOptions.KnownBadUserAgents);
            }
            if (_options.UserAgent.BlockedFragments != null)
            {
                _badFragments.AddRange(_options.UserAgent.BlockedFragments);
            }
        }

        /// <summary>
        /// Applies the rules to the request.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            if (!_options.Enabled || _exemptions.IsExempt(context.Request.Path))
            {
                await _next(context);
                return;
            }
            IPAddress? client = ClientIpResolver.Resolve(context, _trustedProxies, _options.ClientIp.HonorCfConnectingIp, ClientIpResolver.CloudflareEdge, ClientIpHeaderSetting.Effective(_options.ClientIp.ClientIpHeader));
            if (client != null && client.IsIPv4MappedToIPv6)
            {
                // Dual-mode sockets report an IPv4 peer as ::ffff:a.b.c.d; one canonical form keeps ban and rate-limit keys unified.
                client = client.MapToIPv4();
            }
            string? ip = client == null ? null : client.ToString();
            string userAgent = context.Request.Headers["User-Agent"].ToString();

            if (_options.UserAgent.Enabled)
            {
                GoodCrawler? claimed = FindClaimedCrawler(userAgent);
                if (claimed != null)
                {
                    bool verified = client != null && await _crawlers.VerifyAsync(client, claimed.HostSuffixes, context.RequestAborted);
                    if (verified)
                    {
                        await _next(context);
                        return;
                    }
                    Block(context, StatusCodes.Status403Forbidden, ip, "spoofed crawler: claims " + claimed.Name + " but reverse DNS does not confirm it");
                    return;
                }
            }

            HoneypotCategory category = _options.HoneypotPaths.Enabled ? _honeypot.Match(context.Request.Path) : HoneypotCategory.None;
            bool honeypotPath = category != HoneypotCategory.None;
            bool unbanRequestPath = _options.UnbanRequestPath != null
                && context.Request.Path.HasValue
                && string.Equals(context.Request.Path.Value.TrimEnd('/'), _options.UnbanRequestPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
            if (unbanRequestPath)
            {
                // A banned caller must be able to reach the unban request: no ban enforcement and no honeypot check here.
                category = HoneypotCategory.None;
                honeypotPath = false;
            }
            else if (ip != null && await IsBannedAsync(context, ip))
            {
                return;
            }

            if (honeypotPath)
            {
                string? trustedCaller = await ResolveTrustedCallerAsync(context, ip);
                if (trustedCaller != null)
                {
                    // Owner ruling: a request that authenticated successfully is never banned, whatever path it asked for.
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                        "BotDefense: trusted caller " + trustedCaller + " from " + (ip == null ? "(no client address)" : ip) + " hit a honeypot path "
                        + APIUtility.DescribeRequest(context) + "; answered 404, IP NOT banned."));
                    return;
                }
                if (client != null && _neverBan.Contains(client))
                {
                    // A CDN edge or private address seen as the client is not the visitor: banning it would lock out everyone behind it.
                    Block(context, _options.HoneypotPaths.ResponseStatus, ip, "honeypot path hit from a never-ban address (CDN edge or non-routable), IP NOT banned");
                    await WriteJsonAsync(context, _options.HoneypotPaths.ResolveFirstBanMessage());
                    return;
                }
                string? path = context.Request.Path.Value;
                bool banned = ip != null && await BanAsync(ip, new BanRecord
                {
                    Ip = ip,
                    Reason = "honeypot path " + path,
                    Category = category == HoneypotCategory.Secrets ? BanCategory.SecretsHoneypot : BanCategory.Honeypot,
                    Path = path,
                    UserAgent = userAgent
                });
                Block(context, _options.HoneypotPaths.ResponseStatus, ip, "honeypot path hit, " + (banned ? "IP banned " + (_options.HoneypotPaths.Permanent ? "permanently" : "for " + _options.HoneypotPaths.BanDuration) : "IP not banned (ban store failed or no client address)"));
                await WriteBannedAsync(context, _options.HoneypotPaths.ResolveFirstBanMessage());
                return;
            }

            if (_options.UserAgent.Enabled)
            {
                string? reason = CheckUserAgent(userAgent);
                if (reason != null)
                {
                    Block(context, StatusCodes.Status403Forbidden, ip, reason);
                    return;
                }
            }

            if (_options.RateLimit.Enabled && ip != null && CheckRateLimit(context, ip))
            {
                return;
            }

            await _next(context);
        }

        private GoodCrawler? FindClaimedCrawler(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
            {
                return null;
            }
            foreach (GoodCrawler crawler in _goodCrawlers)
            {
                if (userAgent.Contains(crawler.UserAgentFragment, StringComparison.OrdinalIgnoreCase))
                {
                    return crawler;
                }
            }
            return null;
        }

        private string? CheckUserAgent(string userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return _options.UserAgent.BlockEmpty ? "empty User-Agent" : null;
            }
            foreach (string fragment in _badFragments)
            {
                if (userAgent.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                {
                    return "User-Agent matches bad bot '" + fragment + "'";
                }
            }
            return null;
        }

        private void WarmZipBomb()
        {
            try
            {
                ZipBomb.Get(_options.HoneypotPaths.ZipBombExpandedBytes);
            }
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                    "BotDefense could not prebuild the " + _options.HoneypotPaths.ZipBombExpandedBytes + " byte zip bomb; it will be retried on the first .env probe.", ex));
            }
        }

        private async Task ServeZipBombAsync(HttpContext context, string ip)
        {
            byte[] bomb = ZipBomb.Get(_options.HoneypotPaths.ZipBombExpandedBytes);
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/zip";
            context.Response.ContentLength = bomb.Length;
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "BotDefense: Secrets-honeypot-banned IP returned (path " + context.Request.Path.Value + "), served zip bomb (" + bomb.Length + " bytes, expands to "
                + _options.HoneypotPaths.ZipBombExpandedBytes + ") to " + (ip == null ? "(no client address)" : ip) + " " + APIUtility.DescribeRequest(context)));
            await context.Response.Body.WriteAsync(bomb, 0, bomb.Length, context.RequestAborted);
        }

        private static async Task WriteJsonAsync(HttpContext context, string message, string? unbanRequestUrl = null)
        {
            string json = "{\"success\":false,\"message\":" + System.Text.Json.JsonSerializer.Serialize(message, JsonOptions)
                + ",\"statusCode\":" + context.Response.StatusCode.ToString(CultureInfo.InvariantCulture);
            if (unbanRequestUrl != null)
            {
                json += ",\"unbanRequestUrl\":" + System.Text.Json.JsonSerializer.Serialize(unbanRequestUrl, JsonOptions)
                    + ",\"note\":" + System.Text.Json.JsonSerializer.Serialize(UnbanNote, JsonOptions);
            }
            json += "}";
            byte[] body = Encoding.UTF8.GetBytes(json);
            context.Response.ContentType = "application/json";
            context.Response.ContentLength = body.Length;
            await context.Response.Body.WriteAsync(body, 0, body.Length, context.RequestAborted);
        }

        private async Task WriteBannedAsync(HttpContext context, string message)
        {
            bool withLink = _options.UnbanRequestUrl != null && WantsUnbanLink(context);
            await WriteJsonAsync(context, message, withLink ? _options.UnbanRequestUrl : null);
        }

        private bool WantsUnbanLink(HttpContext context)
        {
            foreach (string prefix in _options.UnbanLinkPaths)
            {
                if (context.Request.Path.StartsWithSegments(new PathString(prefix.TrimEnd('/')), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return context.Request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private string NextReturnMessage()
        {
            long n = Interlocked.Increment(ref _returnCounter);
            return _returnMessages[(int)((n - 1) % _returnMessages.Count)];
        }

        private async Task<bool> IsBannedAsync(HttpContext context, string ip)
        {
            BanRecord? ban;
            try
            {
                ban = await _bans.GetBanAsync(ip, context.RequestAborted);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Error(
                    "BotDefense ban store read failed for " + ip + " " + APIUtility.DescribeRequest(context) + "; "
                    + (_options.BlockWhenBanStoreFails ? "blocking (BlockWhenBanStoreFails)." : "letting the request through (BlockWhenBanStoreFails is off)."), ex));
                if (_options.BlockWhenBanStoreFails)
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return true;
                }
                return false;
            }
            if (ban == null)
            {
                return false;
            }
            string? trustedCaller = await ResolveTrustedCallerAsync(context, ip);
            if (trustedCaller != null)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                    "BotDefense: ban on " + ip + " (" + ban.Reason + ") NOT enforced for trusted caller " + trustedCaller + " " + APIUtility.DescribeRequest(context) + "."));
                return false;
            }
            if (ban.Category == BanCategory.SecretsHoneypot && _options.HoneypotPaths.ZipBombOneIn > 0
                && _random(_options.HoneypotPaths.ZipBombOneIn) == 0)
            {
                await ServeZipBombAsync(context, ip);
                return true;
            }
            Block(context, StatusCodes.Status403Forbidden, ip, "IP is banned " + (ban.ExpiresAt == DateTimeOffset.MaxValue ? "permanently" : "until " + ban.ExpiresAt.ToString("u", CultureInfo.InvariantCulture)) + " (" + ban.Reason + ")");
            await WriteBannedAsync(context, NextReturnMessage());
            return true;
        }

        /// <summary>
        /// Runs <see cref="BotDefenseOptions.TrustedCaller"/>. Null when no hook is set, the hook returns a blank id, or it throws (fail closed).
        /// </summary>
        private async Task<string?> ResolveTrustedCallerAsync(HttpContext context, string? ip)
        {
            if (_options.TrustedCaller == null)
            {
                return null;
            }
            string? id;
            try
            {
                id = await _options.TrustedCaller(context);
            }
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Error(
                    "BotDefense TrustedCaller hook threw for " + (ip == null ? "(no client address)" : ip) + " " + APIUtility.DescribeRequest(context)
                    + "; treating the caller as untrusted.", ex));
                return null;
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }
            return id;
        }

        private async Task<bool> BanAsync(string ip, BanRecord record)
        {
            try
            {
                await _bans.BanAsync(ip, record.Reason, record.Category, record.Path, record.UserAgent, _options.HoneypotPaths.Permanent ? TimeSpan.MaxValue : _options.HoneypotPaths.BanDuration, CancellationToken.None);
                return true;
            }
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Error("BotDefense ban store write failed for " + ip + " (" + record.Reason + "); the IP is not banned.", ex));
                return false;
            }
        }

        private bool CheckRateLimit(HttpContext context, string ip)
        {
            TimeSpan retryAfter;
            RouteRateLimit? route = FindRoute(context.Request.Path);
            if (route != null && !_limiter.TryAcquire(ip + "|" + route.PathPrefix, route.Limit, route.Window, out retryAfter))
            {
                Throttle(context, ip, "rate limit " + route.Limit + " per " + route.Window + " on " + route.PathPrefix, retryAfter);
                return true;
            }
            if (_options.RateLimit.PerIpLimit > 0 && !_limiter.TryAcquire(ip + "|*", _options.RateLimit.PerIpLimit, _options.RateLimit.PerIpWindow, out retryAfter))
            {
                Throttle(context, ip, "rate limit " + _options.RateLimit.PerIpLimit + " per " + _options.RateLimit.PerIpWindow + " per IP", retryAfter);
                return true;
            }
            return false;
        }

        private RouteRateLimit? FindRoute(PathString path)
        {
            RouteRateLimit? best = null;
            if (_options.RateLimit.Routes == null)
            {
                return null;
            }
            foreach (RouteRateLimit route in _options.RateLimit.Routes)
            {
                if (path.StartsWithSegments(new PathString(route.PathPrefix.TrimEnd('/')), StringComparison.OrdinalIgnoreCase)
                    && (best == null || route.PathPrefix.Length > best.PathPrefix.Length))
                {
                    best = route;
                }
            }
            return best;
        }

        private static void Throttle(HttpContext context, string ip, string rule, TimeSpan retryAfter)
        {
            int seconds = (int)Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds));
            context.Response.Headers["Retry-After"] = seconds.ToString(CultureInfo.InvariantCulture);
            Block(context, StatusCodes.Status429TooManyRequests, ip, rule);
        }

        private static void Block(HttpContext context, int status, string? ip, string rule)
        {
            context.Response.StatusCode = status;
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "BotDefense blocked " + (ip == null ? "(no client address)" : ip) + " " + APIUtility.DescribeRequest(context) + ": " + rule + "."));
        }
    }
}
