// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    [Collection("Sequential")]
    public sealed class InvalidEndpointTrackerTrustedCallerTests : IDisposable
    {
        private const string Ip = "198.51.100.20";
        private readonly TestClock _clock = new TestClock();

        public InvalidEndpointTrackerTrustedCallerTests()
        {
            Reset();
        }

        [Fact]
        public async Task CancelledRequest_RethrowsWithoutErrorLog()
        {
            using (System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource())
            {
                await cts.CancelAsync();
                IServiceProvider services = Services(context => throw new OperationCanceledException(context.RequestAborted));
                DefaultHttpContext context = NewContext("/missing", services);
                context.RequestAborted = cts.Token;
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Tracker(StatusCodes.Status404NotFound, () => { }).InvokeAsync(context));
                Assert.DoesNotContain(IPBlacklistMiddleware.GetLogs(), l => l.messageType == MessageType.Error);
                Assert.Equal(0, Tracker(StatusCodes.Status404NotFound, () => { }).GetAttemptCount(Ip));
            }
        }

        public void Dispose()
        {
            Reset();
        }

        [Fact]
        public async Task HookAndWarning_RunOncePerRequestAcrossMiddlewares()
        {
            IPBlacklist.AddBannedIP(Ip, "test ban", TimeSpan.FromHours(1));
            int calls = 0;
            int next = 0;
            IServiceProvider services = Services(context => { calls++; return Task.FromResult<string?>("partner-42"); });
            InvalidEndpointTrackerMiddleware tracker = Tracker(StatusCodes.Status404NotFound, () => next++);
            IPBlacklistMiddleware blacklist = new IPBlacklistMiddleware(context => tracker.InvokeAsync(context));
            await blacklist.InvokeAsync(NewContext("/missing", services));
            Assert.Equal(1, next);
            Assert.Equal(1, calls);
            Assert.Single(IPBlacklistMiddleware.GetLogs(), l => l.messageType == MessageType.Warning && l.Message != null && l.Message.Contains("partner-42"));
            Assert.Equal(0, tracker.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task NoHookRegistered_404sStillBan()
        {
            InvalidEndpointTrackerMiddleware middleware = Tracker(StatusCodes.Status404NotFound, () => { });
            for (int i = 0; i < 10; i++)
            {
                await middleware.InvokeAsync(NewContext("/missing/" + i, null));
            }
            Assert.True(IPBlacklist.IsIPBlocked(Ip));
        }

        [Fact]
        public async Task ThrowingHook_FailsClosedAndLogsError()
        {
            IServiceProvider services = Services(context => throw new InvalidOperationException("auth down"));
            InvalidEndpointTrackerMiddleware middleware = Tracker(StatusCodes.Status404NotFound, () => { });
            await middleware.InvokeAsync(NewContext("/missing", services));
            Assert.Equal(1, middleware.GetAttemptCount(Ip));
            Assert.Contains(IPBlacklistMiddleware.GetLogs(), l => l.messageType == MessageType.Error && l.ExceptionType != null && l.ExceptionType.Contains("InvalidOperationException"));
        }

        [Theory]
        [InlineData(StatusCodes.Status401Unauthorized)]
        [InlineData(StatusCodes.Status403Forbidden)]
        public async Task ThrowingHook_RefusedRequestFailsClosedAndLogsError(int status)
        {
            IServiceProvider services = Services(context => throw new InvalidOperationException("auth down"));
            InvalidEndpointTrackerMiddleware middleware = Tracker(status, () => { });
            await middleware.InvokeAsync(NewContext("/api/secure", services));
            Assert.Equal(1, middleware.GetAttemptCount(Ip));
            Assert.Contains(IPBlacklistMiddleware.GetLogs(), l => l.messageType == MessageType.Error && l.ExceptionType != null && l.ExceptionType.Contains("InvalidOperationException"));
        }

        [Fact]
        public async Task TrustedCaller_404sAreNotCounted()
        {
            IServiceProvider services = Services(context => Task.FromResult<string?>("partner-42"));
            InvalidEndpointTrackerMiddleware middleware = Tracker(StatusCodes.Status404NotFound, () => { });
            for (int i = 0; i < 30; i++)
            {
                await middleware.InvokeAsync(NewContext("/missing/" + i, services));
            }
            await middleware.InvokeAsync(NewContext("/app/.env", services));
            Assert.False(IPBlacklist.IsIPBlocked(Ip));
            Assert.Equal(0, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task TrustedCaller_ExistingTrackerBanNotEnforced_WithWarning()
        {
            IPBlacklist.AddBannedIP(Ip, "test ban", TimeSpan.FromHours(1));
            IServiceProvider services = Services(context => Task.FromResult<string?>("partner-42"));
            int next = 0;
            DefaultHttpContext context = NewContext("/api/products", services);
            await Tracker(StatusCodes.Status200OK, () => next++).InvokeAsync(context);
            Assert.Equal(1, next);
            Assert.Equal(200, context.Response.StatusCode);
            Assert.Contains(IPBlacklistMiddleware.GetLogs(), l => l.messageType == MessageType.Warning && l.Message != null && l.Message.Contains("partner-42") && l.Message.Contains(AddressLog.ForLog(Ip)));
        }

        [Fact]
        public async Task TrustedCaller_IPBlacklistMiddlewareDoesNotEnforceBan()
        {
            IPBlacklist.AddBannedIP(Ip, "test ban", TimeSpan.FromHours(1));
            int next = 0;
            IPBlacklistMiddleware middleware = new IPBlacklistMiddleware(context => { next++; return Task.CompletedTask; });
            DefaultHttpContext trusted = NewContext("/api/products", Services(context => Task.FromResult<string?>("partner-42")));
            await middleware.InvokeAsync(trusted);
            Assert.Equal(1, next);
            DefaultHttpContext untrusted = NewContext("/api/products", Services(context => Task.FromResult<string?>(null)));
            await middleware.InvokeAsync(untrusted);
            Assert.Equal(1, next);
            Assert.Equal(403, untrusted.Response.StatusCode);
        }

        [Theory]
        [InlineData(StatusCodes.Status401Unauthorized)]
        [InlineData(StatusCodes.Status403Forbidden)]
        public async Task TrustedCaller_RefusedRequestsAreNotCountedOrBanned(int status)
        {
            IServiceProvider services = Services(context => Task.FromResult<string?>("partner-42"));
            InvalidEndpointTrackerMiddleware middleware = Tracker(status, () => { });
            for (int i = 0; i < 30; i++)
            {
                await middleware.InvokeAsync(NewContext("/api/secure/" + i, services));
            }
            Assert.False(IPBlacklist.IsIPBlocked(Ip));
            Assert.Equal(0, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task UntrustedCaller_404sStillCount()
        {
            IServiceProvider services = Services(context => Task.FromResult<string?>(null));
            InvalidEndpointTrackerMiddleware middleware = Tracker(StatusCodes.Status404NotFound, () => { });
            for (int i = 0; i < 10; i++)
            {
                await middleware.InvokeAsync(NewContext("/missing/" + i, services));
            }
            Assert.True(IPBlacklist.IsIPBlocked(Ip));
        }

        [Fact]
        public async Task UntrustedCaller_ExistingTrackerBanEnforced()
        {
            IPBlacklist.AddBannedIP(Ip, "test ban", TimeSpan.FromHours(1));
            IServiceProvider services = Services(context => Task.FromResult<string?>(null));
            int next = 0;
            DefaultHttpContext context = NewContext("/api/products", services);
            await Tracker(StatusCodes.Status200OK, () => next++).InvokeAsync(context);
            Assert.Equal(0, next);
            Assert.Equal(403, context.Response.StatusCode);
        }

        [Theory]
        [InlineData(StatusCodes.Status401Unauthorized)]
        [InlineData(StatusCodes.Status403Forbidden)]
        public async Task UntrustedCaller_RefusedRequestsStillCountAndBan(int status)
        {
            IServiceProvider services = Services(context => Task.FromResult<string?>(null));
            InvalidEndpointTrackerMiddleware middleware = Tracker(status, () => { });
            await middleware.InvokeAsync(NewContext("/api/secure/first", services));
            Assert.Equal(1, middleware.GetAttemptCount(Ip));
            for (int i = 0; i < 10; i++)
            {
                await middleware.InvokeAsync(NewContext("/api/secure/" + i, services));
            }
            Assert.True(IPBlacklist.IsIPBlocked(Ip));
        }

        [Fact]
        public async Task UntrustedResult_IsCachedToo()
        {
            int calls = 0;
            IServiceProvider services = Services(context => { calls++; return Task.FromResult<string?>(null); });
            DefaultHttpContext context = NewContext("/missing", services);
            Assert.Null(await TrustedCallerResolver.ResolveFromServicesAsync(context, Ip, "test"));
            Assert.Null(await TrustedCallerResolver.ResolveFromServicesAsync(context, Ip, "test"));
            Assert.Equal(1, calls);
        }

        private static DefaultHttpContext NewContext(string path, IServiceProvider? services)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.Connection.RemoteIpAddress = IPAddress.Parse(Ip);
            context.Request.Path = path;
            if (services != null)
            {
                context.RequestServices = services;
            }
            return context;
        }

        private void Reset()
        {
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
            IPBlacklist.Time = _clock;
        }

        private static IServiceProvider Services(Func<HttpContext, Task<string?>>? hook)
        {
            ServiceCollection services = new ServiceCollection();
            services.Configure<BotDefenseOptions>(o => o.TrustedCaller = hook);
            return services.BuildServiceProvider();
        }

        private InvalidEndpointTrackerMiddleware Tracker(int status, Action onNext)
        {
            InvalidEndpointTrackerOptions options = TrackerTestOptions.Create();
            options.TimeProvider = _clock;
            return new InvalidEndpointTrackerMiddleware(
                context => { onNext(); context.Response.StatusCode = status; return Task.CompletedTask; },
                options,
                _clock);
        }
    }
}
