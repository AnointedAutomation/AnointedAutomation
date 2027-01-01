// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Transactions;

namespace AnointedAutomation.Payments.Tests.Reconciliation
{
    /// <summary>
    /// An in-memory transaction store for reconciler tests. It pages by keyset, records every list call and lets a
    /// test simulate a concurrent writer.
    /// </summary>
    internal sealed class FakeGatewayTransactionStore : IGatewayTransactionStore
    {
        private readonly List<GatewayTransaction> rows = new List<GatewayTransaction>();

        /// <summary>
        /// Gets the recorded list calls: the requested states, the cursor and the page size.
        /// </summary>
        public List<(IReadOnlyList<GatewayTransactionState> States, string? Cursor, int PageSize)> ListCalls { get; } =
            new List<(IReadOnlyList<GatewayTransactionState> States, string? Cursor, int PageSize)>();

        /// <summary>
        /// Gets or sets whether the next replacement loses the optimistic concurrency race and bumps the stored
        /// version without storing the caller's update.
        /// </summary>
        public bool SimulateConcurrentUpdate { get; set; }

        /// <summary>
        /// Adds a row to the store.
        /// </summary>
        /// <param name="transaction">The row to add.</param>
        /// <returns>This store, for chaining.</returns>
        public FakeGatewayTransactionStore Add(GatewayTransaction transaction)
        {
            rows.Add(transaction);
            return this;
        }

        /// <summary>
        /// Finds the stored row with the given internal reference.
        /// </summary>
        /// <param name="internalReference">The internal reference to find.</param>
        /// <returns>The stored row, or null when none matches.</returns>
        public GatewayTransaction? Find(string internalReference)
        {
            return rows.FirstOrDefault(row =>
                string.Equals(row.InternalReference, internalReference, StringComparison.Ordinal));
        }

        /// <inheritdoc />
        public Task<GatewayTransaction?> FindByExternalReferenceAsync(PaymentProvider provider, string externalReference, CancellationToken cancellationToken)
        {
            GatewayTransaction? found = rows.FirstOrDefault(row =>
                row.Provider == provider
                && string.Equals(row.ExternalReference, externalReference, StringComparison.Ordinal));
            return Task.FromResult(found);
        }

        /// <inheritdoc />
        public Task<GatewayTransaction?> FindByInternalReferenceAsync(string internalReference, CancellationToken cancellationToken)
        {
            return Task.FromResult(Find(internalReference));
        }

        /// <inheritdoc />
        public Task InsertAsync(GatewayTransaction transaction, CancellationToken cancellationToken)
        {
            rows.Add(transaction);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<GatewayTransaction>> ListByStatesAsync(
            IReadOnlyList<GatewayTransactionState> states,
            string? afterInternalReference,
            int pageSize,
            CancellationToken cancellationToken)
        {
            ListCalls.Add((states.ToArray(), afterInternalReference, pageSize));

            List<GatewayTransaction> page = rows
                .Where(row => states.Contains(row.State))
                .Where(row => afterInternalReference == null
                    || string.CompareOrdinal(row.InternalReference, afterInternalReference) > 0)
                .OrderBy(row => row.InternalReference, StringComparer.Ordinal)
                .Take(pageSize)
                .ToList();

            return Task.FromResult<IReadOnlyList<GatewayTransaction>>(page);
        }

        /// <inheritdoc />
        public Task<bool> TryReplaceAsync(GatewayTransaction updated, int expectedVersion, CancellationToken cancellationToken)
        {
            int index = rows.FindIndex(row =>
                string.Equals(row.InternalReference, updated.InternalReference, StringComparison.Ordinal));
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            if (SimulateConcurrentUpdate)
            {
                SimulateConcurrentUpdate = false;
                rows[index] = BumpVersion(rows[index]);
                return Task.FromResult(false);
            }

            if (rows[index].Version != expectedVersion)
            {
                return Task.FromResult(false);
            }

            rows[index] = updated;
            return Task.FromResult(true);
        }

        private static GatewayTransaction BumpVersion(GatewayTransaction transaction)
        {
            return new GatewayTransaction(
                transaction.InternalReference,
                transaction.ExternalReference,
                transaction.Provider,
                transaction.Amount,
                transaction.AmountRefunded,
                transaction.Currency,
                transaction.State,
                transaction.CreatedAtUtc,
                transaction.UpdatedAtUtc,
                transaction.ExpiresAtUtc,
                transaction.CheckoutUrl,
                transaction.FailureCode,
                transaction.Version + 1,
                transaction.Metadata);
        }
    }
}
