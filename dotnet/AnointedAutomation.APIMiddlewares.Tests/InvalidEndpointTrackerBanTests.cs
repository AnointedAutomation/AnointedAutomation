// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    [Collection("Sequential")]
    public sealed class InvalidEndpointTrackerBanTests : IDisposable
    {
        private const string Ip = "198.51.100.10";
        private readonly TestClock _clock = new TestClock();

        public InvalidEndpointTrackerBanTests()
        {
            Reset();
        }

        [Fact]
        public async Task Anonymous401_StillCountsAndBansAtThreshold()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 9; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));

            await Hit(middleware, Ip, "/api/secret");

            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.Contains("repeated unauthorized attempts", IPBlacklist.GetBlockReason(Ip, _clock));
        }

        [Fact]
        public async Task AnonymousForbidden403_StillCounts()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status403Forbidden);
            await Hit(middleware, Ip, "/api/x");

            Assert.Equal(1, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public void BanExpiry_UsesTheClockPassedAtBanTime()
        {
            const string ip = "198.51.100.10";
            TestClock clockA = new TestClock();
            TestClock clockB = new TestClock();
            IPBlacklist.ClearBlacklist();

            IPBlacklist.AddBannedIP(ip, "manual", TimeSpan.FromMinutes(15), clockA);

            Assert.True(IPBlacklist.IsIPBlocked(ip, clockA));

            clockA.Advance(TimeSpan.FromMinutes(16));

            Assert.True(IPBlacklist.IsIPBlocked(ip, clockB));
            Assert.False(IPBlacklist.IsIPBlocked(ip, clockA));

            IPBlacklist.ClearBlacklist();
        }

        [Fact]
        public async Task BlockedIpRequest_Answers403ItselfAndDoesNotCount()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status200OK);
            IPBlacklist.AddBannedIP(Ip, "test");

            for (int i = 0; i < 25; i++)
            {
                DefaultHttpContext context = NewContext(Ip, "/api/x");
                await middleware.InvokeAsync(context);
                Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
            }
            IPBlacklist.Remove(Ip);

            Assert.Equal(0, middleware.GetAttemptCount(Ip));
            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
        }

        [Fact]
        public async Task BotDefenseBan_ExpiresAndNoLongerBlocks()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));

            _clock.Advance(TimeSpan.FromMinutes(16));

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            bool reached = false;
            InvalidEndpointTrackerMiddleware passing = new InvalidEndpointTrackerMiddleware(
                context =>
                {
                    reached = true;
                    return Task.CompletedTask;
                },
                TrackerTestOptions.Create());
            await Hit(passing, Ip, "/api/ok");
            Assert.True(reached);
        }

        [Fact]
        public async Task Credentialed401And403WithAuthCookie_DoNotCount()
        {
            foreach (int status in new[] { StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden })
            {
                InvalidEndpointTrackerMiddleware middleware = Build(status);
                for (int i = 0; i < 30; i++)
                {
                    await Hit(middleware, Ip, "/api/admin/emails/health", r => r.Headers.Cookie = TrackerTestOptions.CookieName + "=abc");
                }

                Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
                Assert.Equal(0, middleware.GetAttemptCount(Ip));
            }
        }

        [Fact]
        public async Task Credentialed401WithAuthorizationHeader_DoesNotCount()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 30; i++)
            {
                await Hit(middleware, Ip, "/api/admin/emails/health", r => r.Headers.Authorization = "Bearer token");
            }

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.Equal(0, middleware.GetAttemptCount(Ip));
        }

        public void Dispose()
        {
            Reset();
        }

        [Fact]
        public async Task EnvProbeBan_StaysPermanent()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status404NotFound);
            await Hit(middleware, Ip, "/app/.env");

            _clock.Advance(TimeSpan.FromDays(3650));

            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));
        }

        [Fact]
        public async Task FailuresOlderThanTheWindow_AreForgotten()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 9; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            _clock.Advance(TimeSpan.FromMinutes(11));
            await Hit(middleware, Ip, "/api/secret");

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.Equal(1, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task FirstOffense_BanDurationUnchanged()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));

            _clock.Advance(TimeSpan.FromMinutes(14));
            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));
            _clock.Advance(TimeSpan.FromMinutes(2));
            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
        }

        [Fact]
        public async Task Forbidden403ProducedByIpBlacklistMiddlewareDownstream_DoesNotCount()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(
                StatusCodes.Status403Forbidden,
                context => context.Items[IPBlacklistMiddleware.SelfProducedForbiddenKey] = true);

            for (int i = 0; i < 25; i++)
            {
                await Hit(middleware, Ip, "/api/x");
            }

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.Equal(0, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task OffenseHistory_IsForgottenAfterTwiceTheMaximumBan()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < 10; i++)
                {
                    await Hit(middleware, Ip, "/api/secret");
                }
                _clock.Advance(TimeSpan.FromHours(1));
            }
            _clock.Advance(TimeSpan.FromHours(5));

            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            _clock.Advance(TimeSpan.FromMinutes(16));

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock), "back to the first-offense length of 15 minutes");
        }

        [Fact]
        public void Options_RejectMissingValues()
        {
            RequestDelegate next = context => Task.CompletedTask;
            Action<InvalidEndpointTrackerOptions>[] breakers =
            {
                o => o.AttemptWindow = TimeSpan.Zero,
                o => o.MaxAttemptsPerWindow = 0,
                o => o.AuthCookieName = null,
                o => o.AuthCookieName = " ",
                o => o.BanDuration = TimeSpan.Zero,
                o => o.RepeatBanMultiplier = 0.5,
                o => o.RepeatBanMultiplier = double.NaN,
                o => o.MaxBanDuration = TimeSpan.FromMinutes(1)
            };

            foreach (Action<InvalidEndpointTrackerOptions> breaker in breakers)
            {
                InvalidEndpointTrackerOptions options = TrackerTestOptions.Create();
                breaker(options);
                Assert.Throws<InvalidOperationException>(() => new InvalidEndpointTrackerMiddleware(next, options));
            }
            Assert.Throws<InvalidOperationException>(() => new InvalidEndpointTrackerMiddleware(next, new InvalidEndpointTrackerOptions()));
            Assert.Throws<ArgumentNullException>(() => new InvalidEndpointTrackerMiddleware(next, NullArgument.Of<InvalidEndpointTrackerOptions>()));
        }

        [Fact]
        public async Task OtherCookieOrEmptyAuthCookie_StillCounts()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            await Hit(middleware, Ip, "/a", r => r.Headers.Cookie = "other=abc");
            await Hit(middleware, Ip, "/b", r => r.Headers.Cookie = TrackerTestOptions.CookieName + "=");

            Assert.Equal(2, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task RepeatOffender_GetsLongerBansCappedAtTheMaximum()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            TimeSpan[] expected =
            {
                TimeSpan.FromMinutes(15),
                TimeSpan.FromMinutes(30),
                TimeSpan.FromMinutes(60),
                TimeSpan.FromMinutes(120),
                TimeSpan.FromMinutes(120)
            };

            foreach (TimeSpan duration in expected)
            {
                for (int i = 0; i < 10; i++)
                {
                    await Hit(middleware, Ip, "/api/secret");
                }
                Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));
                _clock.Advance(duration - TimeSpan.FromSeconds(1));
                Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock), "still banned just before the end of " + duration);
                _clock.Advance(TimeSpan.FromSeconds(2));
                Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock), "ban of " + duration + " must have ended");
            }
        }

        [Fact]
        public async Task SlidingWindow_ExpiresAtTheBoundary()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 9; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
            }
            _clock.Advance(TimeSpan.FromMinutes(10));
            await Hit(middleware, Ip, "/api/secret");

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.Equal(1, middleware.GetAttemptCount(Ip));
        }

        [Fact]
        public async Task StaleIps_AreEvictedWithoutAGlobalClear()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 50; i++)
            {
                await Hit(middleware, "203.0.113." + (i + 1), "/api/x");
            }
            Assert.Equal(50, InvalidEndpointTrackerMiddleware.TrackedIpCount);

            _clock.Advance(TimeSpan.FromMinutes(11));
            await Hit(middleware, "198.51.100.200", "/api/x");

            Assert.Equal(1, InvalidEndpointTrackerMiddleware.TrackedIpCount);
        }

        [Fact]
        public async Task TenFailuresSpreadOverMoreThanTheWindow_NeverBan()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
                _clock.Advance(TimeSpan.FromMinutes(2));
            }

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.True(middleware.GetAttemptCount(Ip) < 10);
        }

        [Fact]
        public async Task TenRefusalsAcrossNineMinutes_BanOnce()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
                if (i < 9)
                {
                    _clock.Advance(TimeSpan.FromMinutes(1));
                }
            }

            Assert.True(IPBlacklist.IsIPBlocked(Ip, _clock));
        }

        [Fact]
        public async Task TenRefusalsAcrossTwentySevenMinutes_NeverBan()
        {
            InvalidEndpointTrackerMiddleware middleware = Build(StatusCodes.Status401Unauthorized);
            for (int i = 0; i < 10; i++)
            {
                await Hit(middleware, Ip, "/api/secret");
                _clock.Advance(TimeSpan.FromMinutes(3));
            }

            Assert.False(IPBlacklist.IsIPBlocked(Ip, _clock));
            Assert.True(middleware.GetAttemptCount(Ip) < 10);
        }

        [Fact]
        public async Task TwoTrackers_WithDifferentClocks_UseTheirOwnClocks()
        {
            TestClock clockA = new TestClock();
            TestClock clockB = new TestClock();
            IPBlacklist.ClearBlacklist();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();

            InvalidEndpointTrackerOptions optionsA = TrackerTestOptions.Create();
            optionsA.TimeProvider = clockA;
            InvalidEndpointTrackerMiddleware trackerA = new InvalidEndpointTrackerMiddleware(
                context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                },
                optionsA);

            InvalidEndpointTrackerOptions optionsB = TrackerTestOptions.Create();
            optionsB.TimeProvider = clockB;
            InvalidEndpointTrackerMiddleware trackerB = new InvalidEndpointTrackerMiddleware(
                context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                },
                optionsB);

            await trackerA.InvokeAsync(NewContext(Ip, "/api/secret"));
            Assert.Equal(1, trackerA.GetAttemptCount(Ip));

            clockA.Advance(TimeSpan.FromMinutes(11));

            Assert.Equal(1, trackerB.GetAttemptCount(Ip));
            Assert.Equal(0, trackerA.GetAttemptCount(Ip));

            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
            IPBlacklist.ClearBlacklist();
        }

        private InvalidEndpointTrackerMiddleware Build(int status, Action<HttpContext>? extra = null)
        {
            InvalidEndpointTrackerOptions options = TrackerTestOptions.Create();
            options.TimeProvider = _clock;
            return new InvalidEndpointTrackerMiddleware(
                context =>
                {
                    context.Response.StatusCode = status;
                    if (extra != null)
                    {
                        extra(context);
                    }
                    return Task.CompletedTask;
                },
                options);
        }

        private static async Task Hit(InvalidEndpointTrackerMiddleware middleware, string ip, string path, Action<HttpRequest>? configure = null)
        {
            await middleware.InvokeAsync(NewContext(ip, path, configure));
        }

        private static DefaultHttpContext NewContext(string ip, string path, Action<HttpRequest>? configure = null)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
            context.Request.Path = path;
            if (configure != null)
            {
                configure(context.Request);
            }
            return context;
        }

        private static void Reset()
        {
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
            InvalidEndpointTrackerMiddleware.ClearFailedAttempts();
        }
    }
}
