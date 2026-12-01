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
    public class HoneypotBanTests
    {
        private const string FirstJson = "{\"success\":false,\"message\":\"Thou shalt not covet thy neighbor's credentials. Banned.\",\"statusCode\":403}";

        private sealed class FailingWriteStore : IBanStore
        {
            public Task<BanRecord?> GetBanAsync(string ip, CancellationToken cancellationToken)
            {
                return Task.FromResult<BanRecord?>(null);
            }

            public Task BanAsync(string ip, string reason, BanCategory category, string? path, string? userAgent, TimeSpan duration, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("store down");
            }

            public Task UnbanAsync(string ip, CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }
        }

        private sealed class NoCrawlers : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(System.Net.IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }
        }

        private static BotDefenseMiddleware Build(Action<BotDefenseOptions> configure, IBanStore bans, Func<int, int>? random = null)
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.WordPress = true;
            options.HoneypotPaths.Php = true;
            options.HoneypotPaths.Recon = true;
            options.HoneypotPaths.ZipBombOneIn = 0;
            configure(options);
            return new BotDefenseMiddleware(ctx => Task.CompletedTask, Options.Create(options), bans, new NoCrawlers(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow), random == null ? (max => 1) : random);
        }

        private static InMemoryBanStore Store()
        {
            return new InMemoryBanStore(() => DateTimeOffset.UtcNow);
        }

        private static DefaultHttpContext Request(string path, string peer = "198.51.100.9", string userAgent = "probe/1.0")
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(peer);
            context.Request.Path = path;
            context.Request.Headers["User-Agent"] = userAgent;
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static string BodyText(DefaultHttpContext context)
        {
            context.Response.Body.Position = 0;
            return new StreamReader(context.Response.Body).ReadToEnd();
        }

        [Theory]
        [InlineData("/.env")]
        [InlineData("/.env.local")]
        [InlineData("/app/.env.production")]
        [InlineData("/x/.env.backup")]
        [InlineData("/.git/config")]
        [InlineData("/a/b/.aws/credentials")]
        [InlineData("/.svn/entries")]
        [InlineData("/.vscode/sftp.json")]
        [InlineData("/.DS_Store")]
        [InlineData("/wp-admin")]
        [InlineData("/wp-login.php")]
        [InlineData("/xmlrpc.php")]
        [InlineData("/wp-content/uploads/x.php")]
        [InlineData("/wp-includes/js/a.js")]
        [InlineData("/blog/wlwmanifest.xml")]
        [InlineData("/phpmyadmin")]
        [InlineData("/cgi-bin/test.cgi")]
        [InlineData("/info.php")]
        [InlineData("/phpinfo.php")]
        [InlineData("/actuator/env")]
        [InlineData("/v2/_catalog")]
        [InlineData("/ecp/")]
        [InlineData("/server-status")]
        public async Task DefaultHoneypots_BanOnFirstHit(string path)
        {
            InMemoryBanStore bans = Store();
            DefaultHttpContext context = Request(path);
            await Build(o => { }, bans).InvokeAsync(context);
            Assert.Equal(403, context.Response.StatusCode);
            Assert.Equal(FirstJson, BodyText(context));
            Assert.NotNull(await bans.GetBanAsync("198.51.100.9", CancellationToken.None));
        }

        [Theory]
        [InlineData("/config.json")]
        [InlineData("/api/products")]
        [InlineData("/environment")]
        [InlineData("/index.html")]
        public async Task OrdinaryPaths_AreNotHoneypots(string path)
        {
            InMemoryBanStore bans = Store();
            int next = 0;
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = 0;
            BotDefenseMiddleware middleware = new BotDefenseMiddleware(ctx => { next++; return Task.CompletedTask; }, Options.Create(options), bans, new NoCrawlers(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow));
            await middleware.InvokeAsync(Request(path));
            Assert.Equal(1, next);
            Assert.Null(await bans.GetBanAsync("198.51.100.9", CancellationToken.None));
        }

        [Fact]
        public async Task FirstHit_StoresFullHoneypotRecord()
        {
            InMemoryBanStore bans = Store();
            DateTimeOffset before = DateTimeOffset.UtcNow;
            await Build(o => o.HoneypotPaths.BanDuration = TimeSpan.FromDays(30), bans).InvokeAsync(Request("/wp-login.php", userAgent: "zgrab/0.x"));
            BanRecord? record = await bans.GetBanAsync("198.51.100.9", CancellationToken.None);
            Assert.NotNull(record);
            Assert.Equal(BanCategory.Honeypot, record.Category);
            Assert.Equal("/wp-login.php", record.Path);
            Assert.Equal("zgrab/0.x", record.UserAgent);
            Assert.Contains("/wp-login.php", record.Reason);
            Assert.True(record.CreatedAt >= before);
            Assert.True(record.ExpiresAt >= before.AddDays(30));
        }

        [Fact]
        public async Task BannedIp_LaterRequests_AlternateReturnMessages()
        {
            InMemoryBanStore bans = Store();
            BotDefenseMiddleware middleware = Build(o => { }, bans);
            await middleware.InvokeAsync(Request("/.env"));
            string[] seen = new string[4];
            for (int i = 0; i < seen.Length; i++)
            {
                DefaultHttpContext context = Request("/api/products");
                await middleware.InvokeAsync(context);
                Assert.Equal(403, context.Response.StatusCode);
                Assert.Equal("application/json", context.Response.ContentType);
                seen[i] = BodyText(context);
            }
            Assert.Contains("Forgiven? Yes. Unbanned? No. Go and sin no more.", seen[0]);
            Assert.Contains("We turned the other cheek. That one is blocked too.", seen[1]);
            Assert.Equal(seen[0], seen[2]);
            Assert.Equal(seen[1], seen[3]);
            Assert.Contains("\"statusCode\":403", seen[0]);
            Assert.Contains("\"success\":false", seen[0]);
        }

        [Fact]
        public async Task ConfiguredMessages_ReplaceDefaults()
        {
            InMemoryBanStore bans = Store();
            BotDefenseMiddleware middleware = Build(o =>
            {
                o.HoneypotPaths.FirstBanMessage = "first";
                o.ReturnMessages = new List<string> { "one", "two", "three" };
            }, bans);
            DefaultHttpContext first = Request("/.env");
            await middleware.InvokeAsync(first);
            Assert.Contains("\"message\":\"first\"", BodyText(first));
            string[] expected = { "one", "two", "three", "one" };
            foreach (string message in expected)
            {
                DefaultHttpContext again = Request("/x");
                await middleware.InvokeAsync(again);
                Assert.Contains("\"message\":\"" + message + "\"", BodyText(again));
            }
        }

        [Theory]
        [InlineData("173.245.48.10")]
        [InlineData("10.1.2.3")]
        [InlineData("127.0.0.1")]
        [InlineData("100.64.0.5")]
        public async Task NeverBanAddresses_AreNotBanned_ButStillAnswered(string peer)
        {
            InMemoryBanStore bans = Store();
            DefaultHttpContext context = Request("/.env", peer);
            await Build(o => { }, bans).InvokeAsync(context);
            Assert.Equal(403, context.Response.StatusCode);
            Assert.Null(await bans.GetBanAsync(peer, CancellationToken.None));
        }

        [Fact]
        public async Task CdnGuardOff_BansCdnEdge()
        {
            InMemoryBanStore bans = Store();
            await Build(o => o.HoneypotPaths.NeverBanCdnEdges = false, bans).InvokeAsync(Request("/.env", "173.245.48.10"));
            Assert.NotNull(await bans.GetBanAsync("173.245.48.10", CancellationToken.None));
        }

        [Fact]
        public async Task ExtraNeverBanNetworks_AreNotBanned()
        {
            InMemoryBanStore bans = Store();
            await Build(o => o.HoneypotPaths.NeverBanNetworks.Add("203.0.113.0/24"), bans).InvokeAsync(Request("/.env", "203.0.113.7"));
            Assert.Null(await bans.GetBanAsync("203.0.113.7", CancellationToken.None));
        }

        [Fact]
        public async Task BanStoreWriteFailure_StillAnswersTheBot()
        {
            DefaultHttpContext context = Request("/.env");
            await Build(o => o.BlockWhenBanStoreFails = false, new FailingWriteStore()).InvokeAsync(context);
            Assert.Equal(403, context.Response.StatusCode);
            Assert.Equal(FirstJson, BodyText(context));
        }

        [Fact]
        public async Task InMemoryBanStore_KeepsOriginalCreatedAt_OnExtend()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
            InMemoryBanStore store = new InMemoryBanStore(() => now);
            await store.BanAsync("1.1.1.1", "a", BanCategory.Honeypot, "/a", "ua", TimeSpan.FromHours(1), CancellationToken.None);
            now = now.AddMinutes(10);
            await store.BanAsync("1.1.1.1", "b", BanCategory.Honeypot, "/b", "ua", TimeSpan.FromHours(1), CancellationToken.None);
            BanRecord? record = await store.GetBanAsync("1.1.1.1", CancellationToken.None);
            Assert.NotNull(record);
            Assert.Equal(now.AddHours(1), record.ExpiresAt);
            Assert.Equal(now.AddMinutes(-10), record.CreatedAt);
        }

        [Fact]
        public void Validate_RejectsBlankReturnMessage()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.ReturnMessages = new List<string> { "ok", " " };
            Assert.Throws<InvalidOperationException>(() => options.Validate());
        }

        [Fact]
        public void Validate_RejectsBadNeverBanNetwork()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = 0;
            options.HoneypotPaths.NeverBanNetworks.Add("not-a-cidr");
            Assert.ThrowsAny<Exception>(() => options.Validate());
        }
    }
}
