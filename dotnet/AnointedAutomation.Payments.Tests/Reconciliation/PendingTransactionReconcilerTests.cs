// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;
using AnointedAutomation.Payments.Reconciliation;
using AnointedAutomation.Payments.Transactions;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Reconciliation
{
    /// <summary>
    /// Proves the pending transaction reconciler: provider answers move attempts through the lifecycle, expiry
    /// happens only after a query, mismatches and unknown answers change nothing, failures are counted and the loop
    /// stays bounded and keyset-paged.
    /// </summary>
    public class PendingTransactionReconcilerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Proves two sources for the same provider are rejected at construction.
        /// </summary>
        [Fact]
        public void Ctor_DuplicateProviderSources_Throws()
        {
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore();
            ProviderStatusSnapshot snapshot = new ProviderStatusSnapshot(ProviderPaymentState.Unknown, null, null, null, null);
            FakePaymentStatusSource first = FakePaymentStatusSource.Fixed(PaymentProvider.Stripe, snapshot);
            FakePaymentStatusSource second = FakePaymentStatusSource.Fixed(PaymentProvider.Stripe, snapshot);
            ReconcilerOptions options = new ReconcilerOptions(10, TimeSpan.FromSeconds(5), 1);

            Assert.Throws<ArgumentException>(
                () => new PendingTransactionReconciler(store, new[] { first, second }, options));
        }

        /// <summary>
        /// Proves a lost optimistic concurrency race is counted as a conflict and the stored record is not
        /// overwritten.
        /// </summary>
        [Fact]
        public async Task Run_ConcurrentUpdate_CountsConflictAndDoesNotOverwrite()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            store.SimulateConcurrentUpdate = true;
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 1000, "USD", null));

            using LogStoreCapture capture = LogStoreCapture.Start();
            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            GatewayTransaction stored = store.Find(row.InternalReference)!;
            Assert.Equal(GatewayTransactionState.Pending, stored.State);
            Assert.Equal(2, stored.Version);
            Assert.Equal(1, report.Conflicts);
            Assert.Contains(capture.Entries, entry => entry.messageType == MessageType.Warning);
        }

        /// <summary>
        /// Proves an expired attempt is queried first and a provider success wins over expiry: money taken is never
        /// marked expired.
        /// </summary>
        [Fact]
        public async Task Run_ExpiredButProviderSucceeded_MarksSucceededNotExpired()
        {
            GatewayTransaction row = MakeTransaction(
                "gtx_00000000000000000000000001",
                GatewayTransactionState.Pending,
                expiresAtUtc: Now.AddMinutes(-1));
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 1000, "USD", null));

            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(GatewayTransactionState.Succeeded, store.Find(row.InternalReference)!.State);
            Assert.Equal(1, report.Succeeded);
            Assert.Equal(0, report.Expired);
        }

        /// <summary>
        /// Proves an expired attempt whose provider answer is still pending expires.
        /// </summary>
        [Fact]
        public async Task Run_ExpiredProviderStillPending_MarksExpired()
        {
            GatewayTransaction row = MakeTransaction(
                "gtx_00000000000000000000000001",
                GatewayTransactionState.Pending,
                expiresAtUtc: Now.AddMinutes(-1));
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Accepted, "pi_1", null, null, null));

            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(GatewayTransactionState.Expired, store.Find(row.InternalReference)!.State);
            Assert.Equal(1, report.Expired);
            Assert.Single(source.QueriedReferences);
        }

        /// <summary>
        /// Proves a record whose provider has no source is skipped with an Error log and is never expired blind.
        /// </summary>
        [Fact]
        public async Task Run_NoSourceForProvider_SkipsAndDoesNotExpire()
        {
            GatewayTransaction row = MakeTransaction(
                "gtx_00000000000000000000000001",
                GatewayTransactionState.Pending,
                provider: PaymentProvider.PayPal,
                expiresAtUtc: Now.AddMinutes(-1));
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 1000, "USD", null));

            using LogStoreCapture capture = LogStoreCapture.Start();
            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(1, report.SkippedNoSource);
            Assert.Equal(0, report.Expired);
            Assert.Equal(GatewayTransactionState.Pending, store.Find(row.InternalReference)!.State);
            Assert.Empty(source.QueriedReferences);
            Assert.Contains(capture.Entries, entry => entry.messageType == MessageType.Error);
        }

        /// <summary>
        /// Proves a provider success on a Pending attempt moves it to Succeeded and is counted.
        /// </summary>
        [Fact]
        public async Task Run_PendingProviderSucceeded_MarksSucceeded()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 1000, "USD", null));

            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(GatewayTransactionState.Succeeded, store.Find(row.InternalReference)!.State);
            Assert.Equal(1, report.Succeeded);
            Assert.Equal(1, report.Checked);
            Assert.Equal(1, report.PagesRead);
            Assert.False(report.MoreRemaining);
        }

        /// <summary>
        /// Proves a provider failure moves the attempt to Failed and keeps the provider failure code.
        /// </summary>
        [Fact]
        public async Task Run_ProviderFailed_MarksFailedWithCode()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Failed, "pi_1", null, null, "card_declined"));

            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            GatewayTransaction stored = store.Find(row.InternalReference)!;
            Assert.Equal(GatewayTransactionState.Failed, stored.State);
            Assert.Equal("card_declined", stored.FailureCode);
            Assert.Equal(1, report.Failed);
        }

        /// <summary>
        /// Proves the store is asked for exactly Created and Pending records, so rows in Expired or Succeeded are
        /// never queried.
        /// </summary>
        [Fact]
        public async Task Run_RowsInExpiredOrSucceeded_NeverQueried()
        {
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore()
                .Add(MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Expired, expiresAtUtc: Now.AddMinutes(-5)))
                .Add(MakeTransaction("gtx_00000000000000000000000002", GatewayTransactionState.Succeeded))
                .Add(MakeTransaction("gtx_00000000000000000000000003", GatewayTransactionState.Pending));
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Unknown, null, null, null, null));

            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Single(store.ListCalls);
            GatewayTransactionState[] requested = new GatewayTransactionState[]
            {
                GatewayTransactionState.Created,
                GatewayTransactionState.Pending
            };
            Assert.Equal(requested, store.ListCalls[0].States);
            Assert.Single(source.QueriedReferences);
            Assert.Equal("gtx_00000000000000000000000003", source.QueriedReferences[0]);
            Assert.Equal(1, report.Checked);
        }

        /// <summary>
        /// Proves a source that exceeds the query timeout is counted as an error and the run returns within the
        /// timeout plus a small margin.
        /// </summary>
        [Fact]
        public async Task Run_SourceExceedsTimeout_CountsErrorWithinTimeoutPlusMargin()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            TimeSpan queryTimeout = TimeSpan.FromMilliseconds(50);
            FakePaymentStatusSource source = new FakePaymentStatusSource(
                PaymentProvider.Stripe,
                async (internalReference, externalReference, cancellationToken) =>
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                    return new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 1000, "USD", null);
                });

            ReconcilerOptions options = new ReconcilerOptions(50, queryTimeout, 1);
            PendingTransactionReconciler reconciler = new PendingTransactionReconciler(store, new[] { source }, options);

            Stopwatch stopwatch = Stopwatch.StartNew();
            ReconcileRunReport report = await reconciler.RunOnceAsync(Now, CancellationToken.None);
            stopwatch.Stop();

            Assert.Equal(1, report.Errors);
            Assert.Equal(GatewayTransactionState.Pending, store.Find(row.InternalReference)!.State);
            Assert.True(stopwatch.Elapsed < queryTimeout + TimeSpan.FromSeconds(2));
        }

        /// <summary>
        /// Proves a source that throws is counted as one error and the run goes on to the next row.
        /// </summary>
        [Fact]
        public async Task Run_SourceThrows_CountsErrorAndContinuesToNextRow()
        {
            GatewayTransaction first = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            GatewayTransaction second = MakeTransaction("gtx_00000000000000000000000002", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(first).Add(second);
            FakePaymentStatusSource source = new FakePaymentStatusSource(
                PaymentProvider.Stripe,
                (internalReference, externalReference, cancellationToken) =>
                {
                    if (string.Equals(internalReference, first.InternalReference, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("provider unreachable");
                    }

                    return Task.FromResult(new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_2", 1000, "USD", null));
                });

            using LogStoreCapture capture = LogStoreCapture.Start();
            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(1, report.Errors);
            Assert.Equal(1, report.Succeeded);
            Assert.Equal(GatewayTransactionState.Pending, store.Find(first.InternalReference)!.State);
            Assert.Equal(GatewayTransactionState.Succeeded, store.Find(second.InternalReference)!.State);
            Assert.Contains(capture.Entries, entry =>
                entry.messageType == MessageType.Error
                && entry.StructuredProperties != null
                && entry.StructuredProperties.ContainsKey("internalReference")
                && entry.StructuredProperties.ContainsKey("provider"));
        }

        /// <summary>
        /// Proves a success with a different amount is not applied, counted as a mismatch, logged at Error and leaves
        /// the record unchanged.
        /// </summary>
        [Fact]
        public async Task Run_SucceededWithWrongAmount_UnchangedAndCountsMismatch()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Succeeded, "pi_1", 999, "USD", null));

            using LogStoreCapture capture = LogStoreCapture.Start();
            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(GatewayTransactionState.Pending, store.Find(row.InternalReference)!.State);
            Assert.Equal(1, row.Version);
            Assert.Equal(1, report.AmountMismatches);
            Assert.Equal(1, report.Unchanged);
            Assert.Equal(0, report.Succeeded);
            Assert.Contains(capture.Entries, entry =>
                entry.messageType == MessageType.Error
                && entry.StructuredProperties != null
                && entry.StructuredProperties.ContainsKey("internalReference")
                && entry.StructuredProperties.ContainsKey("provider"));
        }

        /// <summary>
        /// Proves three full pages with a two-page limit read two keyset pages and set MoreRemaining, never loading
        /// all rows at once.
        /// </summary>
        [Fact]
        public async Task Run_ThreePagesWithMaxTwo_ReadsTwoPagesAndSetsMoreRemaining()
        {
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore();
            string[] references =
            {
                "gtx_00000000000000000000000001",
                "gtx_00000000000000000000000002",
                "gtx_00000000000000000000000003",
                "gtx_00000000000000000000000004",
                "gtx_00000000000000000000000005",
                "gtx_00000000000000000000000006"
            };
            foreach (string reference in references)
            {
                store.Add(MakeTransaction(reference, GatewayTransactionState.Pending));
            }

            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Unknown, null, null, null, null));
            ReconcilerOptions options = new ReconcilerOptions(2, TimeSpan.FromSeconds(5), 2);
            PendingTransactionReconciler reconciler = new PendingTransactionReconciler(store, new[] { source }, options);

            ReconcileRunReport report = await reconciler.RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(2, report.PagesRead);
            Assert.Equal(4, report.Checked);
            Assert.True(report.MoreRemaining);
            Assert.Equal(2, store.ListCalls.Count);
            Assert.Null(store.ListCalls[0].Cursor);
            Assert.Equal(references[1], store.ListCalls[1].Cursor);
            Assert.All(store.ListCalls, call => Assert.Equal(2, call.PageSize));
        }

        /// <summary>
        /// Proves an Unknown provider answer changes nothing, counts as unchanged and logs a Warning.
        /// </summary>
        [Fact]
        public async Task Run_UnknownAnswer_Unchanged()
        {
            GatewayTransaction row = MakeTransaction("gtx_00000000000000000000000001", GatewayTransactionState.Pending);
            FakeGatewayTransactionStore store = new FakeGatewayTransactionStore().Add(row);
            FakePaymentStatusSource source = FakePaymentStatusSource.Fixed(
                PaymentProvider.Stripe,
                new ProviderStatusSnapshot(ProviderPaymentState.Unknown, null, null, null, null));

            using LogStoreCapture capture = LogStoreCapture.Start();
            ReconcileRunReport report = await Reconcile(store, source).RunOnceAsync(Now, CancellationToken.None);

            Assert.Equal(GatewayTransactionState.Pending, store.Find(row.InternalReference)!.State);
            Assert.Equal(1, report.Unchanged);
            Assert.Contains(capture.Entries, entry => entry.messageType == MessageType.Warning);
        }

        private static GatewayTransaction MakeTransaction(
            string reference,
            GatewayTransactionState state,
            PaymentProvider provider = PaymentProvider.Stripe,
            DateTime? expiresAtUtc = null,
            long amount = 1000,
            string currency = "USD",
            string? externalReference = null)
        {
            return new GatewayTransaction(
                reference,
                externalReference,
                provider,
                amount,
                0,
                currency,
                state,
                Now.AddHours(-1),
                Now.AddHours(-1),
                expiresAtUtc.HasValue ? expiresAtUtc.Value : Now.AddMinutes(30),
                null,
                null,
                1,
                new Dictionary<string, string>());
        }

        private static PendingTransactionReconciler Reconcile(
            IGatewayTransactionStore store,
            IPaymentStatusSource source)
        {
            ReconcilerOptions options = new ReconcilerOptions(50, TimeSpan.FromSeconds(5), 10);
            return new PendingTransactionReconciler(store, new[] { source }, options);
        }
    }
}
