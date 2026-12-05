// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.IndexNow;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers the IndexNow client of issue #693.</summary>
    public sealed class IndexNowTests
    {
        private const string Key = "0123456789abcdef0123456789abcdef";

        /// <summary>Every protocol answer maps to its typed status, and any other code is a failure.</summary>
        [Theory]
        [InlineData(200, IndexNowStatus.Ok)]
        [InlineData(202, IndexNowStatus.Accepted)]
        [InlineData(400, IndexNowStatus.BadRequest)]
        [InlineData(403, IndexNowStatus.Forbidden)]
        [InlineData(422, IndexNowStatus.Unprocessable)]
        [InlineData(429, IndexNowStatus.TooManyRequests)]
        [InlineData(500, IndexNowStatus.Failed)]
        [InlineData(418, IndexNowStatus.Failed)]
        public void MapStatusCoversEveryAnswer(int httpStatusCode, IndexNowStatus expected)
        {
            Assert.Equal(expected, IndexNowClient.MapStatus(httpStatusCode));
        }

        /// <summary>A 200 is accepted and the body is the documented payload.</summary>
        [Fact]
        public async Task SubmitSendsTheDocumentedPayload()
        {
            RequestRecord? record = null;
            using (HttpClient client = new HttpClient(Handler.For(200, ref record)))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);
                IndexNowResult result = await indexNow.SubmitAsync(new string[] { "https://shop.example/one", "https://shop.example/two" });

                Assert.Equal(IndexNowStatus.Ok, result.statusCode);
                Assert.True(result.Accepted);
                Assert.Equal(2, result.UrlCount);
                Assert.Single(result.Batches);
                Assert.Equal("POST", record!.Method);
                Assert.Equal("https://api.indexnow.org/indexnow", record.RequestUri);
                Assert.Equal("application/json; charset=utf-8", record.ContentType);
            }

            using (JsonDocument payload = JsonDocument.Parse(record!.Body!))
            {
                Assert.Equal("shop.example", payload.RootElement.GetProperty("host").GetString());
                Assert.Equal(Key, payload.RootElement.GetProperty("key").GetString());
                Assert.Equal(2, payload.RootElement.GetProperty("urlList").GetArrayLength());
                Assert.Equal("https://shop.example/one", payload.RootElement.GetProperty("urlList")[0].GetString());
            }
        }

        /// <summary>One call submits to IndexNow, Bing and Yandex and keeps each engine's answer.</summary>
        [Fact]
        public async Task SubmitToEnginesNotifiesEveryBuiltInEngine()
        {
            RequestRecord? record = null;
            using (HttpClient client = new HttpClient(Handler.For(202, ref record)))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);
                IReadOnlyList<IndexNowEngineResult> answers = await indexNow.SubmitToEnginesAsync(new string[] { "https://shop.example/one" });

                Assert.Equal(3, answers.Count);
                Assert.Equal(new string[] { "indexnow", "bing", "yandex" }, new string[] { answers[0].engine, answers[1].engine, answers[2].engine });
                Assert.Equal(new string[] { IndexNowOptions.DefaultEndpoint, IndexNowOptions.BingEndpoint, IndexNowOptions.YandexEndpoint }, record!.Uris.ToArray());
                Assert.All(answers, answer => Assert.True(answer.Accepted));
            }
        }

        /// <summary>A 429 answer is typed and never thrown, and the key location and host override are sent.</summary>
        [Fact]
        public async Task SubmitMapsA429AndSendsTheKeyLocation()
        {
            RequestRecord? record = null;
            IndexNowOptions options = new IndexNowOptions { Key = Key, KeyLocation = "https://shop.example/" + Key + ".txt", Host = "shop.example" };
            using (HttpClient client = new HttpClient(Handler.For(429, ref record)))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);
                IndexNowResult result = await indexNow.SubmitAsync(new string[] { "https://shop.example/one" });

                Assert.Equal(IndexNowStatus.TooManyRequests, result.statusCode);
                Assert.False(result.Accepted);
                Assert.Equal(429, result.Batches[0].httpStatusCode);
            }

            RequestRecord? overrideRecord = null;
            using (HttpClient client = new HttpClient(Handler.For(200, ref overrideRecord)))
            {
                IndexNowClient indexNow = new IndexNowClient(options, client);
                await indexNow.SubmitAsync(new string[] { "https://shop.example/one" });
            }

            using (JsonDocument payload = JsonDocument.Parse(overrideRecord!.Body!))
            {
                Assert.Equal("shop.example", payload.RootElement.GetProperty("host").GetString());
                Assert.Equal("https://shop.example/" + Key + ".txt", payload.RootElement.GetProperty("keyLocation").GetString());
            }
        }

        /// <summary>More than 10,000 URLs are split into batches of at most 10,000.</summary>
        [Fact]
        public async Task SubmitSplitsAtTheProtocolLimit()
        {
            RequestRecord? record = null;
            List<string> urls = new List<string>(10001);
            for (int i = 0; i < 10001; i++)
            {
                urls.Add("https://shop.example/page-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            using (HttpClient client = new HttpClient(Handler.For(200, ref record)))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);
                IndexNowResult result = await indexNow.SubmitAsync(urls);

                Assert.Equal(2, result.Batches.Count);
                Assert.Equal(10000, result.Batches[0].count);
                Assert.Equal(1, result.Batches[1].count);
                Assert.Equal(10001, result.UrlCount);
                Assert.True(result.Accepted);
            }

            Assert.Equal(2, record!.Requests);
        }

        /// <summary>An unreachable endpoint becomes a NetworkError instead of an exception.</summary>
        [Fact]
        public async Task SubmitReportsTransportFailures()
        {
            HttpMessageHandler handler = new ThrowingHandler(new HttpRequestException("The endpoint is unreachable."));
            using (HttpClient client = new HttpClient(handler))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);
                IndexNowResult result = await indexNow.SubmitAsync(new string[] { "https://shop.example/one" });

                Assert.Equal(IndexNowStatus.NetworkError, result.statusCode);
                Assert.False(result.Accepted);
                Assert.Equal(0, result.Batches[0].httpStatusCode);
                Assert.Contains("unreachable", result.Message, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>A relative URL is reported without sending a request, and an empty list sends nothing.</summary>
        [Fact]
        public async Task SubmitRejectsRelativeUrlsAndSkipsAnEmptyList()
        {
            RequestRecord? record = null;
            using (HttpClient client = new HttpClient(Handler.For(200, ref record)))
            {
                IndexNowClient indexNow = new IndexNowClient(Options(), client);

                IndexNowResult relative = await indexNow.SubmitAsync(new string[] { "/relative" });
                IndexNowResult empty = await indexNow.SubmitAsync(Array.Empty<string>());

                Assert.Equal(IndexNowStatus.BadRequest, relative.statusCode);
                Assert.Equal(0, record!.Requests);
                Assert.False(empty.Accepted);
                Assert.Empty(empty.Batches);
            }
        }

        /// <summary>A thrown exception reports the network error; the typed mapping is checked directly.</summary>
        [Fact]
        public void TypedResultsAreAcceptedFor200And202()
        {
            Assert.True(new IndexNowBatchResult(IndexNowStatus.Ok, 200, 1).Accepted);
            Assert.True(new IndexNowBatchResult(IndexNowStatus.Accepted, 202, 1).Accepted);
            Assert.False(new IndexNowBatchResult(IndexNowStatus.BadRequest, 400, 1).Accepted);
        }

        /// <summary>The key file, key generation and key validation follow the protocol.</summary>
        [Fact]
        public void KeyFileAndKeyValidationFollowTheProtocol()
        {
            Assert.Equal(Key + "\n", IndexNowKey.FileContent(Key));
            Assert.Throws<ArgumentException>(() => IndexNowKey.FileContent("short"));
            Assert.Throws<ArgumentException>(() => IndexNowKey.FileContent("has_a_underscore"));

            string created = IndexNowKey.Create();
            Assert.Equal(32, created.Length);
            Assert.True(IndexNowClient.IsValidKey(created));
            Assert.Throws<ArgumentOutOfRangeException>(() => IndexNowKey.Create(7));
            Assert.Throws<ArgumentOutOfRangeException>(() => IndexNowKey.Create(129));

            Assert.False(IndexNowClient.IsValidKey(null));
            Assert.False(IndexNowClient.IsValidKey("   "));
            Assert.True(IndexNowClient.IsValidKey("abcdefgh"));
            Assert.True(IndexNowClient.IsValidKey("ABCDEFGH"));
        }

        /// <summary>Options reject a bad key, endpoint, key location or host at construction time.</summary>
        [Fact]
        public void OptionsRejectABadConfiguration()
        {
            Assert.Throws<ArgumentException>(() => new IndexNowOptions { Key = "short" }.Validate());
            Assert.Throws<ArgumentException>(() => new IndexNowOptions { Key = Key, Endpoint = "/indexnow" }.Validate());
            Assert.Throws<ArgumentException>(() => new IndexNowOptions { Key = Key, KeyLocation = "key.txt" }.Validate());
            Assert.Throws<ArgumentException>(() => new IndexNowOptions { Key = Key, Host = "https://shop.example/" }.Validate());
            Assert.Throws<ArgumentException>(() => new IndexNowClient(new IndexNowOptions { Key = "short" }));
            new IndexNowOptions { Key = Key }.Validate();
        }

        private static IndexNowOptions Options()
        {
            return new IndexNowOptions { Key = Key };
        }

        private sealed class RequestRecord
        {
            public int Requests;
            public List<string> Uris = new List<string>();
            public string? Method;
            public string? RequestUri;
            public string? ContentType;
            public string? Body;
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly int _statusCode;
            private readonly RequestRecord _record;

            public StubHandler(int statusCode, RequestRecord record)
            {
                _statusCode = statusCode;
                _record = record;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                _record.Requests++;
                _record.Method = request.Method.Method;
                _record.RequestUri = request.RequestUri == null ? null : request.RequestUri.ToString();
                if (_record.RequestUri != null)
                {
                    _record.Uris.Add(_record.RequestUri);
                }
                _record.ContentType = request.Content == null || request.Content.Headers.ContentType == null
                    ? null
                    : request.Content.Headers.ContentType.ToString();
                _record.Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
                return new HttpResponseMessage((HttpStatusCode)_statusCode);
            }
        }

        private sealed class ThrowingHandler : HttpMessageHandler
        {
            private readonly Exception _exception;

            public ThrowingHandler(Exception exception)
            {
                _exception = exception;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                throw _exception;
            }
        }

        private static class Handler
        {
            public static HttpMessageHandler For(int statusCode, ref RequestRecord? record)
            {
                record = new RequestRecord();
                return new StubHandler(statusCode, record);
            }
        }
    }
}
