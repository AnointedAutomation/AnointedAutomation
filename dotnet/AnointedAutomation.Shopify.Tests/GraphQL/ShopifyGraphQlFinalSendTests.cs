// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Shopify.GraphQL;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.GraphQL
{
    /// <summary>SendFinalAsync: the final status and body for ANY answer, never a throw for an answer (issue 683, point 1).</summary>
    public class ShopifyGraphQlFinalSendTests
    {

        [Fact]
        public async Task Answered_ReturnsStatusBodyAndEnvelope()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.Ok);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Equal(200, r.StatusCode);
            Assert.Equal(Bodies.Ok, r.Body);
            Assert.NotNull(r.Response);
            Assert.True(r.Response.HasData);
            Assert.Null(r.Reason);
            Assert.False(r.Throttled);
            Assert.Null(r.Error);
            Assert.Equal(1, r.Attempts);
            Assert.Null(r.RetryNotBefore);
        }

        [Fact]
        public async Task ClientError_NonJsonBody_KeepsRawBody()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.Forbidden, "<html>forbidden</html>");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(403, r.StatusCode);
            Assert.Equal("<html>forbidden</html>", r.Body);
            Assert.Null(r.Response);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(403)]
        [InlineData(404)]
        [InlineData(422)]
        public async Task ClientError_ReturnsStatusAndBodyInsteadOfThrowing(int status)
        {
            Harness h = new Harness();
            h.Handler.Json((HttpStatusCode)status, Bodies.AccessDenied);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(status, r.StatusCode);
            Assert.Equal(Bodies.AccessDenied, r.Body);
            Assert.NotNull(r.Response);
            Assert.Contains("HTTP " + status, r.Reason);
            Assert.Contains("Access denied", r.Reason);
            Assert.False(r.Throttled);
            Assert.Equal(1, r.Attempts);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task ClientError_SendAsyncStillThrowsWithoutBody()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.Unauthorized, Bodies.AccessDenied);
            ShopifyGraphQlException ex = await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().SendAsync(Query(), CancellationToken.None));
            Assert.Equal(401, ex.StatusCode);
            Assert.Equal(ShopifyCallOutcome.Failed, ex.Outcome);
            Assert.Null(ex.RetryNotBefore);
        }

        [Fact]
        public async Task Http429_Exhausted_IsNotFlaggedThrottled()
        {
            Harness h = new Harness();
            for (int i = 0; i < 3; i++)
            {
                h.Handler.Json((HttpStatusCode)429, Bodies.Throttled);
            }
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(429, r.StatusCode);
            Assert.False(r.Throttled);
        }

        [Fact]
        public async Task KeyedMutation_NetworkFailure_StillResentByDefault()
        {
            Harness h = new Harness();
            h.Handler.Throw(new HttpRequestException("boom")).Json(HttpStatusCode.OK, "{\"data\":{\"refundCreate\":{\"userErrors\":[]}}}");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(KeyedMutation(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Equal(2, h.Handler.Requests.Count);
        }

        [Fact]
        public async Task LogsLikeSendAsync_WhenNoSinkIsSet()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.InternalServerError, "{}");
            await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Contains(h.Logger.Entries, e => e.messageType == MessageType.Warning && Assert.IsType<string>(e.Message).Contains("retrying"));
            Assert.Contains(h.Logger.Entries, e => e.messageType == MessageType.Error && Assert.IsType<string>(e.Message).Contains("HTTP 500"));
        }

        [Fact]
        public async Task NetworkFailure_Exhausted_ReturnsFailedWithError()
        {
            Harness h = new Harness();
            for (int i = 0; i < 3; i++)
            {
                h.Handler.Throw(new HttpRequestException("boom"));
            }
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(0, r.StatusCode);
            Assert.Null(r.Body);
            Assert.Null(r.Response);
            Assert.IsType<HttpRequestException>(r.Error);
            Assert.Equal(3, r.Attempts);
        }

        [Fact]
        public async Task NullRequest_Throws_AndCancellationIsRethrown()
        {
            Harness h = new Harness();
            dynamic? nullArg = null;
            await Assert.ThrowsAsync<ArgumentNullException>(() => h.Client().SendFinalAsync(nullArg, CancellationToken.None));
            using CancellationTokenSource cts = new CancellationTokenSource();
            await cts.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Client().SendFinalAsync(Query(), cts.Token));
        }

        [Fact]
        public async Task RecoversAfterRetry_ReturnsAnswered()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.BadGateway, "{}").Json(HttpStatusCode.OK, Bodies.Ok);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Equal(2, r.Attempts);
        }

        [Fact]
        public async Task ServerError_Exhausted_ReturnsLastStatusAndBody()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.BadGateway, "{}").Json(HttpStatusCode.ServiceUnavailable, "{\"last\":true}");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(503, r.StatusCode);
            Assert.Equal("{\"last\":true}", r.Body);
            Assert.Equal(3, r.Attempts);
            Assert.Contains("HTTP 503 after 3 attempts", r.Reason);
        }

        [Fact]
        public async Task Success2xxWithNonJsonBody_FailsWithBodyAndParseError()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, "not json");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(200, r.StatusCode);
            Assert.Equal("not json", r.Body);
            Assert.Null(r.Response);
            Assert.Equal("non-JSON body", r.Reason);
            Assert.NotNull(r.Error);
        }

        [Fact]
        public async Task Throttled_Exhausted_ReturnsFinalAnswerAndFlag()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.Throttled).Json(HttpStatusCode.OK, Bodies.Throttled).Json(HttpStatusCode.OK, Bodies.Throttled);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.True(r.Throttled);
            Assert.Equal(200, r.StatusCode);
            Assert.Equal(Bodies.Throttled, r.Body);
            Assert.Contains("THROTTLED after 3 rounds", r.Reason);
            Assert.Equal(3, r.Attempts);
        }

        [Fact]
        public async Task UnkeyedMutation_ServerError_IsIndeterminateWithBody()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.BadGateway, "{\"partial\":1}");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(new ShopifyGraphQlRequest(Bodies.Mutation, null), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, r.Outcome);
            Assert.Equal(502, r.StatusCode);
            Assert.Equal("{\"partial\":1}", r.Body);
            Assert.Single(h.Handler.Requests);
        }

        private static ShopifyGraphQlRequest KeyedMutation() => new ShopifyGraphQlRequest(Bodies.KeyedMutation,
            new Dictionary<string, object?> { [ShopifyIdempotency.KeyVariable] = "k1" });
        private static ShopifyGraphQlRequest Query() => new ShopifyGraphQlRequest(Bodies.Query, null);
    }
}
