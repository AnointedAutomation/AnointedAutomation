// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.Shopify.GraphQL;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.GraphQL
{
    /// <summary>Bucket priority and the reserve-within-budget call (issue 683, point 4), on the bucket and through the client.</summary>
    public class ShopifyGraphQlPriorityTests
    {
        private static readonly TimeSpan Cap = TimeSpan.FromSeconds(30);
        private static readonly DateTimeOffset T0 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Background_QueuesBehindInteractiveReservations()
        {
            ShopifyCostBucket b = Known(100);
            Assert.Equal(TimeSpan.Zero, b.Reserve(100, T0, ShopifyBucketPriority.Interactive, Cap));
            Assert.Equal(TimeSpan.FromSeconds(2), b.Reserve(100, T0, ShopifyBucketPriority.Background, Cap));
        }

        [Fact]
        public async Task Client_IndeterminateStoppedByBudget_LogsCriticalToTheSinkAndToLogMessage()
        {
            ShopifyGraphQlRequest keyed = new ShopifyGraphQlRequest(Bodies.KeyedMutation,
                new Dictionary<string, object?> { [ShopifyIdempotency.KeyVariable] = "k1" })
            { MaxPreSendWait = TimeSpan.FromSeconds(1) };

            Harness delegated = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            delegated.LogSink = sink;
            delegated.Handler.Json(HttpStatusCode.InternalServerError, Bodies.Drained);
            ShopifyGraphQlFinalResult r = await delegated.Client().SendFinalAsync(keyed, CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, r.Outcome);
            ShopifyGraphQlLogEvent row = Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.IndeterminateOutcome);
            Assert.Equal(MessageType.Critical, row.Level);
            Assert.Equal(500, row.StatusCode);
            Assert.Contains("UNKNOWN", row.Message);
            Assert.DoesNotContain(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.NotSent);

            Harness own = new Harness();
            own.Handler.Json(HttpStatusCode.InternalServerError, Bodies.Drained);
            await own.Client().SendFinalAsync(keyed, CancellationToken.None);
            Assert.Contains(own.Logger.Entries, e => e.messageType == MessageType.Critical && Assert.IsType<string>(e.Message).Contains("UNKNOWN"));
            Assert.DoesNotContain(own.Logger.Entries, e => Assert.IsType<string>(e.Message).Contains("not sent:"));
        }

        [Fact]
        public async Task Client_Interactive_SkipsTheBackgroundDebt_Background_Waits()
        {
            Harness h = new Harness();
            h.Bucket.Observe(Bodies.Query, Status(1000, 10), false, h.Clock.Now);
            h.Bucket.Reserve(1000, h.Clock.Now, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(30)); // a sweep holds the bucket
            h.Handler.Json(HttpStatusCode.OK, Bodies.Ok).Json(HttpStatusCode.OK, Bodies.Ok);

            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null) { Priority = ShopifyBucketPriority.Interactive }, CancellationToken.None);
            Assert.Empty(h.Delays);

            h.Bucket.Release(1000); // the sweep ends
            h.Bucket.Observe(Bodies.Query, Status(0, 10), false, h.Clock.Now);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            Assert.Contains(TimeSpan.FromMilliseconds(200), h.Delays); // (10 - 0) / 50 per second
        }

        [Fact]
        public async Task Client_NoBudget_BehavesAsBefore()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.OkDrained).Json(HttpStatusCode.OK, Bodies.Ok);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            Assert.Contains(TimeSpan.FromSeconds(2), h.Delays);
        }

        [Fact]
        public async Task Client_NotSentAfterAnUnknownOutcome_IsIndeterminateForAMutation_NotSentForAQuery()
        {
            Harness mutation = new Harness();
            mutation.Handler.Json(HttpStatusCode.InternalServerError, Bodies.Drained);
            ShopifyGraphQlRequest keyed = new ShopifyGraphQlRequest(Bodies.KeyedMutation,
                new Dictionary<string, object?> { [ShopifyIdempotency.KeyVariable] = "k1" })
            { MaxPreSendWait = TimeSpan.FromSeconds(1) };
            // Round 1 is sent (bucket unknown) and meets a 500; round 2 would need 2 s of bucket, over the 1 s budget.
            ShopifyGraphQlFinalResult m = await mutation.Client().SendFinalAsync(keyed, CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Indeterminate, m.Outcome);
            Assert.Equal(500, m.StatusCode);
            Assert.Equal(Bodies.Drained, m.Body);
            Assert.NotNull(m.RetryNotBefore);
            Assert.Equal(1, m.Attempts);
            Assert.Single(mutation.Handler.Requests);

            Harness query = new Harness();
            query.Handler.Json(HttpStatusCode.InternalServerError, Bodies.Drained);
            ShopifyGraphQlFinalResult q = await query.Client().SendFinalAsync(
                new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.FromSeconds(1) }, CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.NotSent, q.Outcome);
            Assert.Equal(500, q.StatusCode);
            Assert.Single(query.Handler.Requests);
        }

        [Fact]
        public async Task Client_NotSent_LogsAWarningRowToTheSink()
        {
            Harness h = new Harness();
            RecordingLogSink sink = new RecordingLogSink();
            h.LogSink = sink;
            h.Handler.Json(HttpStatusCode.OK, Bodies.OkDrained);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            await h.Client().SendFinalAsync(new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.Zero }, CancellationToken.None);
            Assert.Single(sink.Events, e => e.Kind == ShopifyGraphQlLogKind.NotSent && string.Equals(e.Operation, "ShopName", StringComparison.Ordinal));
        }

        [Fact]
        public async Task Client_OverBudget_IsNotSent_AndHoldsNothing()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.OkDrained).Json(HttpStatusCode.OK, Bodies.Ok);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None); // learns the bucket: 0 left, the query costs 100

            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(
                new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.FromSeconds(1) }, CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.NotSent, r.Outcome);
            Assert.Equal(0, r.StatusCode);
            Assert.Null(r.Body);
            Assert.Equal(0, r.Attempts);
            Assert.Equal(h.Clock.Now.AddSeconds(2), r.RetryNotBefore);
            Assert.Single(h.Handler.Requests);
            Assert.Equal(0, h.Bucket.PendingCost);
        }

        [Fact]
        public async Task Client_OverBudget_SendAsyncThrowsNotSentWithRetryTime()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.OkDrained);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            ShopifyGraphQlException ex = await Assert.ThrowsAsync<ShopifyGraphQlException>(() => h.Client().SendAsync(
                new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.Zero }, CancellationToken.None));
            Assert.Equal(ShopifyCallOutcome.NotSent, ex.Outcome);
            Assert.Equal(h.Clock.Now.AddSeconds(2), ex.RetryNotBefore);
            Assert.Single(h.Handler.Requests);
        }

        [Fact]
        public async Task Client_ReleasesWithTheRequestPriority()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.Ok).Json(HttpStatusCode.OK, Bodies.Ok);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null) { Priority = ShopifyBucketPriority.Interactive }, CancellationToken.None);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            Assert.Equal(0, h.Bucket.PendingCost);
        }

        [Fact]
        public async Task Client_WithinBudget_WaitsAndSends()
        {
            Harness h = new Harness();
            h.Handler.Json(HttpStatusCode.OK, Bodies.OkDrained).Json(HttpStatusCode.OK, Bodies.Ok);
            await h.Client().SendAsync(new ShopifyGraphQlRequest(Bodies.Query, null), CancellationToken.None);
            ShopifyGraphQlFinalResult r = await h.Client().SendFinalAsync(
                new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.FromSeconds(5) }, CancellationToken.None);
            Assert.Equal(ShopifyCallOutcome.Answered, r.Outcome);
            Assert.Contains(TimeSpan.FromSeconds(2), h.Delays);
            Assert.Equal(2, h.Handler.Requests.Count);
            Assert.Equal(0, h.Bucket.PendingCost);
        }

        [Fact]
        public void Interactive_DoesNotWaitBehindBackgroundReservations()
        {
            ShopifyCostBucket b = Known(1000);
            Assert.Equal(TimeSpan.Zero, b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap)); // a sweep drains the bucket
            Assert.Equal(TimeSpan.FromSeconds(20), b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap)); // another sweep call queues
            // The person is paced as if the sweeps' 2000 points of debt were not there.
            Assert.Equal(TimeSpan.Zero, b.Reserve(100, T0, ShopifyBucketPriority.Interactive, Cap));
        }

        [Fact]
        public void Interactive_PaceIsCappedAtTheBucketSize()
        {
            ShopifyCostBucket b = Known(1000);
            b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap);
            b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap);
            b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap); // 3000 points of background debt, bucket size 1000
            Assert.Equal(TimeSpan.FromSeconds(2), b.Reserve(1100, T0, ShopifyBucketPriority.Interactive, Cap)); // (1100 - 1000) / 50
        }

        [Fact]
        public void Interactive_StillWaitsBehindOtherInteractiveReservations()
        {
            ShopifyCostBucket b = Known(100);
            Assert.Equal(TimeSpan.Zero, b.Reserve(100, T0, ShopifyBucketPriority.Interactive, Cap));
            Assert.Equal(TimeSpan.FromSeconds(2), b.Reserve(100, T0, ShopifyBucketPriority.Interactive, Cap));
        }

        [Fact]
        public void Release_UsesTheSamePriority()
        {
            ShopifyCostBucket b = Known(1000);
            b.Reserve(500, T0, ShopifyBucketPriority.Background, Cap);
            b.Reserve(200, T0, ShopifyBucketPriority.Interactive, Cap);
            Assert.Equal(700, b.PendingCost);
            b.Release(200, ShopifyBucketPriority.Interactive);
            Assert.Equal(500, b.PendingCost);
            // The 500 background points are still outstanding, so an interactive caller is still paced without them.
            Assert.Equal(TimeSpan.Zero, b.Reserve(300, T0, ShopifyBucketPriority.Interactive, Cap));
            b.Release(300, ShopifyBucketPriority.Interactive);
            b.Release(500, ShopifyBucketPriority.Background);
            Assert.Equal(0, b.PendingCost);
            b.Release(100);
            Assert.Equal(0, b.PendingCost);
        }

        [Fact]
        public void Request_Defaults_AreBackgroundWithNoBudget_AndNegativeBudgetIsRejected()
        {
            ShopifyGraphQlRequest request = new ShopifyGraphQlRequest(Bodies.Query, null);
            Assert.Equal(ShopifyBucketPriority.Background, request.Priority);
            Assert.Null(request.MaxPreSendWait);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.FromSeconds(-1) });
            Assert.Equal(TimeSpan.Zero, new ShopifyGraphQlRequest(Bodies.Query, null) { MaxPreSendWait = TimeSpan.Zero }.MaxPreSendWait);
        }

        [Fact]
        public void Reserve_WithoutPriority_IsBackground()
        {
            ShopifyCostBucket a = Known(100);
            ShopifyCostBucket b = Known(100);
            Assert.Equal(a.Reserve(100, T0, Cap), b.Reserve(100, T0, ShopifyBucketPriority.Background, Cap));
            Assert.Equal(a.Reserve(100, T0, Cap), b.Reserve(100, T0, ShopifyBucketPriority.Background, Cap));
            Assert.Equal(a.Available(T0), b.Available(T0));
            Assert.Equal(a.PendingCost, b.PendingCost);
        }

        [Fact]
        public void TryReserve_ExactlyTheBudget_Fits()
        {
            ShopifyCostBucket b = Known(0);
            Assert.True(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(2), out DateTimeOffset notBefore));
            Assert.Equal(T0.AddSeconds(2), notBefore);
        }

        [Fact]
        public void TryReserve_Interactive_IgnoresBackgroundDebt()
        {
            ShopifyCostBucket b = Known(1000);
            b.Reserve(1000, T0, ShopifyBucketPriority.Background, Cap);
            Assert.False(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(1), out _));
            Assert.True(b.TryReserve(100, T0, ShopifyBucketPriority.Interactive, TimeSpan.Zero, out _));
        }

        [Fact]
        public void TryReserve_NegativeBudget_Throws()
        {
            ShopifyCostBucket b = Known(100);
            Assert.Throws<ArgumentOutOfRangeException>(() => b.TryReserve(1, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(-1), out _));
        }

        [Fact]
        public void TryReserve_NotBeforeIsNotCappedByTheBudget()
        {
            ShopifyCostBucket b = Known(0);
            Assert.False(b.TryReserve(5000, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(1), out DateTimeOffset notBefore));
            Assert.Equal(T0.AddSeconds(100), notBefore);
        }

        [Fact]
        public void TryReserve_OverBudget_ReservesNothingAndSaysWhenToRetry()
        {
            ShopifyCostBucket b = Known(0);
            Assert.False(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(1), out DateTimeOffset notBefore));
            Assert.Equal(T0.AddSeconds(2), notBefore);
            Assert.Equal(0, b.PendingCost);
            Assert.Equal(0, b.Available(T0));
            // Nothing was held: the next caller sees the same bucket.
            Assert.False(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(1), out DateTimeOffset again));
            Assert.Equal(notBefore, again);
        }

        [Fact]
        public void TryReserve_UnknownBucket_AlwaysFits()
        {
            ShopifyCostBucket b = new ShopifyCostBucket();
            Assert.True(b.TryReserve(5000, T0, ShopifyBucketPriority.Background, TimeSpan.Zero, out DateTimeOffset notBefore));
            Assert.Equal(T0, notBefore);
            Assert.Equal(5000, b.PendingCost);
        }

        [Fact]
        public void TryReserve_WithinBudget_ReservesLikeReserve()
        {
            ShopifyCostBucket b = Known(100);
            Assert.True(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(5), out DateTimeOffset first));
            Assert.Equal(T0, first);
            Assert.Equal(100, b.PendingCost);
            Assert.True(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.FromSeconds(5), out DateTimeOffset second));
            Assert.Equal(T0.AddSeconds(2), second);
            Assert.Equal(200, b.PendingCost);
            Assert.Equal(-100, b.Available(T0));
        }

        [Fact]
        public void TryReserve_ZeroBudget_FitsOnlyWhenPayableNow()
        {
            ShopifyCostBucket b = Known(100);
            Assert.True(b.TryReserve(100, T0, ShopifyBucketPriority.Background, TimeSpan.Zero, out _));
            Assert.False(b.TryReserve(1, T0, ShopifyBucketPriority.Background, TimeSpan.Zero, out _));
        }

        [Fact]
        public void UnknownPriority_IsRejected()
        {
            ShopifyCostBucket b = new ShopifyCostBucket();
            Assert.Throws<ArgumentOutOfRangeException>(() => b.Reserve(1, T0, ShopifyBucketPriority.Unknown, Cap));
            Assert.Throws<ArgumentOutOfRangeException>(() => b.Release(1, ShopifyBucketPriority.Unknown));
            Assert.Throws<ArgumentOutOfRangeException>(() => b.TryReserve(1, T0, ShopifyBucketPriority.Unknown, Cap, out _));
            Assert.Equal(0, b.PendingCost);
        }

        private static ShopifyCostBucket Known(double available)
        {
            ShopifyCostBucket b = new ShopifyCostBucket();
            b.Observe("q", Status(available), false, T0);
            return b;
        }

        private static ShopifyQueryCost Status(double available, double requested = 100) => new ShopifyQueryCost
        {
            RequestedQueryCost = requested,
            HasThrottleStatus = true,
            CurrentlyAvailable = available,
            MaximumAvailable = 1000,
            RestoreRate = 50,
        };
    }
}
