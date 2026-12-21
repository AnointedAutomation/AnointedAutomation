// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.BotDefense
{
    [Collection("Sequential")]
    public class UnbanLinkTests
    {
        private const string ExistingFirstJson = "{\"success\":false,\"message\":\"Thou shalt not covet thy neighbor's credentials. Banned.\",\"statusCode\":403}";

        private const string LinkFirstJson = "{\"success\":false,\"message\":\"Thou shalt not covet thy neighbor's credentials. Banned.\",\"statusCode\":403,\"unbanRequestUrl\":\"https://example.test/unban\",\"note\":\"You may file exactly one unban request.\"}";

        private const string Peer = "198.51.100.9";

        private const string UnbanUrl = "https://example.test/unban";

        [Fact]
        public async Task ApiPath_FirstBanAndReturnVisit_CarryTheUnbanLink()
        {
            InMemoryBanStore bans = new InMemoryBanStore();
            BotDefenseMiddleware middleware = Build(WithLink, bans);
            DefaultHttpContext first = Request("/.env");
            first.Request.Headers["Accept"] = "application/json";
            await middleware.InvokeAsync(first);
            Assert.Equal(403, first.Response.StatusCode);
            Assert.Equal(LinkFirstJson, BodyText(first));

            DefaultHttpContext again = Request("/api/products");
            await middleware.InvokeAsync(again);
            Assert.Equal(403, again.Response.StatusCode);
            string body = BodyText(again);
            Assert.Contains("\"unbanRequestUrl\":\"" + UnbanUrl + "\"", body);
            Assert.Contains("\"note\":\"You may file exactly one unban request.\"", body);
            Assert.Contains("\"success\":false", body);
        }

        [Fact]
        public async Task OffByDefault_NeverAddsTheLink()
        {
            InMemoryBanStore bans = new InMemoryBanStore();
            BotDefenseMiddleware middleware = Build(o => o.UnbanLinkPaths.Add("/api"), bans);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/api/x", "application/json");
            await middleware.InvokeAsync(again);
            Assert.DoesNotContain("unbanRequestUrl", BodyText(again));
            Assert.Null(new BotDefenseOptions().UnbanRequestUrl);
            Assert.Null(new BotDefenseOptions().UnbanRequestPath);
            Assert.False(new HoneypotPathOptions().Permanent);
        }

        [Fact]
        public async Task OtherPath_KeepsTheExistingBody()
        {
            InMemoryBanStore bans = new InMemoryBanStore();
            BotDefenseMiddleware middleware = Build(WithLink, bans);
            DefaultHttpContext first = Request("/.env");
            await middleware.InvokeAsync(first);
            Assert.Equal(ExistingFirstJson, BodyText(first));

            DefaultHttpContext again = Request("/index.html");
            await middleware.InvokeAsync(again);
            string body = BodyText(again);
            Assert.Equal(403, again.Response.StatusCode);
            Assert.Contains("\"success\":false", body);
            Assert.DoesNotContain("unbanRequestUrl", body);
        }

        [Fact]
        public async Task Permanent_InMemoryStoreNeverExpiresAndDoesNotOverflow()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);
            DateTimeOffset clock = now;
            InMemoryBanStore bans = new InMemoryBanStore(() => clock);
            await bans.BanAsync(Peer, "perm", BanCategory.Honeypot, "/.env", "probe/1.0", TimeSpan.MaxValue, CancellationToken.None);
            clock = now.AddYears(500);
            BanRecord? ban = await bans.GetBanAsync(Peer, CancellationToken.None);
            Assert.NotNull(ban);
            Assert.Equal(DateTimeOffset.MaxValue, ban.ExpiresAt);
            await bans.BanAsync(Peer, "again", BanCategory.Honeypot, "/.env", "probe/1.0", TimeSpan.FromDays(1), CancellationToken.None);
            BanRecord? again = await bans.GetBanAsync(Peer, CancellationToken.None);
            Assert.NotNull(again);
            Assert.Equal(DateTimeOffset.MaxValue, again.ExpiresAt);
        }

        [Fact]
        public async Task Permanent_PassesMaxValueToTheStore()
        {
            RecordingStore store = new RecordingStore();
            await Build(o => o.HoneypotPaths.Permanent = true, store).InvokeAsync(Request("/.env"));
            Assert.Equal(TimeSpan.MaxValue, store.LastDuration);
        }

        [Fact]
        public async Task UnbanRequestPath_PassesThroughForABannedIp_AndIsNotAHoneypot()
        {
            InMemoryBanStore bans = new InMemoryBanStore();
            int next = 0;
            BotDefenseMiddleware middleware = Build(o => { WithLink(o); o.UnbanRequestPath = "/api/unban"; o.HoneypotPaths.Paths.Add("/api/unban"); }, bans, () => next++);
            await bans.BanAsync(Peer, "test", BanCategory.Honeypot, "/x", "probe/1.0", TimeSpan.FromHours(1), CancellationToken.None);

            DefaultHttpContext blocked = Request("/api/other");
            await middleware.InvokeAsync(blocked);
            Assert.Equal(403, blocked.Response.StatusCode);
            Assert.Equal(0, next);

            DefaultHttpContext unban = Request("/API/unban/");
            await middleware.InvokeAsync(unban);
            Assert.Equal(1, next);
            Assert.Equal(200, unban.Response.StatusCode);
        }

        [Fact]
        public void Validate_PermanentAllowsAnyDuration_AndRejectsBadUnbanOptions()
        {
            BotDefenseOptions ok = new BotDefenseOptions { Enabled = true };
            ok.HoneypotPaths.Enabled = true;
            ok.HoneypotPaths.Permanent = true;
            ok.HoneypotPaths.BanDuration = TimeSpan.Zero;
            ok.Validate();

            BotDefenseOptions badUrl = new BotDefenseOptions { Enabled = true, UnbanRequestUrl = "ftp://x" };
            Assert.Throws<InvalidOperationException>(() => badUrl.Validate());
            BotDefenseOptions badPath = new BotDefenseOptions { Enabled = true, UnbanRequestPath = "unban" };
            Assert.Throws<InvalidOperationException>(() => badPath.Validate());
            BotDefenseOptions rootPath = new BotDefenseOptions { Enabled = true, UnbanRequestPath = "/" };
            Assert.Throws<InvalidOperationException>(() => rootPath.Validate());
            BotDefenseOptions badLink = new BotDefenseOptions { Enabled = true };
            badLink.UnbanLinkPaths.Add("api");
            Assert.Throws<InvalidOperationException>(() => badLink.Validate());
        }

        [Fact]
        public async Task ZipBomb_StillWinsOverTheUnbanBody()
        {
            InMemoryBanStore bans = new InMemoryBanStore();
            BotDefenseMiddleware middleware = Build(o => { WithLink(o); o.HoneypotPaths.ZipBombOneIn = 1; o.HoneypotPaths.ZipBombExpandedBytes = 1024 * 1024; }, bans, null, max => 0);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/api/x");
            await middleware.InvokeAsync(again);
            Assert.Equal(200, again.Response.StatusCode);
            Assert.Equal("application/zip", again.Response.ContentType);
        }

        private static string BodyText(DefaultHttpContext context)
        {
            context.Response.Body.Position = 0;
            return new StreamReader(context.Response.Body).ReadToEnd();
        }

        private static BotDefenseMiddleware Build(Action<BotDefenseOptions> configure, IBanStore bans, Action? onNext = null, Func<int, int>? random = null)
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = 0;
            configure(options);
            return new BotDefenseMiddleware(ctx => { if (onNext != null) { onNext(); } return Task.CompletedTask; }, Options.Create(options), bans, new NoCrawlers(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow), random == null ? (max => 1) : random);
        }

        private static DefaultHttpContext Request(string path, string? accept = null)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(Peer);
            context.Request.Path = path;
            context.Request.Headers["User-Agent"] = "probe/1.0";
            if (accept != null)
            {
                context.Request.Headers["Accept"] = accept;
            }
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static void WithLink(BotDefenseOptions o)
        {
            o.UnbanRequestUrl = UnbanUrl;
            o.UnbanLinkPaths.Add("/api");
        }

        private sealed class NoCrawlers : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(System.Net.IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }
        }

        private sealed class RecordingStore : IBanStore
        {
            public TimeSpan LastDuration;

            public Task BanAsync(string ip, string reason, BanCategory category, string? path, string? userAgent, TimeSpan duration, CancellationToken cancellationToken)
            {
                LastDuration = duration;
                return Task.CompletedTask;
            }

            public Task<BanRecord?> GetBanAsync(string ip, CancellationToken cancellationToken)
            {
                return Task.FromResult<BanRecord?>(null);
            }

            public Task UnbanAsync(string ip, CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }
        }
    }
}
