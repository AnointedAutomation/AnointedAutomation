// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.BotDefense
{
    [Collection("Sequential")]
    public class ZipBombTests
    {
        [Fact]
        public void Get_IsValidZipThatExpandsToConfiguredSizeAndStaysSmall()
        {
            long expanded = 8L * 1024 * 1024;
            byte[] bytes = ZipBomb.Get(expanded);
            Assert.True(bytes.Length < expanded / 100);
            using (ZipArchive archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
            {
                ZipArchiveEntry entry = Assert.Single(archive.Entries);
                Assert.Equal(".env", entry.Name);
                Assert.Equal(expanded, entry.Length);
                long total = 0;
                byte[] buffer = new byte[65536];
                using (Stream s = entry.Open())
                {
                    int n;
                    while ((n = s.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        total += n;
                    }
                }
                Assert.Equal(expanded, total);
            }
        }

        [Fact]
        public void Get_CachesPerSize()
        {
            Assert.Same(ZipBomb.Get(1024), ZipBomb.Get(1024));
            Assert.NotSame(ZipBomb.Get(1024), ZipBomb.Get(2048));
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        [InlineData(ZipBomb.MaxExpandedBytes + 1)]
        public void Get_RejectsOutOfRangeSize(long size)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ZipBomb.Get(size));
        }

        private static BotDefenseMiddleware Build(Action<BotDefenseOptions> configure, out InMemoryBanStore bans, Func<int, int>? random = null)
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.WordPress = true;
            options.HoneypotPaths.ZipBombOneIn = 3;
            configure(options);
            bans = new InMemoryBanStore(() => DateTimeOffset.UtcNow);
            return new BotDefenseMiddleware(ctx => Task.CompletedTask, Options.Create(options), bans, new FakeVerifier(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow), random == null ? (max => 0) : random);
        }

        private sealed class FakeVerifier : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(System.Net.IPAddress address, System.Collections.Generic.IReadOnlyList<string> hostSuffixes, System.Threading.CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }
        }

        private static DefaultHttpContext Request(string path, string peer = "198.51.100.9", string? userAgent = null)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(peer);
            context.Request.Path = path;
            if (userAgent != null)
            {
                context.Request.Headers["User-Agent"] = userAgent;
            }
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static string BodyText(DefaultHttpContext context)
        {
            context.Response.Body.Position = 0;
            return new StreamReader(context.Response.Body).ReadToEnd();
        }

        [Fact]
        public async Task FirstHit_IsNeverTheZipBomb_EvenWithDieAlwaysHitting()
        {
            BotDefenseMiddleware middleware = Build(o => o.HoneypotPaths.ZipBombExpandedBytes = 4L * 1024 * 1024, out InMemoryBanStore bans, max => 0);
            DefaultHttpContext context = Request("/app/.env");
            await middleware.InvokeAsync(context);
            Assert.Equal(403, context.Response.StatusCode);
            Assert.Equal("application/json", context.Response.ContentType);
            Assert.Equal("{\"success\":false,\"message\":\"Thou shalt not covet thy neighbor's credentials. Banned.\",\"statusCode\":403}", BodyText(context));
            Assert.NotNull(await bans.GetBanAsync("198.51.100.9", System.Threading.CancellationToken.None));
        }

        [Fact]
        public async Task HoneypotBannedIp_ReturningToHoneypotPath_GetsZipBombWhenDieHits()
        {
            BotDefenseMiddleware middleware = Build(o => o.HoneypotPaths.ZipBombExpandedBytes = 4L * 1024 * 1024, out InMemoryBanStore bans, max => 0);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/app/.env.local");
            await middleware.InvokeAsync(again);
            Assert.Equal(200, again.Response.StatusCode);
            Assert.Equal("application/zip", again.Response.ContentType);
            Assert.Equal(ZipBomb.Get(4L * 1024 * 1024).Length, again.Response.Body.Length);
        }

        [Fact]
        public async Task HoneypotBannedIp_DieMisses_GetsReturnMessage()
        {
            BotDefenseMiddleware middleware = Build(o => { }, out InMemoryBanStore bans, max => max - 1);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/app/.env.local");
            await middleware.InvokeAsync(again);
            Assert.Equal(403, again.Response.StatusCode);
            Assert.Contains("Forgiven? Yes. Unbanned? No. Go and sin no more.", BodyText(again));
        }

        [Fact]
        public async Task DieRollsOneInConfiguredSides()
        {
            int requestedMax = 0;
            BotDefenseMiddleware middleware = Build(o => o.HoneypotPaths.ZipBombOneIn = 5, out InMemoryBanStore bans, max => { requestedMax = max; return 1; });
            await middleware.InvokeAsync(Request("/.env"));
            await middleware.InvokeAsync(Request("/app/.env.local"));
            Assert.Equal(5, requestedMax);
        }

        [Fact]
        public async Task SecretsBannedIp_AnyLaterPath_GetsZipBombWhenDieHits()
        {
            BotDefenseMiddleware middleware = Build(o => o.HoneypotPaths.ZipBombExpandedBytes = 4L * 1024 * 1024, out InMemoryBanStore bans, max => 0);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/api/products");
            await middleware.InvokeAsync(again);
            Assert.Equal(200, again.Response.StatusCode);
            Assert.Equal("application/zip", again.Response.ContentType);
        }

        [Fact]
        public async Task SecretsBannedIp_AnyLaterPath_DieMisses_GetsReturnMessage()
        {
            BotDefenseMiddleware middleware = Build(o => { }, out InMemoryBanStore bans, max => max - 1);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/api/products");
            await middleware.InvokeAsync(again);
            Assert.Equal(403, again.Response.StatusCode);
            Assert.Equal("application/json", again.Response.ContentType);
            Assert.Contains("Forgiven? Yes.", BodyText(again));
        }

        [Fact]
        public async Task SecretsHit_RecordsSecretsHoneypotBanCategory()
        {
            BotDefenseMiddleware middleware = Build(o => { }, out InMemoryBanStore bans, max => 0);
            await middleware.InvokeAsync(Request("/.env"));
            BanRecord? ban = await bans.GetBanAsync("198.51.100.9", System.Threading.CancellationToken.None);
            Assert.NotNull(ban);
            Assert.Equal(BanCategory.SecretsHoneypot, ban.Category);
        }

        [Fact]
        public async Task ManualBan_NeverGetsZipBomb_OnAnyPath()
        {
            BotDefenseMiddleware middleware = Build(o => { }, out InMemoryBanStore bans, max => 0);
            await bans.BanAsync("198.51.100.9", "manual", BanCategory.Manual, null, null, TimeSpan.FromHours(1), System.Threading.CancellationToken.None);
            DefaultHttpContext context = Request("/.env");
            await middleware.InvokeAsync(context);
            Assert.Equal(403, context.Response.StatusCode);
            Assert.Equal("application/json", context.Response.ContentType);
        }

        [Fact]
        public async Task ZipBombOneInZero_TurnsBombOff()
        {
            BotDefenseMiddleware middleware = Build(o => o.HoneypotPaths.ZipBombOneIn = 0, out InMemoryBanStore bans, max => 0);
            await middleware.InvokeAsync(Request("/.env"));
            DefaultHttpContext again = Request("/app/.env.local");
            await middleware.InvokeAsync(again);
            Assert.Equal(403, again.Response.StatusCode);
        }

        [Fact]
        public void Construction_PrebuildsBombWhenEnabled()
        {
            long size = 3L * 1024 * 1024 + 7;
            Assert.False(ZipBomb.IsCached(size));
            Build(o => o.HoneypotPaths.ZipBombExpandedBytes = size, out InMemoryBanStore bans);
            Assert.True(ZipBomb.IsCached(size));
        }

        [Fact]
        public void Construction_DoesNotBuildBombWhenOff()
        {
            long size = 2L * 1024 * 1024 + 11;
            Build(o => { o.HoneypotPaths.ZipBombOneIn = 0; o.HoneypotPaths.ZipBombExpandedBytes = size; }, out InMemoryBanStore bans);
            Assert.False(ZipBomb.IsCached(size));
        }

        [Fact]
        public void Validate_RejectsBadBombSizeOnlyWhenEnabled()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = 0;
            options.HoneypotPaths.ZipBombExpandedBytes = 0;
            options.Validate();
            options.HoneypotPaths.ZipBombOneIn = 3;
            Assert.Throws<InvalidOperationException>(() => options.Validate());
        }

        [Fact]
        public void Validate_RejectsNegativeOneIn()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = -1;
            Assert.Throws<InvalidOperationException>(() => options.Validate());
        }
    }
}
