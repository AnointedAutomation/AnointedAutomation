// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// ApiLogShipper: queueing, throttling, redaction, answer handling, backoff and the start/stop lifecycle.
    /// </summary>
    public class ApiLogShipperTests
    {

        private const string AaDuplicateLiteral1 = "message";
        private const string BaseUrl = "https://api.example.test";

        private const string Key = "test-key";

        [Fact]
        public void Accept_SkipsDebugAndTrace()
        {
            (ApiLogShipper shipper, _) = Create(Options(), new FakeHandler(HttpStatusCode.OK));
            shipper.Accept(Log(MessageType.Debug, "d"));
            shipper.Accept(Log(MessageType.Trace, "t"));
            Assert.Equal(0, shipper.queuedCount);
        }

        [Fact]
        public async Task Backoff_IsCappedAtMax()
        {
            (ApiLogShipper shipper, _) = Create(Options(), new FakeHandler(HttpStatusCode.BadGateway));
            shipper.Accept(Log(MessageType.Error, "x"));
            for (int i = 0; i < 6; i++)
            {
                await shipper.FlushOnceAsync(CancellationToken.None);
            }
            Assert.Equal(TimeSpan.FromMilliseconds(80), shipper.NextRetryDelay());
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.RequestEntityTooLarge)]
        public async Task BadRequestOrTooLarge_DropsTheBatchOnce(HttpStatusCode status)
        {
            FakeHandler handler = new FakeHandler(status);
            (ApiLogShipper shipper, List<string> reports) = Create(Options(), handler);
            shipper.Accept(Log(MessageType.Error, "bad"));

            Assert.Equal(ApiLogShipper.FlushOutcome.Discarded, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(0, shipper.queuedCount);
            Assert.Equal(0, shipper.consecutiveFailures);
            string report = Assert.Single(reports);
            Assert.Contains("bad", report, StringComparison.Ordinal);
            Assert.DoesNotContain(Key, report, StringComparison.Ordinal);
        }

        [Fact]
        public async Task BadRequest_LargeBatch_WritesABoundedSummary()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.BadRequest);
            (ApiLogShipper shipper, List<string> reports) = Create(Options(), handler);
            shipper.Accept(Log(MessageType.Error, new string('a', 12000)));

            Assert.Equal(ApiLogShipper.FlushOutcome.Discarded, await shipper.FlushOnceAsync(CancellationToken.None));
            string report = Assert.Single(reports);
            Assert.Contains("1 log entries", report, StringComparison.Ordinal);
            Assert.Contains("chars total", report, StringComparison.Ordinal);
            Assert.True(report.Length < 2000, "The report must stay bounded.");
        }

        [Fact]
        public async Task Cancellation_DuringPost_KeepsTheBatchAndThrows()
        {
            FakeHandler handler = new FakeHandler(async (request, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            ApiLogShipperOptions options = Options();
            options.postTimeout = TimeSpan.FromSeconds(30);
            (ApiLogShipper shipper, _) = Create(options, handler);
            shipper.Accept(Log(MessageType.Error, "x"));
            using CancellationTokenSource cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => shipper.FlushOnceAsync(cancel.Token));
            Assert.Equal(1, shipper.queuedCount);
        }

        [Fact]
        public async Task Flush_PostsTheWireShapeWithKeyHeader_AndBatches()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            ApiLogShipperOptions options = Options();
            options.batchSize = 2;
            (ApiLogShipper shipper, _) = Create(options, handler);
            shipper.Accept(Log(MessageType.Informational, "one"));
            shipper.Accept(Log(MessageType.Error, "two"));
            shipper.Accept(Log(MessageType.Warning, "three"));

            Assert.Equal(ApiLogShipper.FlushOutcome.Sent, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(1, shipper.queuedCount);

            HttpRequestMessage request = Assert.Single(handler.Requests);
            Assert.Equal(BaseUrl + "/api/client/logs", request.RequestUri!.ToString());
            Assert.Equal(Key, request.Headers.GetValues(ApiLogShipper.ApiKeyHeader).Single());
            JsonElement first = handler.Bodies.Single().RootElement.GetProperty("logs")[0];
            Assert.Equal("Informational", first.GetProperty("level").GetString());
            Assert.Equal("one", first.GetProperty(AaDuplicateLiteral1).GetString());
            Assert.Equal("Test.Op:1", first.GetProperty("operation").GetString());
            Assert.Equal("2026-12-15T01:02:03.0000000Z", first.GetProperty("timestamp").GetString());
        }

        [Fact]
        public async Task FullQueue_DropsOldest_AndReportsTheCountAfterRecovery()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            ApiLogShipperOptions options = Options();
            options.capacity = 3;
            (ApiLogShipper shipper, _) = Create(options, handler);
            for (int i = 0; i < 5; i++)
            {
                shipper.Accept(Log(MessageType.Informational, "line " + i));
            }
            Assert.Equal(3, shipper.queuedCount);

            await shipper.FlushOnceAsync(CancellationToken.None);
            Assert.Equal(new[] { "line 2", "line 3", "line 4" }, handler.Messages());

            await shipper.FlushOnceAsync(CancellationToken.None);
            Assert.Contains(handler.Messages(), m => m.Contains("dropped 2 log entries", StringComparison.Ordinal));
        }

        [Fact]
        public async Task LongMessage_IsClipped()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            (ApiLogShipper shipper, _) = Create(Options(), handler);
            shipper.Accept(Log(MessageType.Error, new string('a', 12000)));
            await shipper.FlushOnceAsync(CancellationToken.None);
            Assert.Equal(ApiLogShipperOptions.MaxMessageLength, handler.Messages()[0].Length);
        }

        [Fact]
        public async Task NetworkErrorAndTimeout_AreRetried()
        {
            int calls = 0;
            FakeHandler handler = new FakeHandler(async (request, token) =>
            {
                int call = Interlocked.Increment(ref calls);
                if (call == 1)
                {
                    throw new HttpRequestException("connection refused");
                }
                if (call == 2)
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            (ApiLogShipper shipper, List<string> reports) = Create(Options(), handler);
            shipper.Accept(Log(MessageType.Error, "x"));

            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Contains(reports, r => r.Contains("timed out", StringComparison.Ordinal));
            Assert.Equal(1, shipper.queuedCount);
            Assert.Equal(ApiLogShipper.FlushOutcome.Sent, await shipper.FlushOnceAsync(CancellationToken.None));
        }

        [Fact]
        public async Task OperationScope_IsSentAsTheOperation()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            (ApiLogShipper shipper, _) = Create(Options(), handler);
            LogMessage log;
            using (LogStoreCapture capture = LogStoreCapture.Start())
            using (LogMessage.OperationScope("nightly-sync"))
            {
                LogMessage.Warning("scoped " + Guid.NewGuid());
                log = Assert.Single(capture.Entries);
            }
            shipper.Accept(log);
            await shipper.FlushOnceAsync(CancellationToken.None);
            JsonElement line = handler.Bodies.Single().RootElement.GetProperty("logs")[0];
            Assert.Equal("nightly-sync", line.GetProperty("operation").GetString());
        }

        [Fact]
        public void OperationScope_RejectsEmpty()
        {
            Assert.Throws<ArgumentException>(() => LogMessage.OperationScope(""));
        }

        [Fact]
        public void Options_MissingBaseUrlOrKey_FailFast()
        {
            Assert.Throws<ArgumentException>(() => new ApiLogShipper(new ApiLogShipperOptions("", Key)));
            Assert.Throws<ArgumentException>(() => new ApiLogShipper(new ApiLogShipperOptions("not a url", Key)));
            Assert.Throws<ArgumentException>(() => new ApiLogShipper(new ApiLogShipperOptions(BaseUrl, " ")));
            Assert.Throws<ArgumentException>(() => new ApiLogShipper(new ApiLogShipperOptions(BaseUrl, Key) { batchSize = 501 }));
            Assert.Throws<ArgumentException>(() => new ApiLogShipper(new ApiLogShipperOptions(BaseUrl, Key) { capacity = 0 }));
        }

        [Fact]
        public async Task Redact_IsAppliedBeforeSend_AndAThrowingRedactorWithholdsTheText()
        {
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            ApiLogShipperOptions options = Options();
            options.Redact = text => text.Contains("boom", StringComparison.Ordinal) ? throw new InvalidOperationException("x") : text.Replace("secret", "***", StringComparison.Ordinal);
            (ApiLogShipper shipper, List<string> reports) = Create(options, handler);
            shipper.Accept(Log(MessageType.Error, "token secret here"));
            shipper.Accept(Log(MessageType.Error, "boom secret"));

            await shipper.FlushOnceAsync(CancellationToken.None);
            List<string> sent = handler.Messages();
            Assert.Equal("token *** here", sent[0]);
            Assert.DoesNotContain("secret", sent[1], StringComparison.Ordinal);
            Assert.Single(reports);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        [InlineData(HttpStatusCode.RequestTimeout)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        public async Task Retryable_KeepsTheBatchInFront_AndBacksOff(HttpStatusCode status)
        {
            int calls = 0;
            FakeHandler handler = new FakeHandler((request, token) => Task.FromResult(new HttpResponseMessage(Interlocked.Increment(ref calls) <= 3 ? status : HttpStatusCode.OK)));
            ApiLogShipperOptions options = Options();
            (ApiLogShipper shipper, _) = Create(options, handler);
            shipper.Accept(Log(MessageType.Error, "first"));
            shipper.Accept(Log(MessageType.Error, "second"));

            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(TimeSpan.FromMilliseconds(10), shipper.NextRetryDelay());
            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(TimeSpan.FromMilliseconds(20), shipper.NextRetryDelay());
            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(TimeSpan.FromMilliseconds(40), shipper.NextRetryDelay());
            Assert.Equal(ApiLogShipper.FlushOutcome.Sent, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(options.flushInterval, shipper.NextRetryDelay());
            Assert.Equal(0, shipper.queuedCount);
            JsonElement logs = handler.Bodies.Last().RootElement.GetProperty("logs");
            Assert.Equal("first", logs[0].GetProperty(AaDuplicateLiteral1).GetString());
            Assert.Equal("second", logs[1].GetProperty(AaDuplicateLiteral1).GetString());
        }

        [Fact]
        public async Task StartAndStop_ShipsLiveLogs_NeverQueuesItsOwnFlow_AndFlushesOnStop()
        {
            string marker = Guid.NewGuid().ToString("N");
            FakeHandler handler = new FakeHandler((request, token) =>
            {
                // Logged on the shipping flow (as an HttpClient handler would): must never be queued.
                LogMessage.Warning("handler-noise " + marker);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            });
            ApiLogShipperOptions options = Options();
            options.flushInterval = TimeSpan.FromMinutes(5);
            (ApiLogShipper shipper, _) = Create(options, handler);
            shipper.Start(CancellationToken.None);

            LogMessage.Error("live " + marker);
            await shipper.StopAsync(TimeSpan.FromSeconds(5));
            LogMessage.Error("after stop " + marker);

            List<string> mine = handler.Messages().Where(m => m.Contains(marker, StringComparison.Ordinal)).ToList();
            Assert.Equal(new[] { "live " + marker }, mine);
        }

        [Fact]
        public async Task Start_FlushesEarlyWhenABatchIsFull()
        {
            string marker = Guid.NewGuid().ToString("N");
            FakeHandler handler = new FakeHandler((request, token) =>
            {
                // Logged on the background send loop: must never be queued.
                LogMessage.Warning("loop-noise " + marker);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            });
            ApiLogShipperOptions options = Options();
            options.flushInterval = TimeSpan.FromMinutes(5);
            options.batchSize = 3;
            (ApiLogShipper shipper, _) = Create(options, handler);
            shipper.Start(CancellationToken.None);
            for (int i = 0; i < 3; i++)
            {
                LogMessage.Error("early " + i + " " + marker);
            }
            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (!handler.Messages().Any(m => m.Contains(marker, StringComparison.Ordinal)) && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }
            Assert.Contains(handler.Messages(), m => m.Contains(marker, StringComparison.Ordinal));
            await shipper.StopAsync(TimeSpan.FromSeconds(1));
            Assert.DoesNotContain(handler.Messages(), m => m.Contains("loop-noise", StringComparison.Ordinal));
        }

        [Fact]
        public void Start_Twice_Throws()
        {
            (ApiLogShipper shipper, _) = Create(Options(), new FakeHandler(HttpStatusCode.OK));
            shipper.Start(CancellationToken.None);
            Assert.Throws<InvalidOperationException>(() => shipper.Start(CancellationToken.None));
            shipper.Dispose();
        }

        [Fact]
        public async Task Stop_WhenTheApiHangs_EndsWithinTheBudget()
        {
            FakeHandler handler = new FakeHandler(async (request, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            ApiLogShipperOptions options = Options();
            options.postTimeout = TimeSpan.FromSeconds(30);
            (ApiLogShipper shipper, List<string> reports) = Create(options, handler);
            shipper.Start(CancellationToken.None);
            shipper.Accept(Log(MessageType.Error, "stuck"));

            Task stop = shipper.StopAsync(TimeSpan.FromMilliseconds(200));
            Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(TimeSpan.FromSeconds(10))));
            await stop;
            Assert.Contains(reports, r => r.Contains("not sent", StringComparison.Ordinal));
        }

        [Fact]
        public async Task Stop_WhenTheSendLoopDoesNotStop_EndsWithinTheBudget()
        {
            using ManualResetEventSlim entered = new ManualResetEventSlim(false);
            using ManualResetEventSlim release = new ManualResetEventSlim(false);
            ApiLogShipperOptions options = Options();
            options.Redact = text =>
            {
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(10));
                return text;
            };
            (ApiLogShipper shipper, List<string> reports) = Create(options, new FakeHandler(HttpStatusCode.OK));
            shipper.Start(CancellationToken.None);
            shipper.Accept(Log(MessageType.Error, "stuck in redact"));
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)), "The send loop did not reach the redactor.");

            Task stop = shipper.StopAsync(TimeSpan.FromMilliseconds(200));
            Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(TimeSpan.FromSeconds(10))));
            await stop;
            release.Set();
            Assert.Contains(reports, r => r.Contains("did not stop", StringComparison.Ordinal));
        }

        [Fact]
        public async Task Throttle_SuppressesRepeats_AndShipsItsSummary()
        {
            DateTime now = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
            LogStoreThrottle throttle = new LogStoreThrottle(TimeSpan.FromMinutes(10), () => now);
            FakeHandler handler = new FakeHandler(HttpStatusCode.OK);
            (ApiLogShipper shipper, _) = Create(Options(), handler, throttle);
            for (int i = 0; i < 8; i++)
            {
                shipper.Accept(Log(MessageType.Warning, "same"));
            }
            Assert.Equal(LogStoreThrottle.MaxIdenticalPerWindow, shipper.queuedCount);

            now = now.AddMinutes(11);
            await shipper.FlushOnceAsync(CancellationToken.None);
            Assert.Contains(handler.Messages(), m => m.Contains("3 similar Warning", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task Unauthorized_ReportsCriticalOnce_KeepsTheBatch_AndUsesMaxBackoff(HttpStatusCode status)
        {
            FakeHandler handler = new FakeHandler(status);
            ApiLogShipperOptions options = Options();
            (ApiLogShipper shipper, List<string> reports) = Create(options, handler);
            shipper.Accept(Log(MessageType.Error, "keep me"));

            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(ApiLogShipper.FlushOutcome.Retry, await shipper.FlushOnceAsync(CancellationToken.None));
            Assert.Equal(1, shipper.queuedCount);
            Assert.Equal(options.backoffMax, shipper.NextRetryDelay());
            string report = Assert.Single(reports);
            Assert.Contains("Critical", report, StringComparison.Ordinal);
            Assert.DoesNotContain(Key, report, StringComparison.Ordinal);
        }

        private static (ApiLogShipper Shipper, List<string> Reports) Create(ApiLogShipperOptions options, FakeHandler handler, LogStoreThrottle? throttle = null)
        {
            List<string> reports = new List<string>();
            LogStoreThrottle used = throttle == null ? new LogStoreThrottle() : throttle;
            ApiLogShipper shipper = new ApiLogShipper(options, new HttpClient(handler), true, used, line => { lock (reports) { reports.Add(line); } });
            return (shipper, reports);
        }

        private static LogMessage Log(MessageType type, string message, string category = "Cat")
        {
            return new LogMessage
            {
                messageType = type,
                Message = message,
                Category = category,
                LocalOperationName = "Test.Op:1",
                timeStamp = new DateTime(2026, 12, 15, 1, 2, 3, DateTimeKind.Utc),
            };
        }

        private static ApiLogShipperOptions Options()
        {
            return new ApiLogShipperOptions(BaseUrl, Key)
            {
                flushInterval = TimeSpan.FromMilliseconds(50),
                postTimeout = TimeSpan.FromMilliseconds(500),
                backoffBase = TimeSpan.FromMilliseconds(10),
                backoffMax = TimeSpan.FromMilliseconds(80),
            };
        }

        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

            internal FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
            {
                _respond = respond;
            }

            internal FakeHandler(HttpStatusCode status)
                : this((request, token) => Task.FromResult(new HttpResponseMessage(status)))
            {
            }

            internal ConcurrentQueue<JsonDocument> Bodies { get; } = new ConcurrentQueue<JsonDocument>();

            internal ConcurrentQueue<HttpRequestMessage> Requests { get; } = new ConcurrentQueue<HttpRequestMessage>();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Enqueue(request);
                string body = await request.Content!.ReadAsStringAsync(cancellationToken);
                Bodies.Enqueue(JsonDocument.Parse(body));
                return await _respond(request, cancellationToken);
            }

            internal List<string> Messages()
            {
                return Bodies.SelectMany(b => b.RootElement.GetProperty("logs").EnumerateArray()).Select(l => l.GetProperty("message").GetString()!).ToList();
            }
        }
    }
}
