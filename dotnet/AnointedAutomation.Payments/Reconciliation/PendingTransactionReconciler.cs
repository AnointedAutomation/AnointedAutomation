// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;
using AnointedAutomation.Payments.Transactions;

namespace AnointedAutomation.Payments.Reconciliation
{
    /// <summary>
    /// One bounded pass over payment attempts that wait on a provider: asks the provider for the real status, applies
    /// it through <see cref="GatewayTransactionLifecycle"/>, and expires attempts past their lifetime. The reconciler
    /// owns no timer and reads no clock; the caller supplies <c>nowUtc</c> and schedules the runs.
    /// </summary>
    public sealed class PendingTransactionReconciler
    {
        private const string InternalReferenceKey = "internalReference";
        private const string ProviderKey = "provider";

        private static readonly IReadOnlyList<GatewayTransactionState> PendingStates =
            new GatewayTransactionState[] { GatewayTransactionState.Created, GatewayTransactionState.Pending };

        private readonly ReconcilerOptions options;
        private readonly Dictionary<PaymentProvider, IPaymentStatusSource> sources;
        private readonly IGatewayTransactionStore store;

        /// <summary>
        /// Creates a reconciler over the given store, status sources and options.
        /// </summary>
        /// <param name="store">The transaction store.</param>
        /// <param name="sources">One status source per provider; no provider may appear twice.</param>
        /// <param name="options">The required tunables.</param>
        /// <exception cref="ArgumentNullException">Any argument is null, or the list or an element is null.</exception>
        /// <exception cref="ArgumentException">Two sources name the same <see cref="PaymentProvider"/>.</exception>
        public PendingTransactionReconciler(
            IGatewayTransactionStore store,
            IReadOnlyList<IPaymentStatusSource> sources,
            ReconcilerOptions options)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(sources);
            ArgumentNullException.ThrowIfNull(options);

            this.store = store;
            this.options = options;
            this.sources = new Dictionary<PaymentProvider, IPaymentStatusSource>();

            foreach (IPaymentStatusSource source in sources)
            {
                if (source == null)
                {
                    throw new ArgumentNullException(nameof(sources), "A status source is null.");
                }

                if (this.sources.ContainsKey(source.Provider))
                {
                    throw new ArgumentException(
                        "Two status sources answer for provider " + source.Provider + ".",
                        nameof(sources));
                }

                this.sources.Add(source.Provider, source);
            }
        }

        /// <summary>
        /// Runs one bounded pass over the <c>Created</c> and <c>Pending</c> attempts, page by page, and returns the
        /// counts of what happened.
        /// </summary>
        /// <param name="nowUtc">The current time in UTC; the library never reads the clock.</param>
        /// <param name="cancellationToken">The cancellation token for the whole run.</param>
        /// <returns>The report of this pass.</returns>
        public async Task<ReconcileRunReport> RunOnceAsync(DateTime nowUtc, CancellationToken cancellationToken)
        {
            ReconcileRunReport report = new ReconcileRunReport();
            string? cursor = null;

            while (report.PagesRead < options.MaxPagesPerRun)
            {
                IReadOnlyList<GatewayTransaction> page =
                    await store.ListByStatesAsync(PendingStates, cursor, options.PageSize, cancellationToken).ConfigureAwait(false);

                report.PagesRead++;

                if (page.Count == 0)
                {
                    break;
                }

                foreach (GatewayTransaction transaction in page)
                {
                    await ProcessRowAsync(transaction, nowUtc, report, cancellationToken).ConfigureAwait(false);
                }

                cursor = page[page.Count - 1].InternalReference;

                if (page.Count < options.PageSize)
                {
                    break;
                }

                if (report.PagesRead >= options.MaxPagesPerRun)
                {
                    report.MoreRemaining = true;
                    break;
                }
            }

            LogMessage.Informational(
                "PendingTransactionReconciler.RunOnceAsync: checked " + report.Checked
                    + ", succeeded " + report.Succeeded
                    + ", failed " + report.Failed
                    + ", accepted " + report.Accepted
                    + ", expired " + report.Expired
                    + ", unchanged " + report.Unchanged
                    + ", conflicts " + report.Conflicts
                    + ", errors " + report.Errors
                    + ", amountMismatches " + report.AmountMismatches
                    + ", skippedNoSource " + report.SkippedNoSource
                    + ", pagesRead " + report.PagesRead
                    + ", moreRemaining " + report.MoreRemaining + ".",
                ("checked", report.Checked),
                ("succeeded", report.Succeeded),
                ("failed", report.Failed),
                ("expired", report.Expired));

            return report;
        }

        private static GatewayTransaction Expire(
            GatewayTransaction original,
            DateTime nowUtc,
            ReconcileRunReport report)
        {
            GatewayTransitionOutcome expired = GatewayTransactionLifecycle.Apply(
                original,
                GatewayTransactionTrigger.Expire,
                nowUtc,
                null);
            if (expired.Applied)
            {
                report.Expired++;
                return expired.Transaction;
            }

            return original;
        }

        private static GatewayTransaction MapAccepted(
            GatewayTransaction original,
            DateTime nowUtc,
            ReconcileRunReport report)
        {
            if (original.State != GatewayTransactionState.Created)
            {
                return original;
            }

            GatewayTransitionOutcome accepted = GatewayTransactionLifecycle.Apply(
                original,
                GatewayTransactionTrigger.ProviderAccepted,
                nowUtc,
                null);
            if (accepted.Applied)
            {
                report.Accepted++;
                return accepted.Transaction;
            }

            return original;
        }

