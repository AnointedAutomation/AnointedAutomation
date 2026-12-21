// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddlewares.Tests.Security;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.BotDefense
{
    [Collection("Sequential")]
    public class TrustedCallerTests
    {
        private const string Ip = "198.51.100.7";
        private readonly DateTimeOffset _now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        private readonly SecurityTestLogs.Window _logs = new SecurityTestLogs.Window();

        [Fact]
        public async Task BlankId_IsUntrusted()
        {
            InMemoryBanStore store = NewStore();
            DefaultHttpContext http = Request("/.env");
            await Build(HoneypotOn(context => Task.FromResult<string?>("  ")), store, () => { }).InvokeAsync(http);
            Assert.Equal(403, http.Response.StatusCode);
            Assert.NotNull(await store.GetBanAsync(Ip, CancellationToken.None));
        }

        [Fact]
        public async Task HookIsNotCalledForOrdinaryRequests()
        {
            int calls = 0;
            int next = 0;
            BotDefenseOptions options = HoneypotOn(context => { calls++; return Task.FromResult<string?>("partner-42"); });
            await Build(options, NewStore(), () => next++).InvokeAsync(Request("/api/products"));
            Assert.Equal(1, next);
            Assert.Equal(0, calls);
        }

        [Fact]
        public async Task NoHook_HoneypotStillBans()
        {
            InMemoryBanStore store = NewStore();
            DefaultHttpContext http = Request("/.env");
            await Build(HoneypotOn(null), store, () => { }).InvokeAsync(http);
            Assert.Equal(403, http.Response.StatusCode);
            Assert.NotNull(await store.GetBanAsync(Ip, CancellationToken.None));
        }

        [Fact]
        public async Task ThrowingHook_IsLoggedAndFailsClosed()
        {
            InMemoryBanStore store = NewStore();
            DefaultHttpContext http = Request("/.env");
            await Build(HoneypotOn(context => throw new InvalidOperationException("auth down")), store, () => { }).InvokeAsync(http);
            Assert.Equal(403, http.Response.StatusCode);
            Assert.NotNull(await store.GetBanAsync(Ip, CancellationToken.None));
            List<LogMessage> logs = _logs.Get();
            Assert.Contains(logs, l => l.messageType == MessageType.Error && l.Message != null && l.Message.Contains("untrusted") && l.ExceptionType != null && l.ExceptionType.Contains("InvalidOperationException"));
        }

        [Fact]
        public async Task TrustedCaller_ExistingBan_NotEnforcedAndNoZipBomb()
        {
            InMemoryBanStore store = NewStore();
            await BanSecrets(store);
            int next = 0;
            DefaultHttpContext http = Request("/api/products");
            await Build(HoneypotOn(context => Task.FromResult<string?>("partner-42")), store, () => next++).InvokeAsync(http);
            Assert.Equal(1, next);
            Assert.Equal(200, http.Response.StatusCode);
            Assert.NotEqual("application/zip", http.Response.ContentType);
            LogMessage log = _logs.Get().Single();
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Contains("partner-42", log.Message);
            Assert.DoesNotContain(Ip, log.Message);
            Assert.Contains(AddressLog.ForLog(Ip), log.Message);
            Assert.Contains("NOT enforced", log.Message);
        }

        [Fact]
        public async Task TrustedCaller_HoneypotHit_Answers404WithoutBan()
        {
            InMemoryBanStore store = NewStore();
            int next = 0;
            DefaultHttpContext http = Request("/.env");
            await Build(HoneypotOn(context => Task.FromResult<string?>("partner-42")), store, () => next++).InvokeAsync(http);
            Assert.Equal(404, http.Response.StatusCode);
            Assert.Equal(0, next);
            Assert.Null(await store.GetBanAsync(Ip, CancellationToken.None));
            LogMessage log = _logs.Get().Single();
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Contains("partner-42", log.Message);
            Assert.DoesNotContain(Ip, log.Message);
            Assert.Contains(AddressLog.ForLog(Ip), log.Message);
        }

        [Fact]
        public void TrustedCaller_IsOffByDefault()
        {
            Assert.Null(new BotDefenseOptions().TrustedCaller);
        }

        [Fact]
        public async Task UntrustedCaller_ExistingBan_StillEnforced()
        {
            InMemoryBanStore store = NewStore();
            await BanSecrets(store);
            int next = 0;
            DefaultHttpContext http = Request("/api/products");
            await Build(HoneypotOn(context => Task.FromResult<string?>(null)), store, () => next++).InvokeAsync(http);
            Assert.Equal(0, next);
            Assert.Equal("application/zip", http.Response.ContentType);
        }

        private static Task BanSecrets(InMemoryBanStore store)
        {
            return store.BanAsync(Ip, "honeypot path /.env", BanCategory.SecretsHoneypot, "/.env", null, TimeSpan.FromHours(24), CancellationToken.None);
        }

        private BotDefenseMiddleware Build(BotDefenseOptions options, IBanStore bans, Action onNext)
        {
            // Die always rolls 0, so a Secrets ban would always serve the zip bomb to an untrusted caller.
            return new BotDefenseMiddleware(
                context => { onNext(); return Task.CompletedTask; },
                Options.Create(options),
                bans,
                new NoCrawlers(),
                new FixedWindowRateLimiter(() => _now),
                max => 0);
        }

        private static BotDefenseOptions HoneypotOn(Func<HttpContext, Task<string?>>? hook)
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true, TrustedCaller = hook };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombOneIn = 1;
            options.HoneypotPaths.ZipBombExpandedBytes = 4L * 1024 * 1024;
            return options;
        }

        private InMemoryBanStore NewStore()
        {
            return new InMemoryBanStore(() => _now);
        }

        private static DefaultHttpContext Request(string path)
        {
            DefaultHttpContext http = new DefaultHttpContext();
            http.Connection.RemoteIpAddress = IPAddress.Parse(Ip);
            http.Request.Path = path;
            http.Request.Method = "GET";
            return http;
        }
        private sealed class NoCrawlers : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }
        }
    }
}
