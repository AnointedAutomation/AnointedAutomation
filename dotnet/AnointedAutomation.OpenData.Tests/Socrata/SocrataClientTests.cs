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
    /// <summary>Tests for the Socrata client and its query building.</summary>
    public sealed class SocrataClientTests
    {
        private static readonly Uri Domain = new Uri("https://data.example.gov");

        /// <summary>Checks that a query without a watermark has no where clause and orders by the field then the row id.</summary>
        [Fact]
        public void BuildRelativeUrl_NoWatermark_OrdersByFieldThenId()
        {
            string url = Decoded(Query(null, null));
            Assert.Equal("/resource/abcd-1234.json?$select=:id,*&$order=updated_at ASC, :id ASC&$limit=100", url);
            Assert.DoesNotContain("$where", url, StringComparison.Ordinal);
        }

        /// <summary>Checks that a custom where clause is used alone when there is no watermark.</summary>
        [Fact]
        public void BuildRelativeUrl_OnlyWhere_UsesItAlone()
        {
            SocrataQuery query = Query(null, null) with { WhereClause = "state = 'TX'" };
            Assert.Contains("$where=state = 'TX'&", Decoded(query), StringComparison.Ordinal);
        }

        /// <summary>Checks that a single quote in a watermark value is escaped.</summary>
        [Fact]
        public void BuildRelativeUrl_QuoteInValue_IsEscaped()
        {
            Assert.Contains("'O''Neil'", Decoded(Query("O'Neil", "r")), StringComparison.Ordinal);
        }

        /// <summary>Checks that the watermark clause and the custom where clause are joined with AND.</summary>
        [Fact]
        public void BuildRelativeUrl_WithWatermarkAndWhere_JoinsWithAnd()
        {
            SocrataQuery query = Query("v", "r") with { WhereClause = "state = 'TX'" };
            Assert.Contains("$where=((updated_at > 'v') OR (updated_at = 'v' AND :id > 'r')) AND (state = 'TX')&", Decoded(query), StringComparison.Ordinal);
        }

        /// <summary>Checks that a watermark produces a clause that does not skip rows sharing the same value.</summary>
        [Fact]
        public void BuildRelativeUrl_WithWatermark_UsesTieSafeClause()
        {
            string url = Decoded(Query("2026-01-01", "row-5"));
            Assert.Contains("$where=(updated_at > '2026-01-01') OR (updated_at = '2026-01-01' AND :id > 'row-5')&", url, StringComparison.Ordinal);
        }

        /// <summary>Checks that a blank application token is rejected.</summary>
        [Fact]
        public void Constructor_BlankToken_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SocrataClient(new HttpClient(), " ", TimeSpan.FromSeconds(5)));
        }

        /// <summary>Checks that a rate limit response without a retry header reports no retry delay.</summary>
        [Fact]
        public async Task GetPageAsync_429WithoutHeader_RetryAfterIsNull()
        {
            SocrataRateLimitedException exception = await Assert.ThrowsAsync<SocrataRateLimitedException>(() => Client(new StubHandler(HttpStatusCode.TooManyRequests, "")).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Null(exception.RetryAfterSeconds);
        }

        /// <summary>Checks that a rate limit response reports the retry delay from its header.</summary>
        [Fact]
        public async Task GetPageAsync_429_ThrowsWithRetryAfter()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.TooManyRequests, "slow down");
            handler.RetryAfterSeconds = 30;
            SocrataRateLimitedException exception = await Assert.ThrowsAsync<SocrataRateLimitedException>(() => Client(handler).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Equal(30, exception.RetryAfterSeconds);
        }

        /// <summary>Checks that a server error throws with the status code and only a bounded excerpt of the body.</summary>
        [Fact]
        public async Task GetPageAsync_500_ThrowsSocrataException()
        {
            SocrataException exception = await Assert.ThrowsAsync<SocrataException>(() => Client(new StubHandler(HttpStatusCode.InternalServerError, new string('x', 900))).GetPageAsync(Query(null, null), CancellationToken.None));
            Assert.Equal(500, exception.StatusCode);
            Assert.DoesNotContain(new string('x', 501), exception.Message, StringComparison.Ordinal);
        }

        /// <summary>Checks that a cancelled token stops the request.</summary>
        [Fact]
        public async Task GetPageAsync_CancelledToken_Throws()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            await source.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(new StubHandler(HttpStatusCode.OK, "[]")).GetPageAsync(Query(null, null), source.Token));
        }

        /// <summary>Checks that an empty result has no rows and no watermark.</summary>
        [Fact]
        public async Task GetPageAsync_EmptyArray_ReturnsNullWatermark()
        {
            SocrataPage page = await Client(new StubHandler(HttpStatusCode.OK, "[]")).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.Empty(page.Rows);
            Assert.Null(page.LastWatermarkValue);
            Assert.Null(page.LastRowId);
        }

        /// <summary>Checks that a response that is not a JSON array is rejected.</summary>
        [Fact]
        public async Task GetPageAsync_NotArray_ThrowsSocrataException()
        {
            await Assert.ThrowsAsync<SocrataException>(() => Client(new StubHandler(HttpStatusCode.OK, "{}")).GetPageAsync(Query(null, null), CancellationToken.None));
        }

        /// <summary>Checks that the page reports the watermark and row id of its last row.</summary>
        [Fact]
        public async Task GetPageAsync_ReturnsLastWatermarkAndRowId()
        {
            string body = "[{\":id\":\"row-1\",\"updated_at\":\"2026-01-01\"},{\":id\":\"row-2\",\"updated_at\":\"2026-01-02\"}]";
            SocrataPage page = await Client(new StubHandler(HttpStatusCode.OK, body)).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.Equal(2, page.Rows.Count);
            Assert.Equal("2026-01-02", page.LastWatermarkValue);
            Assert.Equal("row-2", page.LastRowId);
        }

        /// <summary>Checks that the application token is sent in its header.</summary>
        [Fact]
        public async Task GetPageAsync_SendsAppTokenHeader()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            await Client(handler).GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.NotNull(handler.LastRequest);
            Assert.True(handler.LastRequest.Headers.TryGetValues("X-App-Token", out IEnumerable<string>? values));
            Assert.Equal(new[] { "token" }, values);
        }

        /// <summary>Checks that a request that outlasts the timeout throws a timeout exception.</summary>
        [Fact]
        public async Task GetPageAsync_Timeout_ThrowsTimeoutException()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            handler.Delay = TimeSpan.FromSeconds(10);
            SocrataClient client = new SocrataClient(new HttpClient(handler), "token", TimeSpan.FromMilliseconds(50));
            await Assert.ThrowsAsync<TimeoutException>(() => client.GetPageAsync(Query(null, null), CancellationToken.None));
        }

        /// <summary>Checks that a client created without a token sends no token header.</summary>
        [Fact]
        public async Task GetPageAsync_WithoutToken_SendsNoAppTokenHeader()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[]");
            SocrataClient client = new SocrataClient(new HttpClient(handler), TimeSpan.FromSeconds(5));
            await client.GetPageAsync(Query(null, null), CancellationToken.None);
            Assert.NotNull(handler.LastRequest);
            Assert.False(handler.LastRequest.Headers.Contains("X-App-Token"));
        }

        /// <summary>Checks that the where filter is sent with the request.</summary>
        [Fact]
        public async Task GetWhereAsync_SendsFilter()
        {
            StubHandler handler = new StubHandler(HttpStatusCode.OK, "[{\":id\":\"row-1\"}]");
            IReadOnlyList<System.Text.Json.JsonElement> rows = await Client(handler).GetWhereAsync(Domain, "abcd-1234", "license_no = '42'", 1, CancellationToken.None);
            Assert.Single(rows);
            Assert.Contains("$where=license_no = '42'", Uri.UnescapeDataString(handler.LastRequest!.RequestUri!.PathAndQuery), StringComparison.Ordinal);
        }

        /// <summary>Checks that a malformed dataset id is rejected.</summary>
        [Fact]
        public void Validate_BadDatasetId_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { DatasetId = "abc" }).Validate());
        }

        /// <summary>Checks that an unsafe watermark field name is rejected.</summary>
        [Fact]
        public void Validate_BadField_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { WatermarkField = "x; drop" }).Validate());
        }

        /// <summary>Checks that a watermark value without a row id is rejected.</summary>
        [Fact]
        public void Validate_HalfWatermark_Throws()
        {
            Assert.Throws<ArgumentException>(() => Query("v", null).Validate());
        }

        /// <summary>Checks that a domain that is not https is rejected.</summary>
        [Fact]
        public void Validate_HttpDomain_Throws()
        {
            Assert.Throws<ArgumentException>(() => (Query(null, null) with { DomainBase = new Uri("http://data.example.gov") }).Validate());
        }

        /// <summary>Checks that a page limit of zero is rejected.</summary>
        [Fact]
        public void Validate_LimitZero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => (Query(null, null) with { Limit = 0 }).Validate());
        }

        /// <summary>Creates a client that sends its requests to the given handler.</summary>
        /// <param name="handler">The stub handler.</param>
        /// <returns>The client.</returns>
        private static SocrataClient Client(StubHandler handler) => new SocrataClient(new HttpClient(handler), "token", TimeSpan.FromSeconds(5));

        /// <summary>Builds the relative URL of a query and URL-decodes it.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The decoded URL.</returns>
        private static string Decoded(SocrataQuery query) => Uri.UnescapeDataString(query.BuildRelativeUrl());

        /// <summary>Creates a test query against the sample dataset.</summary>
        /// <param name="value">The watermark value, or null.</param>
        /// <param name="rowId">The watermark row id, or null.</param>
        /// <returns>The query.</returns>
        private static SocrataQuery Query(string? value, string? rowId) =>
            new SocrataQuery(Domain, "abcd-1234", "updated_at", value, rowId, null, 100);

        /// <summary>A message handler that returns a canned response and records the request.</summary>
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;

            /// <summary>Creates a handler with a fixed response.</summary>
            /// <param name="status">The status code to return.</param>
            /// <param name="body">The body to return.</param>
            public StubHandler(HttpStatusCode status, string body)
            {
                _status = status;
                _body = body;
            }

            /// <summary>Gets or sets how long to wait before responding.</summary>
            public TimeSpan Delay { get; set; }

            /// <summary>Gets the last request received.</summary>
            public HttpRequestMessage? LastRequest { get; private set; }

            /// <summary>Gets or sets the retry delay to send in the response, if any.</summary>
            public int? RetryAfterSeconds { get; set; }

            /// <summary>Records the request, waits for the delay and returns the canned response.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The canned response.</returns>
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
