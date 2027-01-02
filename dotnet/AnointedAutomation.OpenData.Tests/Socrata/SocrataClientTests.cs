// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.OpenData.Socrata;
using Xunit;

namespace AnointedAutomation.OpenData.Tests.Socrata
{
    public sealed class SocrataClientTests
    {
        private const string AppToken = "token";

        private static readonly Uri Domain = new Uri("https://data.example.gov");

        [Fact]
        public void BuildRelativeUrl_NoWatermark_OrdersByFieldThenId()
        {
            string url = Decoded(Query(null, null));
            Assert.Equal("/resource/abcd-1234.json?$select=:id,*&$order=updated_at ASC, :id ASC&$limit=100", url);
            Assert.DoesNotContain("$where", url, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildRelativeUrl_OnlyWhere_UsesItAlone()
        {
            SocrataQuery query = Query(null, null) with { WhereClause = "state = 'TX'" };
            Assert.Contains("$where=state = 'TX'&", Decoded(query), StringComparison.Ordinal);
        }

        [Fact]
        public void BuildRelativeUrl_QuoteInValue_IsEscaped()
        {
            Assert.Contains("'O''Neil'", Decoded(Query("O'Neil", "r")), StringComparison.Ordinal);
        }

        [Fact]
        public void BuildRelativeUrl_WithWatermarkAndWhere_JoinsWithAnd()
        {
            SocrataQuery query = Query("v", "r") with { WhereClause = "state = 'TX'" };
            Assert.Contains("$where=((updated_at > 'v') OR (updated_at = 'v' AND :id > 'r')) AND (state = 'TX')&", Decoded(query), StringComparison.Ordinal);
        }

        [Fact]
        public void BuildRelativeUrl_WithWatermark_UsesTieSafeClause()
        {
            string url = Decoded(Query("2026-01-01", "row-5"));
            Assert.Contains("$where=(updated_at > '2026-01-01') OR (updated_at = '2026-01-01' AND :id > 'row-5')&", url, StringComparison.Ordinal);
        }

        [Fact]
        public void Constructor_BlankToken_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SocrataClient(new HttpClient(), " ", TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task GetPageAsync_429WithoutHeader_RetryAfterIsNull()
        {
            SocrataRateLimitedException exception = await Assert.ThrowsAsync<SocrataRateLimitedException>(() => Client(new StubHandler(HttpStatusCode.TooManyRequests, "")).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Null(exception.RetryAfterSeconds);
        }

        [Fact]
        public async Task GetPageAsync_429_ThrowsWithRetryAfter()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.TooManyRequests, "slow down");
            handler.RetryAfterSeconds = 30;
            SocrataRateLimitedException exception = await Assert.ThrowsAsync<SocrataRateLimitedException>(() => Client(handler).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Equal(30, exception.RetryAfterSeconds);
        }

        [Fact]
        public async Task GetPageAsync_500_ThrowsSocrataException()
        {
            SocrataException exception = await Assert.ThrowsAsync<SocrataException>(() => Client(new StubHandler(HttpStatusCode.InternalServerError, new string('x', 900))).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Equal(500, exception.StatusCode);
            Assert.DoesNotContain(new string('x', 501), exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task GetPageAsync_CancelledToken_Throws()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            await source.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(new StubHandler(HttpStatusCode.OK, "[]")).GetPageAsync(Query(null, null), source.Token));
        }

        [Fact]
        public async Task GetPageAsync_EmptyArray_ReturnsNullWatermark()
        {
            SocrataPage page = await Client(new StubHandler(HttpStatusCode.OK, "[]")).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.Empty(page.Rows);
            Assert.Null(page.LastWatermarkValue);
            Assert.Null(page.LastRowId);
        }

        [Fact]
        public async Task GetPageAsync_NotArray_ThrowsSocrataException()
        {
            await Assert.ThrowsAsync<SocrataException>(() => Client(new StubHandler(HttpStatusCode.OK, "{}")).GetPageAsync(Query(null, null), CancellationToken.None));
        }

        [Fact]
        public async Task GetPageAsync_ReturnsLastWatermarkAndRowId()
        {
            string body = "[{\":id\":\"row-1\",\"updated_at\":\"2026-01-01\"},{\":id\":\"row-2\",\"updated_at\":\"2026-01-02\"}]";
            SocrataPage page = await Client(new StubHandler(HttpStatusCode.OK, body)).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.Equal(2, page.Rows.Count);
            Assert.Equal("2026-01-02", page.LastWatermarkValue);
            Assert.Equal("row-2", page.LastRowId);
        }

        [Fact]
        public async Task GetPageAsync_SendsAppTokenHeader()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            await Client(handler).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.NotNull(handler.LastRequest);
            Assert.True(handler.LastRequest.Headers.TryGetValues("X-App-Token", out IEnumerable<string>? values));
            Assert.Equal(new[] { AppToken }, values);
        }

        [Fact]
        public async Task GetPageAsync_Timeout_ThrowsTimeoutException()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            handler.Delay = TimeSpan.FromSeconds(10);
            SocrataClient client = new SocrataClient(new HttpClient(handler), AppToken, TimeSpan.FromMilliseconds(50));
            await Assert.ThrowsAsync<TimeoutException>(() => client.GetPageAsync(Query(null, null), CancellationToken.None));
        }

        [Fact]
        public async Task GetPageAsync_WithoutToken_SendsNoAppTokenHeader()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            SocrataClient client = new SocrataClient(new HttpClient(handler), TimeSpan.FromSeconds(5));
            await client.GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.NotNull(handler.LastRequest);
            Assert.False(handler.LastRequest.Headers.Contains("X-App-Token"));
        }

        [Fact]
        public async Task GetWhereAsync_SendsFilter()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[{\":id\":\"row-1\"}]");
            IReadOnlyList<System.Text.Json.JsonElement> rows = await Client(handler).GetWhereAsync(Domain, "abcd-1234", "license_no = '42'", 1, CancellationToken.None);
            Assert.Single(rows);
            Assert.Contains("$where=license_no = '42'", Uri.UnescapeDataString(handler.LastRequest!.RequestUri!.PathAndQuery), StringComparison.Ordinal);
        }

        [Fact]
        public void Validate_BadDatasetId_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { DatasetId = "abc" }).Validate());
        }

        [Fact]
        public void Validate_BadField_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { WatermarkField = "x; drop" }).Validate());
        }

        [Fact]
        public void Validate_HalfWatermark_Throws()
        {
            Assert.Throws<ArgumentException>(() => Query("v", null).Validate());
        }

        [Fact]
        public void Validate_HttpDomain_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { DomainBase = new Uri("http://data.example.gov") }).Validate());
        }

        [Fact]
        public void Validate_LimitZero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => (Query(null, null) with { Limit = 0 }).Validate());
        }

        private static SocrataClient Client(StubHandler handler) => new SocrataClient(new HttpClient(handler), AppToken, TimeSpan.FromSeconds(5));

        private static string Decoded(SocrataQuery query) => Uri.UnescapeDataString(query.BuildRelativeUrl());

        private static SocrataQuery Query(string? value, string? rowId) =>
            new SocrataQuery(Domain, "abcd-1234", "updated_at", value, rowId, null, 100);

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;

            public StubHandler(HttpStatusCode status, string body)
            {
                _status = status;
                _body = body;
            }

            public TimeSpan Delay { get; set; }

            public HttpRequestMessage? LastRequest { get; private set; }

            public int? RetryAfterSeconds { get; set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastRequest = request;
                cancellationToken.ThrowIfCancellationRequested();
                if (Delay > TimeSpan.Zero)
                {
                    await Task.Delay(Delay, cancellationToken);
                }

                HttpResponseMessage response = new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
                if (RetryAfterSeconds.HasValue)
                {
                    response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(RetryAfterSeconds.Value));
                }

                return response;
            }
        }
    }
}
