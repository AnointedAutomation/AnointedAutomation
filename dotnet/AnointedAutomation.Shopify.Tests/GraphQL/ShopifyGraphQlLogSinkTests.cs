// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Shopify.GraphQL;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.GraphQL
{
    /// <summary>Delegated logging (issue 683, point 3): with a sink the client writes no LogMessage row of its own.</summary>
    public class ShopifyGraphQlLogSinkTests
    {
        private static ShopifyGraphQlRequest Query() => new ShopifyGraphQlRequest(Bodies.Query, null);

        private static void AssertNoOwnRows(Harness h)
        {
            Assert.DoesNotContain(h.Logger.Entries, e => Assert.IsType<string>(e.Message).StartsWith("Shopify GraphQL", StringComparison.Ordinal));
        }

        [Fact]
        public async Task RetryAndGiveUp_GoToTheSink_AndNotToLogMessage()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.InternalServerError, "{\"body\":\"x\"}");
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);

            Assert.Equal(2, sink.Events.Count(e => e.Kind == ShopifyGraphQlLogKind.Retry));
            ShopifyGraphQlLogEvent gaveUp = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.GaveUp);
            Assert.Equal(MessageType.Error, gaveUp.Level);
            Assert.Equal("ShopName", gaveUp.Operation);
            Assert.Equal(500, gaveUp.StatusCode);
            Assert.Equal("{\"body\":\"x\"}", gaveUp.BodySnippet);
            Assert.Contains("HTTP 500", gaveUp.Message);
            Assert.All(sink.Events.Where(e => e.Kind == ShopifyGraphQlLogKind.Retry), e => Assert.Equal(MessageType.Warning, e.Level));
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task IndeterminateOutcome_IsCriticalOnTheSink()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.BadGateway, "{}");
            await h.Client().SendFinalAsync(new ShopifyGraphQlRequest(Bodies.Mutation, null), CancellationToken.None);
            ShopifyGraphQlLogEvent e = Assert.Single(sink.Events);
            Assert.Equal(ShopifyGraphQlLogKind.IndeterminateOutcome, e.Kind);
            Assert.Equal(MessageType.Critical, e.Level);
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task NetworkFailureAndTimeout_CarryTheException()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            HttpRequestException drop = new HttpRequestException("drop");
            TaskCanceledException timeout = new TaskCanceledException("slow");
            h.Handler.Throw(drop).Throw(timeout).Json(HttpStatusCode.OK, Bodies.Ok);
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            ShopifyGraphQlLogEvent network = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.NetworkFailure);
            Assert.Same(drop, network.Exception);
            Assert.Equal(MessageType.Warning, network.Level);
            ShopifyGraphQlLogEvent timedOut = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.Timeout);
            Assert.Same(timeout, timedOut.Exception);
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task NonJsonBodies_GoToTheSink()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.OK, "not json");
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Contains(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.NonJsonBody && e.Level == MessageType.Warning && e.Exception != null);
            Assert.Contains(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.NonJsonAnswer && e.Level == MessageType.Error);
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task SnippetIsCapped_AndNeverCarriesTheToken()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.Forbidden, new string('x', 500));
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            ShopifyGraphQlLogEvent gaveUp = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.GaveUp);
            Assert.NotNull(gaveUp.BodySnippet);
            Assert.Equal(ShopifyGraphQlClient.LogSnippetLength + 3, gaveUp.BodySnippet.Length);
            Assert.DoesNotContain(h.Store.Token, gaveUp.Message);
        }

        [Fact]
        public async Task QueryAndMutate_RowsGoToTheSink()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.OK, "{\"data\":{\"shop\":{}},\"errors\":[{\"message\":\"partial\"}]}")
                .Json(HttpStatusCode.OK, "{\"errors\":[{\"message\":\"nope\"}]}")
                .Json(HttpStatusCode.OK, "{\"data\":{\"tagsAdd\":{\"userErrors\":[{\"message\":\"bad tag\"}]}}}");
            await h.Client().QueryAsync(Query(), CancellationToken.None);
            await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().QueryAsync(Query(), CancellationToken.None));
            await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().MutateAsync(new ShopifyGraphQlRequest(Bodies.Mutation, null), "tagsAdd", CancellationToken.None));
            Assert.Contains(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.PartialData && e.Level == MessageType.Warning);
            Assert.Contains(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.QueryFailed && e.Level == MessageType.Error);
            ShopifyGraphQlLogEvent mutation = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.MutationNotApplied);
            Assert.Equal(MessageType.Error, mutation.Level);
            Assert.Contains("bad tag", mutation.Message);
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task SinkSetOnSendAsync_AlsoSilencesTheClient()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.Unauthorized, Bodies.AccessDenied);
            await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().SendAsync(Query(), CancellationToken.None));
            Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.GaveUp);
            AssertNoOwnRows(h);
        }

        [Fact]
        public async Task WithoutASink_TheClientLogsItselfAsBefore()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.Unauthorized, Bodies.AccessDenied);
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Contains(h.Logger.Entries, e => e.messageType == MessageType.Error && Assert.IsType<string>(e.Message).Contains("gave up"));
        }
    }
}
