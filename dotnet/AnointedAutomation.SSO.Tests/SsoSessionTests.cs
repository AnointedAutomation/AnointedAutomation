// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin.Tests
#else
namespace AnointedAutomation.SSO.Tests
#endif
{
    public partial class AnointedSessionStatusClientTests
    {

        private const string StatusPath = "/api/session-status";

        private const string TokenPath = "/api/auth/machine-token";

        private readonly string _partnerKey = Guid.NewGuid().ToString("N");

        [Fact]
        public async Task Answers_CachedFiveMinutesPerUserAndGrant()
        {
            AnointedSessionStatusClient client = Create();
            await client.CheckAsync("u1", true, CancellationToken.None);
            await client.CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(1, _http.Count(StatusPath));
            await client.CheckAsync("u1", false, CancellationToken.None);
            Assert.Equal(2, _http.Count(StatusPath));
            _clock.Advance(TimeSpan.FromMinutes(4));
            await client.CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(2, _http.Count(StatusPath));
            _clock.Advance(TimeSpan.FromMinutes(1).Add(TimeSpan.FromSeconds(1)));
            await client.CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(3, _http.Count(StatusPath));
        }

        [Fact]
        public async Task EndedAnswer_IsCached()
        {
            StatusResponder = request => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":false,\"Reason\":\"account_banned\"}}");
            AnointedSessionStatusClient client = Create();
            await client.CheckAsync("u1", true, CancellationToken.None);
            AnointedSessionCheck second = await client.CheckAsync("u1", true, CancellationToken.None);
            Assert.True(second.ShouldEndSession);
            Assert.Equal(1, _http.Count(StatusPath));
        }

        [Theory]
        [InlineData("account_gone")]
        [InlineData("account_banned")]
        [InlineData("signin_off")]
        [InlineData("app_disconnected")]
        public async Task Ended_WithReason(string reason)
        {
            StatusResponder = request => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":false,\"Reason\":\"" + reason + "\"}}");
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Ended, check.Outcome);
            Assert.Equal(reason, check.Reason);
            Assert.True(check.ShouldEndSession);
        }

        [Fact]
        public async Task Exchange_SendsApiKeyAndName()
        {
            await Create().CheckAsync("u1", false, CancellationToken.None);
            Assert.Equal(HttpMethod.Post, _http.Requests[0].Method);
            string? exchangeBody = _http.Bodies[0];
            Assert.NotNull(exchangeBody);
            using (JsonDocument body = JsonDocument.Parse(exchangeBody))
            {
                Assert.Equal(_partnerKey, body.RootElement.GetProperty("apiKey").GetString());
                Assert.Equal(AaDuplicateLiteral1, body.RootElement.GetProperty("name").GetString());
            }
            Uri? statusUri = _http.Requests[1].RequestUri;
            Assert.NotNull(statusUri);
            Assert.EndsWith("grant=false", statusUri.Query, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError, "{}")]
        [InlineData(HttpStatusCode.Forbidden, "{}")]
        [InlineData(HttpStatusCode.NotFound, "{}")]
        [InlineData(HttpStatusCode.OK, "not json")]
        [InlineData(HttpStatusCode.OK, "[]")]
        [InlineData(HttpStatusCode.OK, "{\"success\":true}")]
        [InlineData(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"Reason\":\"x\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":\"false\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"success\":false,\"Data\":{\"active\":false}}")]
        public async Task FailOpen_BadStatusOrBody_Unknown(HttpStatusCode status, string body)
        {
            StatusResponder = request => FakeHttpHandler.Json(status, body);
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
            Assert.False(check.ShouldEndSession);
            Assert.NotNull(check.Error);
            Assert.Null(check.Reason);
        }

        [Fact]
        public async Task FailOpen_Failures_WarnOncePerWindowWithSuppressedCount()
        {
            StatusResponder = request => Task.FromException<HttpResponseMessage>(new HttpRequestException("down"));
            LogStoreCapture logger = LogStoreCapture.Start();
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions
            {
                ApiKey = Guid.NewGuid().ToString("N"),
                AppName = AaDuplicateLiteral1,
                BaseAddress = new Uri("https://api.test/"),
                Timeout = TimeSpan.FromSeconds(3),
            };
            AnointedSessionStatusClient client = new AnointedSessionStatusClient(new HttpClient(_http), options, _cache, _clock);

            await client.CheckAsync("u1", true, CancellationToken.None);
            await client.CheckAsync("u2", true, CancellationToken.None);
            await client.CheckAsync("u3", true, CancellationToken.None);
            _clock.Advance(AnointedSessionStatusCache.FailureLogWindow);
            await client.CheckAsync("u4", true, CancellationToken.None);

            IReadOnlyList<LogMessage> warnings = logger.OfLevel(MessageType.Warning);
            Assert.Equal(2, warnings.Count);
            Assert.Contains("0 similar failure(s)", warnings[0].Message);
            Assert.Contains("2 similar failure(s)", warnings[1].Message);
            Assert.Equal(2, logger.OfLevel(MessageType.Debug).Count);
        }

        [Fact]
        public async Task FailOpen_NetworkError_Unknown()
        {
            StatusResponder = request => Task.FromException<HttpResponseMessage>(new HttpRequestException("down"));
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
        }

        [Fact]
        public async Task FailOpen_Timeout_Unknown()
        {
            StatusResponder = request => new TaskCompletionSource<HttpResponseMessage>().Task;
            AnointedSessionCheck check = await Create(TimeSpan.FromMilliseconds(150)).CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError, "{}")]
        [InlineData(HttpStatusCode.Unauthorized, "{}")]
        [InlineData(HttpStatusCode.OK, "nope")]
        [InlineData(HttpStatusCode.OK, "{\"Data\":{\"expiresAt\":\"2026-10-07T13:00:00Z\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"Data\":{\"token\":\"t\"}}")]
        [InlineData(HttpStatusCode.OK, "{\"Data\":{\"token\":\"t\",\"expiresAt\":\"soon\"}}")]
        public async Task FailOpen_TokenExchangeFails_Unknown(HttpStatusCode status, string body)
        {
            ExchangeResponder = () => FakeHttpHandler.Json(status, body);
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
            Assert.Equal(0, _http.Count(StatusPath));
        }

        [Fact]
        public async Task FailOpen_TokenExchangeNetworkError_Unknown()
        {
            ExchangeResponder = () => Task.FromException<HttpResponseMessage>(new HttpRequestException("down"));
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
        }

        [Fact]
        public async Task Failures_AreNotCached()
        {
            int statusCalls = 0;
            StatusResponder = request =>
            {
                statusCalls++;
                if (statusCalls == 1)
                {
                    return FakeHttpHandler.Json(HttpStatusCode.ServiceUnavailable, "{}");
                }
                return FakeHttpHandler.Json(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":true,\"Reason\":\"active\"}}");
            };
            AnointedSessionStatusClient client = Create();
            AnointedSessionCheck first = await client.CheckAsync("u1", true, CancellationToken.None);
            AnointedSessionCheck second = await client.CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, first.Outcome);
            Assert.Equal(AnointedSessionOutcome.Active, second.Outcome);
            Assert.Equal(2, _http.Count(StatusPath));
        }

        [Fact]
        public async Task MachineToken_IsCachedAcrossUsers()
        {
            AnointedSessionStatusClient client = Create();
            await client.CheckAsync("u1", true, CancellationToken.None);
            await client.CheckAsync("u2", true, CancellationToken.None);
            await Create().CheckAsync("u3", true, CancellationToken.None);
            Assert.Equal(1, _exchanges);
            Assert.Equal(3, _http.Count(StatusPath));
        }

        [Fact]
        public async Task MachineToken_ReExchangedNearExpiry()
        {
            AnointedSessionStatusClient client = Create();
            await client.CheckAsync("u1", true, CancellationToken.None);
            _clock.Advance(TimeSpan.FromMinutes(59).Add(TimeSpan.FromSeconds(1)));
            await client.CheckAsync("u2", true, CancellationToken.None);
            Assert.Equal(2, _exchanges);
        }

        [Fact]
        public void Options_HttpBaseAddress_Throws()
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions { ApiKey = _partnerKey, AppName = "a", BaseAddress = new Uri("http://api.test/") };
            Assert.Throws<InvalidOperationException>(() => options.Validate());
        }

        [Fact]
        public async Task Parses_CaseInsensitively()
        {
            StatusResponder = request => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"SUCCESS\":true,\"data\":{\"Active\":false,\"reason\":\"signin_off\"}}");
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Ended, check.Outcome);
            Assert.Equal("signin_off", check.Reason);
        }
        [Fact]
        public async Task Unauthorized_ReExchangesOnce_ThenSucceeds()
        {
            int statusCalls = 0;
            StatusResponder = request =>
            {
                statusCalls++;
                if (statusCalls == 1)
                {
                    return FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{}");
                }
                return FakeHttpHandler.Json(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":false,\"Reason\":\"app_disconnected\"}}");
            };
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Ended, check.Outcome);
            Assert.Equal(2, _exchanges);
            Assert.Equal(2, _http.Count(StatusPath));
            System.Net.Http.Headers.AuthenticationHeaderValue? retryAuth = _http.Requests[3].Headers.Authorization;
            Assert.NotNull(retryAuth);
            Assert.Equal("tok-2", retryAuth.Parameter);
        }

        [Fact]
        public async Task Unauthorized_Twice_Unknown_NoThirdTry()
        {
            StatusResponder = request => FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{}");
            AnointedSessionCheck check = await Create().CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Unknown, check.Outcome);
            Assert.Equal(2, _exchanges);
            Assert.Equal(2, _http.Count(StatusPath));
        }

        /// <summary>A client over the fake API.</summary>
        /// <param name="timeout">The per-request timeout.</param>
        /// <returns>The client.</returns>
        private AnointedSessionStatusClient Create(TimeSpan timeout)
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions
            {
                ApiKey = _partnerKey,
                AppName = AaDuplicateLiteral1,
                BaseAddress = new Uri("https://api.test/"),
                Timeout = timeout,
            };
            return new AnointedSessionStatusClient(new HttpClient(_http), options, _cache, _clock);
        }

        /// <summary>Routes a fake request.</summary>
        /// <param name="request">The request.</param>
        /// <param name="body">The request body.</param>
        /// <returns>The response.</returns>
        private Task<HttpResponseMessage> Respond(HttpRequestMessage request, string? body)
        {
            Assert.NotNull(request.RequestUri);
            if (request.RequestUri.AbsolutePath.EndsWith(TokenPath, StringComparison.Ordinal))
            {
                _exchanges++;
                return ExchangeResponder();
            }
            return StatusResponder(request);
        }
    }

    public partial class AnointedSessionStatusCookieEventsTests
    {
        /// <summary>A session status stub that returns one fixed answer.</summary>
        private sealed class StubStatus : IAnointedSessionStatus
        {
            private readonly AnointedSessionCheck _answer;

            /// <summary>Creates the stub.</summary>
            /// <param name="answer">The answer to give.</param>
            public StubStatus(AnointedSessionCheck answer)
            {
                _answer = answer;
            }

            /// <summary>Every (userId, grant) asked.</summary>
            public List<string> Calls { get; } = new List<string>();

            /// <summary>Records the call and answers.</summary>
            /// <param name="userId">The user id.</param>
            /// <param name="grant">The grant flag.</param>
            /// <param name="cancellationToken">Unused.</param>
            /// <returns>The fixed answer.</returns>
            public Task<AnointedSessionCheck> CheckAsync(string userId, bool grant, CancellationToken cancellationToken)
            {
                Calls.Add(userId + "|" + grant.ToString(CultureInfo.InvariantCulture));
                return Task.FromResult(_answer);
            }
        }
    }
}