        private static GatewayTransaction MapFailed(
            GatewayTransaction original,
            ProviderStatusSnapshot snapshot,
            DateTime nowUtc,
            ReconcileRunReport report)
        {
            GatewayTransitionOutcome failed = GatewayTransactionLifecycle.Apply(
                original,
                GatewayTransactionTrigger.ProviderFailed,
                nowUtc,
                snapshot.FailureCode);
            if (failed.Applied)
            {
                report.Failed++;
                return failed.Transaction;
            }

            return original;
        }

        private static GatewayTransaction MapSnapshot(
            GatewayTransaction original,
            ProviderStatusSnapshot snapshot,
            DateTime nowUtc,
            ReconcileRunReport report)
        {
            switch (snapshot.State)
            {
                case ProviderPaymentState.Succeeded:
                    return MapSucceeded(original, snapshot, nowUtc, report);

                case ProviderPaymentState.Failed:
                    return MapFailed(original, snapshot, nowUtc, report);

                case ProviderPaymentState.Accepted:
                    return MapAccepted(original, nowUtc, report);

                default:
                    LogMessage.Warning(
                        "PendingTransactionReconciler: the provider returned an unknown status; the record was not changed.",
                        (InternalReferenceKey, original.InternalReference),
                        (ProviderKey, original.Provider.ToString()));
                    return original;
            }
        }

        private static GatewayTransaction MapSucceeded(
            GatewayTransaction original,
            ProviderStatusSnapshot snapshot,
            DateTime nowUtc,
            ReconcileRunReport report)
        {
            if (snapshot.AmountPaid != original.Amount
                || !string.Equals(snapshot.Currency, original.Currency, StringComparison.Ordinal))
            {
                LogMessage.Error(
                    "PendingTransactionReconciler: the provider reports success with a different amount or currency; the record was not changed.",
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                report.AmountMismatches++;
                return original;
            }

            GatewayTransaction updated = original;
            if (original.ExternalReference == null && snapshot.ExternalReference != null)
            {
                updated = GatewayTransactionLifecycle.AttachExternalReference(
                    updated,
                    snapshot.ExternalReference,
                    updated.CheckoutUrl,
                    nowUtc);
            }

            GatewayTransitionOutcome succeeded = GatewayTransactionLifecycle.Apply(
                updated,
                GatewayTransactionTrigger.ProviderSucceeded,
                nowUtc,
                null);
            if (succeeded.Applied)
            {
                report.Succeeded++;
                return succeeded.Transaction;
            }

            return updated;
        }

        private async Task ProcessRowAsync(
            GatewayTransaction original,
            DateTime nowUtc,
            ReconcileRunReport report,
            CancellationToken cancellationToken)
        {
            report.Checked++;

            if (!sources.TryGetValue(original.Provider, out IPaymentStatusSource? source))
            {
                LogMessage.Error(
                    "PendingTransactionReconciler: no status source for the provider; the record was skipped.",
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                report.SkippedNoSource++;
                return;
            }

            ProviderStatusSnapshot? snapshot = await QuerySnapshotAsync(source, original, report, cancellationToken).ConfigureAwait(false);
            if (snapshot == null)
            {
                return;
            }

            GatewayTransaction updated = MapSnapshot(original, snapshot, nowUtc, report);

            if ((updated.State == GatewayTransactionState.Created || updated.State == GatewayTransactionState.Pending)
                && nowUtc >= updated.ExpiresAtUtc)
            {
                updated = Expire(updated, nowUtc, report);
            }

            if (updated.Version == original.Version)
            {
                report.Unchanged++;
                return;
            }

            bool replaced = await store.TryReplaceAsync(updated, original.Version, cancellationToken).ConfigureAwait(false);
            if (!replaced)
            {
                LogMessage.Warning(
                    "PendingTransactionReconciler: the record changed concurrently and was not overwritten.",
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                report.Conflicts++;
            }
        }

        private async Task<ProviderStatusSnapshot?> QuerySnapshotAsync(
            IPaymentStatusSource source,
            GatewayTransaction original,
            ReconcileRunReport report,
            CancellationToken cancellationToken)
        {
            using CancellationTokenSource timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(options.QueryTimeout);

            try
            {
                Task<ProviderStatusSnapshot> query =
                    source.QueryStatusAsync(original.InternalReference, original.ExternalReference, timeoutSource.Token);
                return await query.WaitAsync(timeoutSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                LogMessage.Warning(
                    "PendingTransactionReconciler: the run was cancelled during a provider status query.",
                    ex,
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                throw;
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Error(
                    "PendingTransactionReconciler: the provider status query timed out or was cancelled.",
                    ex,
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                report.Errors++;
                return null;
            }
            catch (Exception ex) when (ex.GetType() != typeof(OutOfMemoryException))
            {
                LogMessage.Error(
                    "PendingTransactionReconciler: the provider status query threw.",
                    ex,
                    (InternalReferenceKey, original.InternalReference),
                    (ProviderKey, original.Provider.ToString()));
                report.Errors++;
                return null;
            }
        }
    }
}
