// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO.Owin;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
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

namespace AnointedAutomation.SSO.Owin.Tests
{
    public partial class AnointedSessionStatusClientTests
    {
        private readonly AnointedSessionStatusCache _cache = new AnointedSessionStatusCache();
        private readonly MutableTimeProvider _clock = new MutableTimeProvider(new DateTimeOffset(2026, 10, 7, 12, 0, 0, TimeSpan.Zero));
        private readonly FakeHttpHandler _http;
        private int _exchanges;

        /// <summary>Wires the fake API.</summary>
        public AnointedSessionStatusClientTests()
        {
            _http = new FakeHttpHandler(Respond);
            StatusResponder = request => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"success\":true,\"Data\":{\"active\":true,\"Reason\":\"active\"}}");
            ExchangeResponder = () => FakeHttpHandler.Json(HttpStatusCode.OK, TokenBody("tok-" + _exchanges.ToString(CultureInfo.InvariantCulture), _clock.Now.AddHours(1)));
        }

        /// <summary>Answers machine-token requests.</summary>
        private Func<Task<HttpResponseMessage>> ExchangeResponder { get; set; }

        /// <summary>Answers session-status requests.</summary>
        private Func<HttpRequestMessage, Task<HttpResponseMessage>> StatusResponder { get; set; }

        [Fact]
        public async Task Active_SendsBearerAndQuery()
        {
            AnointedSessionCheck check = await Create().CheckAsync("user 1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Active, check.Outcome);
            Assert.Equal("active", check.Reason);
            Assert.False(check.ShouldEndSession);
            HttpRequestMessage status = _http.Requests[1];
            Assert.NotNull(status.RequestUri);
            Assert.Equal("https://api.test/api/session-status?userId=user%201&grant=true", status.RequestUri.AbsoluteUri);
            Assert.NotNull(status.Headers.Authorization);
            Assert.Equal("Bearer", status.Headers.Authorization.Scheme);
            Assert.Equal("tok-1", status.Headers.Authorization.Parameter);
        }

        [Fact]
        public async Task CallerCancellation_Throws()
        {
            using (CancellationTokenSource cancelled = new CancellationTokenSource())
            {
                cancelled.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().CheckAsync("u1", true, cancelled.Token));
            }
        }

        [Theory]
        [InlineData(null, "App")]
        [InlineData("", "App")]
        [InlineData("key", null)]
        [InlineData("key", " ")]
        public void Create_MissingRequired_Throws(string? apiKey, string? appName)
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions { ApiKey = apiKey, AppName = appName };
            Assert.Throws<InvalidOperationException>(() => AnointedSessionStatusClient.Create(options));
        }

        [Fact]
        public void Create_ValidOptions_ReturnsClient()
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions { ApiKey = "k", AppName = "a" };
            Assert.NotNull(AnointedSessionStatusClient.Create(options));
        }

        [Fact]
        public async Task EmptyUserId_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Create().CheckAsync(" ", true, CancellationToken.None));
        }

        [Fact]
        public void Options_HttpBaseAddress_Throws()
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions { ApiKey = "k", AppName = "a", BaseAddress = new Uri("http://api.test/") };
            Assert.Throws<InvalidOperationException>(() => options.Validate());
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
            HttpRequestMessage retried = _http.Requests[3];
            Assert.NotNull(retried.Headers.Authorization);
            Assert.Equal("tok-2", retried.Headers.Authorization.Parameter);
        }

        /// <summary>A client over the fake API.</summary>
        /// <param name="timeout">The per-request timeout.</param>
        /// <returns>The client.</returns>
        private AnointedSessionStatusClient Create(TimeSpan timeout)
        {
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions
            {
                ApiKey = "partner-key",
                AppName = "Test App",
                BaseAddress = new Uri("https://api.test/"),
                Timeout = timeout,
            };
            return new AnointedSessionStatusClient(new HttpClient(_http), options, _cache, _clock);
        }

        /// <summary>A client with the default 3 second timeout.</summary>
        /// <returns>The client.</returns>
        private AnointedSessionStatusClient Create()
        {
            return Create(TimeSpan.FromSeconds(3));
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

        /// <summary>A machine-token response body.</summary>
        /// <param name="token">The token.</param>
        /// <param name="expiresAt">Its expiry.</param>
        /// <returns>The JSON body.</returns>
        private static string TokenBody(string token, DateTimeOffset expiresAt)
        {
            return "{\"Data\":{\"token\":\"" + token + "\",\"expiresAt\":\"" + expiresAt.UtcDateTime.ToString("o", CultureInfo.InvariantCulture) + "\"},\"success\":true}";
        }
    }

    public partial class AnointedSessionStatusCookieEventsTests
    {
        [Fact]
        public async Task Active_Keeps()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Active("active"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(Revoked(run.Item1));
        }

        [Fact]
        public async Task Ended_RejectsAndSignsOut()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Ended("account_banned"), new Claim("sub", "u1"));
            Assert.Null(run.Item1.Identity);
            Assert.Equal(new[] { "u1|True" }, run.Item2.Calls.ToArray());
            Assert.Equal(new[] { CookieAuthenticationDefaults.AuthenticationType }, Revoked(run.Item1));
        }

        [Fact]
        public async Task NoSub_NotChecked()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Ended("account_gone"), new Claim("email", "a@b.c"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(run.Item2.Calls);
        }

        [Fact]
        public async Task Unknown_KeepsFailOpen()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Unknown("timeout"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(Revoked(run.Item1));
        }

        /// <summary>The authentication types revoked on the response, or none.</summary>
        /// <param name="context">The validation context.</param>
        /// <returns>The revoked types.</returns>
        private static string[] Revoked(CookieValidateIdentityContext context)
        {
            AuthenticationResponseRevoke revoke = context.OwinContext.Authentication.AuthenticationResponseRevoke;
            return revoke == null ? new string[0] : revoke.AuthenticationTypes;
        }

        /// <summary>Runs the hook against an identity with the given claims.</summary>
        /// <param name="answer">What the session status says.</param>
        /// <param name="claims">The cookie identity's claims.</param>
        /// <returns>The context and the stub.</returns>
        private static async Task<Tuple<CookieValidateIdentityContext, StubStatus>> RunAsync(AnointedSessionCheck answer, params Claim[] claims)
        {
            StubStatus status = new StubStatus(answer);
            OwinContext owin = new OwinContext();
            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationType);
            AuthenticationTicket ticket = new AuthenticationTicket(identity, new AuthenticationProperties());
            CookieValidateIdentityContext context = new CookieValidateIdentityContext(owin, ticket, new CookieAuthenticationOptions());
            await AnointedSessionStatusCookieEvents.ValidateIdentityAsync(context, status, true);
            return Tuple.Create(context, status);
        }
    }
}
