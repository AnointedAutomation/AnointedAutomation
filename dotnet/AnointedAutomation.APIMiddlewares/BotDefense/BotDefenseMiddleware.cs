// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
        private const string UnbanNote = "You may file exactly one unban request.";
        private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private readonly List<string> _badFragments = new List<string>();
        private readonly IBanStore _bans;
        private readonly ICrawlerVerifier _crawlers;
        private readonly PathExemptions _exemptions;
        private readonly List<GoodCrawler> _goodCrawlers;
        private readonly HoneypotMatcher _honeypot;
        private readonly FixedWindowRateLimiter _limiter;
        private readonly IpNetworkList _neverBan;
        private readonly RequestDelegate _next;
        private readonly BotDefenseOptions _options;
        private readonly Func<int, int> _random;
        private readonly List<string> _returnMessages;
        private readonly IpNetworkList _trustedProxies;
        private long _returnCounter;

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
            // One shared non-routable list (ClientIpResolver), never a private copy: bot defense, the ban store and the tracker must agree on who is not a visitor.
            List<string> neverBan = new List<string>(ClientIpResolver.NonPublicRanges);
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
            if (await PassThroughAsync(context))
            {
                return;
            }

            IPAddress? client = ResolveClient(context);
            string? ip = client == null ? null : client.ToString();
            string userAgent = context.Request.Headers["User-Agent"].ToString();

            if (await PassVerifiedCrawlerAsync(context, client, ip, userAgent))
            {
                return;
            }

            (HoneypotCategory category, bool honeypotPath, bool banned) = await ClassifyHoneypotAsync(context, ip);
            if (banned)
            {
                return;
            }
            if (honeypotPath && await HandleHoneypotAsync(context, client, ip, userAgent, category))
            {
                return;
            }
            if (BlockBadUserAgent(context, ip, userAgent))
            {
                return;
            }
            if (BlockIfRateLimited(context, ip))
            {
                return;
            }

            await _next(context);
        }

        internal async Task<bool> BanAsync(string ip, BanRecord record)
        {
            // A non-public address is never a real visitor, and the unknown-address placeholder is not an address to ban.
            IPAddress? parsed;
            if (string.Equals(ip, APIUtility.UnknownClientIp, StringComparison.Ordinal)
                || (IPAddress.TryParse(ip, out parsed) && ClientIpResolver.IsNonPublic(parsed)))
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("BotDefense: refused to ban non-public or unknown address " + ip + " for " + record.Reason));
                return false;
            }
            try
            {
                await _bans.BanAsync(ip, record.Reason, record.Category, record.Path, record.UserAgent, _options.HoneypotPaths.Permanent ? TimeSpan.MaxValue : _options.HoneypotPaths.BanDuration, CancellationToken.None);
                return true;
            }
            catch (InvalidOperationException ex)
            {
                return HandleBanWriteFailure(ip, record, ex);
            }
            catch (IOException ex)
            {
                return HandleBanWriteFailure(ip, record, ex);
            }
            catch (TimeoutException ex)
            {
                return HandleBanWriteFailure(ip, record, ex);
            }
            catch (OperationCanceledException ex)
            {
                return HandleBanWriteFailure(ip, record, ex);
            }
        }

        private static void Block(HttpContext context, int status, string? ip, string rule)
        {
            context.Response.StatusCode = status;
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "BotDefense blocked " + (ip == null ? "(no client address)" : ip) + " " + APIUtility.DescribeRequest(context) + ": " + rule + "."));
        }

        private bool BlockBadUserAgent(HttpContext context, string? ip, string userAgent)
        {
            if (!_options.UserAgent.Enabled)
            {
                return false;
            }
            string? reason = CheckUserAgent(userAgent);
            if (reason == null)
            {
                return false;
            }
            Block(context, StatusCodes.Status403Forbidden, ip, reason);
            return true;
        }

        private bool BlockIfRateLimited(HttpContext context, string? ip)
        {
            return _options.RateLimit.Enabled && ip != null && CheckRateLimit(context, ip);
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

        private string? CheckUserAgent(string userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return _options.UserAgent.BlockEmpty ? "empty User-Agent" : null;
            }
            string? fragment = _badFragments.FirstOrDefault(
                candidate => userAgent.Contains(candidate, StringComparison.OrdinalIgnoreCase));
            return fragment == null ? null : "User-Agent matches bad bot '" + fragment + "'";
        }

        private async Task<(HoneypotCategory Category, bool HoneypotPath, bool Banned)> ClassifyHoneypotAsync(HttpContext context, string? ip)
        {
            HoneypotCategory category = _options.HoneypotPaths.Enabled
                ? _honeypot.Match(context.Request.Path)
                : HoneypotCategory.None;
            if (IsUnbanRequest(context))
            {
                // A banned caller must be able to reach the unban request: no ban enforcement and no honeypot check here.
                return (HoneypotCategory.None, false, false);
            }
            bool banned = ip != null && await IsBannedAsync(context, ip);
            return (category, category != HoneypotCategory.None, banned);
        }

        private GoodCrawler? FindClaimedCrawler(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
            {
                return null;
            }
            return _goodCrawlers.FirstOrDefault(crawler => userAgent.Contains(crawler.UserAgentFragment, StringComparison.OrdinalIgnoreCase));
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

        private bool HandleBanReadFailure(HttpContext context, string ip, Exception ex)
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

        private static bool HandleBanWriteFailure(string ip, BanRecord record, Exception ex)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Error("BotDefense ban store write failed for " + ip + " (" + record.Reason + "); the IP is not banned.", ex));
            return false;
        }

        private async Task<bool> HandleHoneypotAsync(HttpContext context, IPAddress? client, string? ip, string userAgent, HoneypotCategory category)
        {
            string? trustedCaller = await TrustedCallerResolver.ResolveAsync(_options.TrustedCaller, context, ip, "BotDefense");
            if (trustedCaller != null)
            {
                // Owner ruling: a request that authenticated successfully is never banned, whatever path it asked for.
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                    "BotDefense: trusted caller " + trustedCaller + " from " + (ip == null ? "(no client address)" : ip) + " hit a honeypot path "
                    + APIUtility.DescribeRequest(context) + "; answered 404, IP NOT banned."));
                return true;
            }
            if (client != null && _neverBan.Contains(client))
            {
                // A CDN edge or private address seen as the client is not the visitor: banning it would lock out everyone behind it.
                Block(context, _options.HoneypotPaths.ResponseStatus, ip, "honeypot path hit from a never-ban address (CDN edge or non-routable), IP NOT banned");
                await WriteJsonAsync(context, _options.HoneypotPaths.ResolveFirstBanMessage());
                return true;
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
            Block(context, _options.HoneypotPaths.ResponseStatus, ip, HoneypotBlockRule(banned));
            await WriteBannedAsync(context, _options.HoneypotPaths.ResolveFirstBanMessage());
            return true;
        }

        private string HoneypotBlockRule(bool banned)
        {
            if (!banned)
            {
                return "honeypot path hit, IP not banned (ban store failed or no client address)";
            }
            string duration = _options.HoneypotPaths.Permanent ? "permanently" : "for " + _options.HoneypotPaths.BanDuration;
            return "honeypot path hit, IP banned " + duration;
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
            catch (InvalidOperationException ex)
            {
                return HandleBanReadFailure(context, ip, ex);
            }
            catch (IOException ex)
            {
                return HandleBanReadFailure(context, ip, ex);
            }
            catch (TimeoutException ex)
            {
                return HandleBanReadFailure(context, ip, ex);
            }
            catch (OperationCanceledException ex)
            {
                return HandleBanReadFailure(context, ip, ex);
            }
            if (ban == null)
            {
                return false;
            }
            string? trustedCaller = await TrustedCallerResolver.ResolveAsync(_options.TrustedCaller, context, ip, "BotDefense");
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

        private bool IsUnbanRequest(HttpContext context)
        {
            return _options.UnbanRequestPath != null
                && context.Request.Path.HasValue
                && string.Equals(context.Request.Path.Value.TrimEnd('/'), _options.UnbanRequestPath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
        }

        private void LogWarmZipBombFailure(Exception ex)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "BotDefense could not prebuild the " + _options.HoneypotPaths.ZipBombExpandedBytes + " byte zip bomb; it will be retried on the first .env probe.", ex));
        }

        private string NextReturnMessage()
        {
            long n = Interlocked.Increment(ref _returnCounter);
            return _returnMessages[(int)((n - 1) % _returnMessages.Count)];
        }

        private async Task<bool> PassThroughAsync(HttpContext context)
        {
            if (_options.Enabled && !_exemptions.IsExempt(context.Request.Path))
            {
                return false;
            }
            await _next(context);
            return true;
        }

        private async Task<bool> PassVerifiedCrawlerAsync(HttpContext context, IPAddress? client, string? ip, string userAgent)
        {
            if (!_options.UserAgent.Enabled)
            {
                return false;
            }
            GoodCrawler? claimed = FindClaimedCrawler(userAgent);
            if (claimed == null)
            {
                return false;
            }
            bool verified = client != null && await _crawlers.VerifyAsync(client, claimed.HostSuffixes, context.RequestAborted);
            if (verified)
            {
                await _next(context);
                return true;
            }
            Block(context, StatusCodes.Status403Forbidden, ip, "spoofed crawler: claims " + claimed.Name + " but reverse DNS does not confirm it");
            return true;
        }

        private IPAddress? ResolveClient(HttpContext context)
        {
            IPAddress? client = ClientIpResolver.Resolve(context, _trustedProxies, _options.ClientIp.HonorCfConnectingIp, ClientIpResolver.CloudflareEdge, ClientIpHeaderSetting.Effective(_options.ClientIp.ClientIpHeader));
            // Dual-mode sockets report an IPv4 peer as ::ffff:a.b.c.d; one canonical form keeps ban and rate-limit keys unified.
            return client != null && client.IsIPv4MappedToIPv6 ? client.MapToIPv4() : client;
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

        private static void Throttle(HttpContext context, string ip, string rule, TimeSpan retryAfter)
        {
            int seconds = (int)Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds));
            context.Response.Headers["Retry-After"] = seconds.ToString(CultureInfo.InvariantCulture);
            Block(context, StatusCodes.Status429TooManyRequests, ip, rule);
        }

        private bool WantsUnbanLink(HttpContext context)
        {
            if (_options.UnbanLinkPaths.Any(prefix => context.Request.Path.StartsWithSegments(new PathString(prefix.TrimEnd('/')), StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
            return context.Request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private void WarmZipBomb()
        {
            try
            {
                ZipBomb.Get(_options.HoneypotPaths.ZipBombExpandedBytes);
            }
            catch (InvalidOperationException ex)
            {
                LogWarmZipBombFailure(ex);
            }
            catch (IOException ex)
            {
                LogWarmZipBombFailure(ex);
            }
            catch (ArgumentException ex)
            {
                LogWarmZipBombFailure(ex);
            }
        }

        private async Task WriteBannedAsync(HttpContext context, string message)
        {
            bool withLink = _options.UnbanRequestUrl != null && WantsUnbanLink(context);
            await WriteJsonAsync(context, message, withLink ? _options.UnbanRequestUrl : null);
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
    }
}
