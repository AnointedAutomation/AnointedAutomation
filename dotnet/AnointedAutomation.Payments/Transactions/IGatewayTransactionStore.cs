// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// The persistence contract for <see cref="GatewayTransaction"/> records. The caller implements it over its
    /// database (for example Mongo or MySql through <c>Repository.*</c>).
    /// </summary>
    /// <remarks>
    /// The store needs a unique index on <c>InternalReference</c>, a unique index on
    /// <c>(Provider, ExternalReference)</c> where <c>ExternalReference</c> is set, and a compound index on
    /// <c>(State, InternalReference)</c>.
    /// </remarks>
    public interface IGatewayTransactionStore
    {
        /// <summary>
        /// Finds a transaction by the provider's reference.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="externalReference">The provider reference to look up.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The transaction, or null when no record has that provider reference.</returns>
        Task<GatewayTransaction?> FindByExternalReferenceAsync(PaymentProvider provider, string externalReference, CancellationToken cancellationToken);

        /// <summary>
        /// Finds a transaction by our internal reference.
        /// </summary>
        /// <param name="internalReference">The internal reference to look up.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The transaction, or null when no record has that reference.</returns>
        Task<GatewayTransaction?> FindByInternalReferenceAsync(string internalReference, CancellationToken cancellationToken);

        /// <summary>
        /// Inserts a new transaction. A duplicate internal reference, or a duplicate provider reference on the same
        /// provider, must fail rather than overwrite.
        /// </summary>
        /// <param name="transaction">The transaction to insert.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that completes when the insert is stored.</returns>
        Task InsertAsync(GatewayTransaction transaction, CancellationToken cancellationToken);

        /// <summary>
        /// Lists transactions in the given states, ordered by <see cref="GatewayTransaction.InternalReference"/>
        /// ascending, using keyset paging that starts after <paramref name="afterInternalReference"/>. Filtering and
        /// ordering must happen in the database (never a full load).
        /// </summary>
        /// <param name="states">The states to include.</param>
        /// <param name="afterInternalReference">The last internal reference of the previous page, or null for the first page.</param>
        /// <param name="pageSize">The maximum number of records to return.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The page of transactions ordered by internal reference ascending.</returns>
        Task<IReadOnlyList<GatewayTransaction>> ListByStatesAsync(IReadOnlyList<GatewayTransactionState> states, string? afterInternalReference, int pageSize, CancellationToken cancellationToken);

        /// <summary>
        /// Replaces a transaction only when its stored <see cref="GatewayTransaction.Version"/> equals
        /// <paramref name="expectedVersion"/>. This is the optimistic concurrency check that lets a webhook and a
        /// poller race safely: at most one replacement succeeds per version.
        /// </summary>
        /// <param name="updated">The new transaction to store.</param>
        /// <param name="expectedVersion">The version the stored record must currently have.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when the replacement was stored; false when the stored version no longer matches.</returns>
        Task<bool> TryReplaceAsync(GatewayTransaction updated, int expectedVersion, CancellationToken cancellationToken);

    }
}
