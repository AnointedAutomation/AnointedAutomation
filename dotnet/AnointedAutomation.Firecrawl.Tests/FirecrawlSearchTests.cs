// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Firecrawl.Tests
{
    /// <summary>Tests for <see cref="FirecrawlClient.SearchAsync"/>.</summary>
    public sealed class FirecrawlSearchTests
    {

        private const string AaDuplicateLiteral1 = "fc-test";
        private const string AaDuplicateLiteral2 = "bakery";
        private const string TwoResults = "{\"success\":true,\"data\":{\"web\":["
            + "{\"url\":\"https://a.example\",\"title\":\"A\",\"description\":\"da\",\"markdown\":\"# A\"},"
            + "{\"url\":\"https://b.example\",\"title\":\"B\",\"markdown\":\"# B\"}]}}";

        /// <summary>A limit of zero is rejected before any request.</summary>
        [Fact]
        public async Task SearchAsync_LimitZero_Throws()
        {
            CapturingHandler handler = new CapturingHandler(HttpStatusCode.OK, TwoResults);
            using HttpClient http = new HttpClient(handler);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 0, false, CancellationToken.None));
            Assert.Null(handler.Method);
        }

        /// <summary>Web results map in order.</summary>
        [Fact]
        public async Task SearchAsync_MapsWebResults()
        {
            using HttpClient http = new HttpClient(new CapturingHandler(HttpStatusCode.OK, TwoResults));
            IReadOnlyList<FirecrawlSearchResult> results = await new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 2, true, CancellationToken.None);

            Assert.Equal(2, results.Count);
            Assert.Equal(new FirecrawlSearchResult("https://a.example", "A", "da", "# A"), results[0]);
            Assert.Equal(new FirecrawlSearchResult("https://b.example", "B", null, "# B"), results[1]);
        }

        /// <summary>With markdown the body asks for the markdown format.</summary>
        [Fact]
        public async Task SearchAsync_Markdown_SendsScrapeOptions()
        {
            CapturingHandler handler = new CapturingHandler(HttpStatusCode.OK, TwoResults);
            using HttpClient http = new HttpClient(handler);
            await new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 3, true, CancellationToken.None);

            using JsonDocument body = JsonDocument.Parse(handler.Body!);
            JsonElement formats = body.RootElement.GetProperty("scrapeOptions").GetProperty("formats");
            Assert.Equal(1, formats.GetArrayLength());
            Assert.Equal("markdown", formats[0].GetProperty("type").GetString());
        }

        /// <summary>Without markdown the body carries query and limit only.</summary>
        [Fact]
        public async Task SearchAsync_PostsQueryAndLimit_NoScrapeOptions()
        {
            CapturingHandler handler = new CapturingHandler(HttpStatusCode.OK, TwoResults);
            using HttpClient http = new HttpClient(handler);
            await new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 3, false, CancellationToken.None);

            Assert.Equal(HttpMethod.Post, handler.Method);
            Assert.Equal(FirecrawlClient.SearchEndpoint, handler.RequestUri);
            Assert.Equal("Bearer fc-test", handler.Authorization);
            using JsonDocument body = JsonDocument.Parse(handler.Body!);
            Assert.Equal(AaDuplicateLiteral2, body.RootElement.GetProperty("query").GetString());
            Assert.Equal(3, body.RootElement.GetProperty("limit").GetInt32());
            Assert.False(body.RootElement.TryGetProperty("scrapeOptions", out _));
        }

        /// <summary>A query over 500 characters is rejected before any request.</summary>
        [Fact]
        public async Task SearchAsync_QueryOver500_Throws()
        {
            CapturingHandler handler = new CapturingHandler(HttpStatusCode.OK, TwoResults);
            using HttpClient http = new HttpClient(handler);
            await Assert.ThrowsAsync<ArgumentException>(
                () => new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(new string('q', 501), 2, false, CancellationToken.None));
            Assert.Null(handler.Method);
        }

        /// <summary>A non-success status throws the classified failure.</summary>
        [Fact]
        public async Task SearchAsync_RateLimited_Throws()
        {
            using HttpClient http = new HttpClient(new CapturingHandler(HttpStatusCode.TooManyRequests, "{}"));
            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(
                () => new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 2, false, CancellationToken.None));
            Assert.Equal(FirecrawlFailure.RateLimited, error.kind);
        }

        /// <summary>A result without a URL is skipped.</summary>
        [Fact]
        public async Task SearchAsync_SkipsResultWithoutUrl()
        {
            string json = "{\"success\":true,\"data\":{\"web\":[{\"title\":\"No url\"},{\"url\":\"https://b.example\",\"title\":\"B\"}]}}";
            using HttpClient http = new HttpClient(new CapturingHandler(HttpStatusCode.OK, json));
            IReadOnlyList<FirecrawlSearchResult> results = await new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 2, false, CancellationToken.None);

            FirecrawlSearchResult only = Assert.Single(results);
            Assert.Equal("https://b.example", only.Url);
        }

        /// <summary>success false throws a permanent failure.</summary>
        [Fact]
        public async Task SearchAsync_SuccessFalse_Throws()
        {
            using HttpClient http = new HttpClient(new CapturingHandler(HttpStatusCode.OK, "{\"success\":false,\"data\":{\"web\":[]}}"));
            FirecrawlException error = await Assert.ThrowsAsync<FirecrawlException>(
                () => new FirecrawlClient(http, AaDuplicateLiteral1).SearchAsync(AaDuplicateLiteral2, 2, false, CancellationToken.None));
            Assert.Equal(FirecrawlFailure.Permanent, error.kind);
        }

        /// <summary>Records the request and answers with a fixed response.</summary>
        private sealed class CapturingHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _json;

            public CapturingHandler(HttpStatusCode status, string json)
            {
                _status = status;
                _json = json;
            }

            public string? Authorization { get; private set; }

            public string? Body { get; private set; }

            public HttpMethod? Method { get; private set; }

            public string? RequestUri { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Method = request.Method;
                RequestUri = request.RequestUri!.AbsoluteUri;
                Authorization = request.Headers.Authorization!.ToString();
                Body = await request.Content!.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                return new HttpResponseMessage(_status) { Content = new StringContent(_json, Encoding.UTF8, "application/json") };
            }
        }
    }
}
