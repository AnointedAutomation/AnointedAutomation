// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// The result of applying one trigger or refund to a <see cref="GatewayTransaction"/>.
    /// </summary>
    public sealed class GatewayTransitionOutcome
    {
        /// <summary>
        /// Creates an outcome for one applied trigger or refund.
        /// </summary>
        /// <param name="applied">True when the transaction changed state.</param>
        /// <param name="transaction">The new transaction when applied; the unchanged input when not applied.</param>
        /// <param name="from">The state the transaction was in before the trigger.</param>
        /// <param name="rejectionReason">Why the trigger was rejected, or null when it was applied.</param>
        /// <param name="isLateSuccess">True when a provider success arrived after the attempt had expired.</param>
        /// <exception cref="ArgumentNullException"><paramref name="transaction"/> is null.</exception>
        public GatewayTransitionOutcome(
            bool applied,
            GatewayTransaction transaction,
            GatewayTransactionState from,
            string? rejectionReason,
            bool isLateSuccess)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            Applied = applied;
            Transaction = transaction;
            From = from;
            RejectionReason = rejectionReason;
            IsLateSuccess = isLateSuccess;
        }

        /// <summary>
        /// Gets whether the transaction changed state.
        /// </summary>
        public bool Applied { get; }

        /// <summary>
        /// Gets the state the transaction was in before the trigger.
        /// </summary>
        public GatewayTransactionState From { get; }

        /// <summary>
        /// Gets whether a provider success arrived after the attempt had expired.
        /// </summary>
        public bool IsLateSuccess { get; }

        /// <summary>
        /// Gets why the trigger was rejected, or null when it was applied.
        /// </summary>
        public string? RejectionReason { get; }

        /// <summary>
        /// Gets the new transaction when applied, or the unchanged input when not applied.
        /// </summary>
        public GatewayTransaction Transaction { get; }

    }
}
