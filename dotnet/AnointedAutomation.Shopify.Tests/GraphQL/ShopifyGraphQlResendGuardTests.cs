// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.GraphQL
{
    /// <summary>The resend veto (issue 683, point 2): the consumer can refuse a resend, never allow one the policy forbids.</summary>
    public class ShopifyGraphQlResendGuardTests
    {
        private const string Applied = "{\"data\":{\"refundCreate\":{\"userErrors\":[]}}}";

        private static ShopifyGraphQlRequest Keyed() => new ShopifyGraphQlRequest(Bodies.KeyedMutation,
            new Dictionary<string, object?> { [ShopifyIdempotency.KeyVariable] = "k1" });

        private static ShopifyGraphQlRequest Query() => new ShopifyGraphQlRequest(Bodies.Query, null);

        [Fact]
        public async Task KeyedMutation_ServerError_VetoedIsIndeterminateAndNotResent()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => false);
            h.ResendGuard = guard;
            h.Handler.Json(HttpStatusCode.InternalServerError, "{\"oops\":1}").Json(HttpStatusCode.OK, Applied);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Keyed(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, r.Outcome);
            Assert.Equal(500, r.StatusCode);
            Assert.Equal("{\"oops\":1}", r.Body);
            Assert.Contains("vetoed", r.Reason);
            Assert.Single(h.Handler.Requests);
            Assert.Equal(ShopifyResendReason.UnknownOutcome, Assert.Single(guard.Asked).Reason);
        }

        [Fact]
        public async Task KeyedMutation_NetworkFailure_VetoedIsIndeterminate()
        {
            Harness h = new Harness();
            h.ResendGuard = new RecordingResendGuard((request, reason) => false);
            h.Handler.Throw(new HttpRequestException("drop")).Json(HttpStatusCode.OK, Applied);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Keyed(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, r.Outcome);
            Assert.IsType<HttpRequestException>(r.Error);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task KeyedMutation_SendAsync_VetoedThrowsIndeterminate()
        {
            Harness h = new Harness();
            h.ResendGuard = new RecordingResendGuard((request, reason) => false);
            h.Handler.Json(HttpStatusCode.BadGateway, "{}");
            ShopifyGraphQlException ex = await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().SendAsync(Keyed(), CancellationToken.None));
            Assert.Equal(ShopifyCallOutcome.Indeterminate, ex.Outcome);
            Assert.Equal(502, ex.StatusCode);
        }

        [Fact]
        public async Task KeyedMutation_AllowedGuard_ResendsAsBefore()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => true);
            h.ResendGuard = guard;
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, Applied);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Keyed(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Equal(2, h.Handler.Requests.Count);
            Assert.Single(guard.Asked);
        }

        [Fact]
        public async Task NoGuard_KeyedMutationResentAsBefore()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, Applied);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Keyed(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Equal(2, h.Handler.Requests.Count);
        }

        [Fact]
        public async Task GuardIsNotAskedForAnUnkeyedMutation_PolicyAlreadyStops()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => true);
            h.ResendGuard = guard;
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, "{}");
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(new ShopifyGraphQlRequest(Bodies.Mutation, null), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, r.Outcome);
            Assert.Empty(guard.Asked);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task Guard_CanVetoByOperation_OnlyTheVetoedOneStops()
        {
            Harness h = new Harness();
            h.ResendGuard = new RecordingResendGuard((request, reason) => !string.Equals(request.OperationName, "RefundCreate", StringComparison.Ordinal));
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, Bodies.Ok);
            Assert.Equal(ShopifyCallOutcome.Answered, (await h.Client().SendFinalAsync(Query(), CancellationToken.None)).Outcome);
            Assert.Equal(2, h.Handler.Requests.Count);

            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, Applied);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, (await h.Client().SendFinalAsync(Keyed(), CancellationToken.None)).Outcome);
            Assert.Equal(3, h.Handler.Requests.Count);
        }

        [Fact]
        public async Task Query_ServerError_VetoedFailsNotIndeterminate()
        {
            Harness h = new Harness();
            h.ResendGuard = new RecordingResendGuard((request, reason) => false);
            h.Handler.Json(HttpStatusCode.InternalServerError, "{}").Json(HttpStatusCode.OK, Bodies.Ok);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(500, r.StatusCode);
            Assert.Contains("vetoed", r.Reason);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task Http429_VetoedFailsAndReasonIsRateLimited()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => false);
            h.ResendGuard = guard;
            h.Handler.Json((HttpStatusCode)429, "{}").Json(HttpStatusCode.OK, Bodies.Ok);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(new ShopifyGraphQlRequest(Bodies.Mutation, null), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.Equal(429, r.StatusCode);
            Assert.Equal(ShopifyResendReason.RateLimited, Assert.Single(guard.Asked).Reason);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task Throttled_VetoedFailsAndReasonIsThrottled()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => false);
            h.ResendGuard = guard;
            h.Handler.Json(HttpStatusCode.OK, Bodies.Throttled).Json(HttpStatusCode.OK, Bodies.Ok);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(Query(), CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Failed, r.Outcome);
            Assert.True(r.Throttled);
            Assert.Equal(ShopifyResendReason.Throttled, Assert.Single(guard.Asked).Reason);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task Guard_IsNotAskedWhenTheAnswerIsAccepted()
        {
            Harness h = new Harness();
            RecordingResendGuard guard = new RecordingResendGuard((request, reason) => false);
            h.ResendGuard = guard;
            h.Handler.Json(HttpStatusCode.OK, Bodies.Ok);
            Assert.Equal(ShopifyCallOutcome.Answered, (await h.Client().SendFinalAsync(Query(), CancellationToken.None)).Outcome);
            Assert.Empty(guard.Asked);
        }
    }
}
