// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Firecrawl.Tests
{
    /// <summary>Tests for <see cref="FirecrawlClient"/>.</summary>
    public sealed class FirecrawlClientTests
    {

        private const string AaDuplicateLiteral1 = "fc-test";
        private const string AaDuplicateLiteral2 = "https://example.org/p";
        /// <summary>The shorter constructor keeps default values and the JSON constructor reads all fields.</summary>
        [Fact]
        public void BasicVariantMatchesFullConstructorAndReadsOptionalFields()
        {
            FirecrawlVariant basic = new FirecrawlVariant("id", "sku");
            Assert.Equal(new FirecrawlVariant("id", "sku", null, null, null, null, null, null), basic);
            FirecrawlVariant full = basic with { Title = "XL", Gtin = "01234" };
            string json = JsonSerializer.Serialize(full, JsonSerializerOptions.Web);
            Assert.Equal(full, JsonSerializer.Deserialize<FirecrawlVariant>(json, JsonSerializerOptions.Web));
        }

        /// <summary>Caller cancellation propagates and is not wrapped.</summary>
        [Fact]
        public async Task CallerCancellation_Propagates()
        {
            using HttpClient http = new HttpClient(new StubHandler((_, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(Json(HttpStatusCode.OK, "{\"success\":true,\"data\":{\"remainingCredits\":1}}"));
            }));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);
            using CancellationTokenSource cts = new CancellationTokenSource();
            await cts.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetCreditUsageAsync(cts.Token));
        }

        /// <summary>A balance response without remaining credits is a permanent failure.</summary>
        [Fact]
        public async Task GetCreditUsage_MissingRemainingCredits_ThrowsPermanent()
        {
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, "{\"success\":true,\"data\":{}}"))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>The balance response maps to the typed record.</summary>
        [Fact]
        public async Task GetCreditUsage_ReturnsBalance()
        {
            const string response = "{\"success\":true,\"data\":{\"remainingCredits\":420,\"planCredits\":1000,\"billingPeriodStart\":\"2026-12-01T00:00:00Z\",\"billingPeriodEnd\":\"2027-01-01T00:00:00Z\"}}";
            StubHandler handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, response)));
            using HttpClient http = new HttpClient(handler);
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlCreditUsage usage = await client.GetCreditUsageAsync();

            Assert.Equal(420, usage.remainingCredits);
            Assert.Equal(1000, usage.planCredits);
            Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), usage.billingPeriodStart);
            Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), usage.billingPeriodEnd);
            Assert.Equal(HttpMethod.Get, handler.Method);
            Assert.Equal("https://api.firecrawl.dev/v2/team/credit-usage", handler.RequestUri);
            Assert.Equal("Bearer fc-test", handler.Authorization);
        }

        /// <summary>HTTP statuses map to the documented failure classes and Retry-After delta.</summary>
        /// <param name="status">The response status.</param>
        /// <param name="expected">The expected failure class.</param>
        [Theory]
        [InlineData(HttpStatusCode.PaymentRequired, FirecrawlFailure.PaymentRequired)]
        [InlineData(HttpStatusCode.TooManyRequests, FirecrawlFailure.RateLimited)]
        [InlineData(HttpStatusCode.Forbidden, FirecrawlFailure.Permanent)]
        [InlineData(HttpStatusCode.ServiceUnavailable, FirecrawlFailure.Transient)]
        public async Task MapsStatus(HttpStatusCode status, FirecrawlFailure expected)
        {
            HttpResponseMessage response = new HttpResponseMessage(status);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(5));
            using HttpClient http = new HttpClient(new StubHandler((_, _) => Task.FromResult(response)));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(expected, error.kind);
            Assert.Equal(TimeSpan.FromSeconds(5), error.retryAfter);
        }

        /// <summary>Missing metadata credits are a permanent failure, not a default count.</summary>
        [Fact]
        public async Task MissingCreditsUsed_ThrowsPermanent()
        {
            const string response = "{\"success\":true,\"data\":{\"product\":{\"title\":\"Widget\",\"variants\":[]}}}";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, response))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.ScrapeProductAsync(AaDuplicateLiteral2));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>A missing product object is a permanent failure.</summary>
        [Fact]
        public async Task MissingProduct_ThrowsPermanent()
        {
            const string response = "{\"success\":true,\"data\":{\"metadata\":{\"creditsUsed\":1}}}";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, response))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.ScrapeProductAsync(AaDuplicateLiteral2));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>Missing variants are a permanent failure, not an empty list.</summary>
        [Fact]
        public async Task MissingVariants_ThrowsPermanent()
        {
            const string response = "{\"success\":true,\"data\":{\"metadata\":{\"creditsUsed\":1},\"product\":{\"title\":\"Widget\"}}}";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, response))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.ScrapeProductAsync(AaDuplicateLiteral2));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>Keep the exception for callers without writing handler-provided secrets to the log.</summary>
        [Fact]
        public async Task NetworkFailure_EmitsSafeWarning()
        {
            const string secret = "sensitive-handler-detail";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromException<HttpResponseMessage>(new HttpRequestException(secret))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);
            LogMessage? warning = null;
            void Capture(object sender, LogMessageEventArgs args) => warning = args.Log;

            LogMessage.LogAdded += Capture;
            try
            {
                warning = null;
                FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
                Assert.Equal(secret, Assert.IsType<HttpRequestException>(error.InnerException).Message);
                Assert.NotNull(warning);
                Assert.Equal(MessageType.Warning, warning.messageType);
                Assert.Contains(FirecrawlClient.CreditUsageEndpoint, warning.Message);
                Assert.Contains("Transient", warning.Message);
                Assert.DoesNotContain(secret, warning.Message);
                Assert.DoesNotContain(AaDuplicateLiteral1, warning.Message);
            }
            finally
            {
                LogMessage.LogAdded -= Capture;
            }
        }

        /// <summary>A network error is transient and keeps the HTTP exception.</summary>
        [Fact]
        public async Task NetworkFailure_IsTransientWithInnerException()
        {
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromException<HttpResponseMessage>(new HttpRequestException("network"))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.Transient, error.kind);
            Assert.IsType<HttpRequestException>(error.InnerException);
        }

        /// <summary>A non-object JSON root is a permanent failure, not a raw exception.</summary>
        [Fact]
        public async Task NonObjectRoot_ThrowsPermanent()
        {
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, "[1,2,3]"))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>A Retry-After date becomes a positive delay.</summary>
        [Fact]
        public async Task RetryAfterDate_ReturnsDelay()
        {
            DateTimeOffset when = DateTimeOffset.UtcNow.AddSeconds(30);
            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(when);
            using HttpClient http = new HttpClient(new StubHandler((_, _) => Task.FromResult(response)));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.RateLimited, error.kind);
            Assert.True(error.retryAfter.HasValue);
            Assert.InRange(error.retryAfter.Value, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30));
        }

        /// <summary>A Retry-After date already in the past clamps to a zero delay.</summary>
        [Fact]
        public async Task RetryAfterPastDate_ReturnsZeroDelay()
        {
            DateTimeOffset when = DateTimeOffset.UtcNow.AddSeconds(-30);
            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(when);
            using HttpClient http = new HttpClient(new StubHandler((_, _) => Task.FromResult(response)));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.RateLimited, error.kind);
            Assert.True(error.retryAfter.HasValue);
            Assert.Equal(TimeSpan.Zero, error.retryAfter.Value);
        }

        /// <summary>Non-public, non-HTTPS and user-info URLs are rejected before sending.</summary>
        /// <param name="url">The rejected URL.</param>
        [Theory]
        [InlineData("http://example.org/p")]
        [InlineData("https://localhost/p")]
        [InlineData("https://user:pass@example.org/p")]
        [InlineData("not a url")]
        public async Task ScrapeProduct_InvalidUrl_ThrowsArgumentException(string url)
        {
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                throw new InvalidOperationException("The URL was not rejected.")));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            await Assert.ThrowsAsync<ArgumentException>(() => client.ScrapeProductAsync(url));
        }

        /// <summary>The product response maps to the typed record and sends the product format.</summary>
        [Fact]
        public async Task ScrapeProduct_ReturnsProduct()
        {
            const string response = "{\"success\":true,\"data\":{\"metadata\":{\"creditsUsed\":12},\"product\":{\"title\":\"Widget\",\"variants\":[{\"id\":\"v1\",\"sku\":\"SKU-1\",\"price\":{\"amount\":19.99,\"currency\":\"usd\"},\"sale\":{\"originalPrice\":{\"amount\":24.99,\"currency\":\"usd\"}},\"availability\":{\"inStock\":true}}]}}}";
            StubHandler handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, response)));
            using HttpClient http = new HttpClient(handler);
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlProductResult result = await client.ScrapeProductAsync("https://example.org/p/1");

            Assert.Equal("Widget", result.Title);
            Assert.Equal(12, result.creditsUsed);
            Assert.Single(result.Variants);
            FirecrawlVariant variant = result.Variants[0];
            Assert.Equal("v1", variant.Id);
            Assert.Equal("SKU-1", variant.Sku);
            Assert.Equal(19.99m, variant.Price!.amount);
            Assert.Equal("usd", variant.Price.Currency);
            Assert.Equal(24.99m, variant.Sale!.OriginalPrice!.amount);
            Assert.True(variant.Availability!.inStock);
            Assert.Equal(HttpMethod.Post, handler.Method);
            Assert.Equal("https://api.firecrawl.dev/v2/scrape", handler.RequestUri);
            Assert.Equal("Bearer fc-test", handler.Authorization);
            Assert.Contains("\"url\":\"https://example.org/p/1\"", handler.Body, StringComparison.Ordinal);
            Assert.Contains("\"formats\":[\"product\"]", handler.Body, StringComparison.Ordinal);
        }

        /// <summary>A success=false response is a permanent failure.</summary>
        [Fact]
        public async Task ScrapeProduct_SuccessFalse_ThrowsPermanent()
        {
            const string response = "{\"success\":false,\"data\":{\"metadata\":{\"creditsUsed\":1},\"product\":{\"title\":\"Widget\",\"variants\":[]}}}";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, response))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.ScrapeProductAsync(AaDuplicateLiteral2));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>The per-request timeout is transient and keeps the cancellation exception.</summary>
        [Fact]
        public async Task Timeout_CancelsRequestAndIsTransient()
        {
            using HttpClient http = new HttpClient(new StubHandler(async (_, ct) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return new HttpResponseMessage(HttpStatusCode.OK);
            }));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1, TimeSpan.FromMilliseconds(25));

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.GetCreditUsageAsync());
            Assert.Equal(FirecrawlFailure.Transient, error.kind);
            Assert.IsAssignableFrom<OperationCanceledException>(error.InnerException);
        }

        /// <summary>A type mismatch in the body is a permanent failure that preserves the JsonException.</summary>
        [Fact]
        public async Task TypeMismatch_ThrowsPermanentWithInnerException()
        {
            const string response = "{\"success\":true,\"data\":{\"metadata\":{\"creditsUsed\":1},\"product\":{\"title\":\"Widget\",\"variants\":[{\"price\":{\"amount\":\"not a number\"}}]}}}";
            using HttpClient http = new HttpClient(new StubHandler((_, _) =>
                Task.FromResult(Json(HttpStatusCode.OK, response))));
            FirecrawlClient client = new FirecrawlClient(http, AaDuplicateLiteral1);

            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(() => client.ScrapeProductAsync(AaDuplicateLiteral2));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
            Assert.IsType<JsonException>(error.InnerException);
        }

        /// <summary>Creates a JSON response.</summary>
        /// <param name="status">The response status.</param>
        /// <param name="json">The JSON body.</param>
        /// <returns>The response.</returns>
        private static HttpResponseMessage Json(HttpStatusCode status, string json)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }

        /// <summary>Records the request and returns a synthetic response.</summary>
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

            /// <summary>Creates a stub handler.</summary>
            /// <param name="respond">The response factory.</param>
            public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
            {
                _respond = respond;
            }

            /// <summary>The Authorization header sent with the request.</summary>
            public string? Authorization { get; private set; }

            /// <summary>The request body sent by the client.</summary>
            public string? Body { get; private set; }

            /// <summary>The HTTP method sent by the client.</summary>
            public HttpMethod? Method { get; private set; }

            /// <summary>The request URL sent by the client.</summary>
            public string? RequestUri { get; private set; }

            /// <summary>Records request details and returns the synthetic response.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The synthetic response.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (request.Headers.Authorization != null)
                {
                    Authorization = request.Headers.Authorization.ToString();
                }
                Method = request.Method;
                if (request.RequestUri != null)
                {
                    RequestUri = request.RequestUri.ToString();
                }
                if (request.Content != null)
                {
                    Body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                }

                return await _respond(request, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
