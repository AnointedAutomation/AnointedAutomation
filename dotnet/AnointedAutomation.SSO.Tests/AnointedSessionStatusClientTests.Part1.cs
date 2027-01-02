// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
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

namespace AnointedAutomation.SSO.Tests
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
            Assert.NotNull(status.Headers.Authorization);
            Assert.Equal("https://api.test/api/session-status?userId=user%201&grant=true", status.RequestUri.AbsoluteUri);
            Assert.Equal("Bearer", status.Headers.Authorization.Scheme);
            Assert.Equal("tok-1", status.Headers.Authorization.Parameter);
        }

        [Theory]
        [InlineData(null, "App")]
        [InlineData("", "App")]
        [InlineData("key", null)]
        [InlineData("key", " ")]
        public void AddAnointedSessionStatus_MissingRequired_Throws(string? apiKey, string? appName)
        {
            ServiceCollection services = new ServiceCollection();
            Assert.Throws<InvalidOperationException>(() => services.AddAnointedSessionStatus(options =>
            {
                options.ApiKey = apiKey;
                options.AppName = appName;
            }));
        }

        [Fact]
        public async Task AddAnointedSessionStatus_ResolvesTypedClient()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddSingleton<TimeProvider>(_clock);
            services.AddAnointedSessionStatus(options =>
            {
                options.ApiKey = _partnerKey;
                options.AppName = "Test App";
                options.BaseAddress = new Uri("https://api.test/");
            }).ConfigurePrimaryHttpMessageHandler(() => _http);
            ServiceProvider provider = services.BuildServiceProvider();
            IAnointedSessionStatus status = provider.GetRequiredService<IAnointedSessionStatus>();
            Assert.IsType<AnointedSessionStatusClient>(status);
            AnointedSessionCheck check = await status.CheckAsync("u1", true, CancellationToken.None);
            Assert.Equal(AnointedSessionOutcome.Active, check.Outcome);
            await provider.GetRequiredService<IAnointedSessionStatus>().CheckAsync("u2", true, CancellationToken.None);
            Assert.Equal(1, _exchanges);
        }

        [Fact]
        public async Task CallerCancellation_Throws()
        {
            using (CancellationTokenSource cancelled = new CancellationTokenSource())
            {
                await cancelled.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().CheckAsync("u1", true, cancelled.Token));
            }
        }

        [Fact]
        public Task EmptyUserId_Throws()
        {
            return Assert.ThrowsAsync<ArgumentException>(() => Create().CheckAsync(" ", true, CancellationToken.None));
        }

        /// <summary>A client with the default 3 second timeout.</summary>
        /// <returns>The client.</returns>
        private AnointedSessionStatusClient Create()
        {
            return Create(TimeSpan.FromSeconds(3));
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
}

