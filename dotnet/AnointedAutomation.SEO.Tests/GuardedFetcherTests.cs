// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Crawling;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public class GuardedFetcherTests
    {
        private static GuardedFetchOptions Options(HttpMessageHandler handler, int maxBytes = 100000, int maxRedirects = 5)
        {
            GuardedFetchOptions options = new GuardedFetchOptions(maxBytes, maxRedirects, TimeSpan.FromSeconds(30), "anointed-seo-tests");
            options.Handler = handler;
            options.ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Parse("93.184.216.34") });
            return options;
        }

        /// <summary>Proves a loopback target is refused before any request is made, so the guard costs no traffic.</summary>
        [Fact]
        public async Task GetAsync_LoopbackTarget_BlockedWithZeroRequests()
        {
            CountingHandler handler = new CountingHandler();

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler)))
            {
                FetchAnswer answer = await fetcher.GetAsync("http://127.0.0.1/", null, CancellationToken.None);

                Assert.True(answer.blocked);
                Assert.Equal("http://127.0.0.1/", answer.BlockedUrl);
                Assert.Equal(0, handler.Requests);
            }
        }

        /// <summary>Proves a five megabyte body is read only to the cap and is flagged as truncated.</summary>
        [Fact]
        public async Task GetAsync_FiveMegabyteBody_ReadOnlyToCap()
        {
            CountingHandler handler = new CountingHandler(5 * 1024 * 1024);

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler, maxBytes: 100000)))
            {
                FetchAnswer answer = await fetcher.GetAsync("https://example.com/big", null, CancellationToken.None);

                Assert.Equal(100000, answer.bytesRead);
                Assert.True(answer.truncated);
                Assert.False(answer.Body == null);
                if (answer.Body != null)
                {
                    Assert.Equal(100000, answer.Body.Length);
                }
            }
        }

        /// <summary>Proves a redirect loop stops at the redirect cap after cap plus one real requests.</summary>
        [Fact]
        public async Task GetAsync_RedirectLoop_StopsAtMaxRedirects()
        {
            RedirectHandler handler = new RedirectHandler("https://example.com/loop", "https://example.com/loop");

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler, maxRedirects: 3)))
            {
                FetchAnswer answer = await fetcher.GetAsync("https://example.com/loop", null, CancellationToken.None);

                Assert.NotNull(answer.Failure);
                Assert.Contains("more than 3", answer.Failure);
                Assert.Equal(4, handler.Requests);
            }
        }

        /// <summary>Proves a redirect to a private address is refused at that hop and never requested.</summary>
        [Fact]
        public async Task GetAsync_RedirectToPrivateHost_Blocked()
        {
            RedirectHandler handler = new RedirectHandler("https://example.com/", "http://127.0.0.1/private");

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler)))
            {
                FetchAnswer answer = await fetcher.GetAsync("https://example.com/", null, CancellationToken.None);

                Assert.True(answer.blocked);
                Assert.Equal("http://127.0.0.1/private", answer.BlockedUrl);
                Assert.Equal(1, handler.Requests);
            }
        }

        /// <summary>Proves the many-URL fetch never has more requests in flight than the option allows.</summary>
        [Fact]
        public async Task GetManyAsync_ConcurrencyNeverExceedsOption()
        {
            BusyHandler handler = new BusyHandler();
            List<string> urls = new List<string>();
            for (int i = 0; i < 20; i++)
            {
                urls.Add("https://example.com/page" + i);
            }

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler)))
            {
                IReadOnlyList<FetchAnswer> answers = await fetcher.GetManyAsync(urls, 4, CancellationToken.None);

                Assert.Equal(20, answers.Count);
                Assert.True(handler.MaxInFlight <= 4, "At most 4 requests may be in flight, saw " + handler.MaxInFlight + ".");
            }
        }

        /// <summary>Proves the many-URL fetch returns its answers in the order the URLs were given.</summary>
        [Fact]
        public async Task GetManyAsync_ResultsInInputOrder()
        {
            OrderedHandler handler = new OrderedHandler();
            List<string> urls = new List<string>
            {
                "https://example.com/first",
                "https://example.com/second",
                "https://example.com/third",
            };

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler)))
            {
                IReadOnlyList<FetchAnswer> answers = await fetcher.GetManyAsync(urls, 3, CancellationToken.None);

                for (int i = 0; i < urls.Count; i++)
                {
                    Assert.Equal(urls[i], answers[i].RequestedUrl);
                }
            }
        }

        /// <summary>Proves a concurrency of zero is refused instead of being clamped to one.</summary>
        [Fact]
        public async Task GetManyAsync_ConcurrencyZero_Throws()
        {
            CountingHandler handler = new CountingHandler();

            using (GuardedFetcher fetcher = new GuardedFetcher(Options(handler)))
            {
                await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                    () => fetcher.GetManyAsync(new[] { "https://example.com/" }, 0, CancellationToken.None));
            }
        }

        /// <summary>Proves a byte cap of zero is refused when the options are built, not silently replaced.</summary>
        [Fact]
        public void GuardedFetchOptions_ZeroMaxBytes_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GuardedFetchOptions(0, 5, TimeSpan.FromSeconds(30), "anointed-seo-tests"));
        }

        private sealed class CountingHandler : HttpMessageHandler
        {
            private readonly int _size;

            internal CountingHandler(int size = 16)
            {
                _size = size;
            }

            internal int Requests { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests++;
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(new string('x', _size), Encoding.UTF8, "text/plain"),
                    RequestMessage = request,
                };
                return Task.FromResult(response);
            }
        }

        private sealed class RedirectHandler : HttpMessageHandler
        {
            private readonly string _from;
            private readonly string _to;

            internal RedirectHandler(string from, string to)
            {
                _from = from;
                _to = to;
            }

            internal int Requests { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests++;
                string url = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                if (string.Equals(url, _from, StringComparison.Ordinal))
                {
                    HttpResponseMessage moved = new HttpResponseMessage(HttpStatusCode.Found) { RequestMessage = request };
                    moved.Headers.Location = new Uri(_to, UriKind.Absolute);
                    return Task.FromResult(moved);
                }
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
            }
        }

        private sealed class BusyHandler : HttpMessageHandler
        {
            private int _inFlight;
            private int _maxInFlight;

            internal int MaxInFlight { get { return _maxInFlight; } }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                int now = Interlocked.Increment(ref _inFlight);
                int seen;
                do
                {
                    seen = _maxInFlight;
                }
                while (now > seen && Interlocked.CompareExchange(ref _maxInFlight, now, seen) != seen);
                try
                {
                    await Task.Delay(20, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Decrement(ref _inFlight);
                }
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("ok", Encoding.UTF8, "text/plain"),
                    RequestMessage = request,
                };
                return response;
            }
        }

        private sealed class OrderedHandler : HttpMessageHandler
        {
            private int _issued;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                int position = Interlocked.Increment(ref _issued);
                await Task.Delay(40 - (position * 10), cancellationToken).ConfigureAwait(false);
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("ok", Encoding.UTF8, "text/plain"),
                    RequestMessage = request,
                };
                return response;
            }
        }
    }
}
