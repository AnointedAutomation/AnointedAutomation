// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.StateMachines;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// The one state machine and the factory that create and move a <see cref="GatewayTransaction"/>.
    /// </summary>
    public static class GatewayTransactionLifecycle
    {
        private static readonly StateMachineDefinition<GatewayTransactionState, GatewayTransactionTrigger> definition = BuildDefinition();

        /// <summary>
        /// Gets the immutable state machine definition of the gateway transaction lifecycle.
        /// </summary>
        public static StateMachineDefinition<GatewayTransactionState, GatewayTransactionTrigger> Definition
        {
            get
            {
                return definition;
            }
        }

        /// <summary>
        /// Applies one non-refund trigger to a transaction. A pair the state machine does not list is returned as a
        /// not-applied outcome with a rejection reason; it is never thrown.
        /// </summary>
        /// <param name="transaction">The transaction to change.</param>
        /// <param name="trigger">The trigger to fire; must not be a refund trigger.</param>
        /// <param name="nowUtc">The current time in UTC.</param>
        /// <param name="failureCode">The provider failure code, kept only when <paramref name="trigger"/> is <see cref="GatewayTransactionTrigger.ProviderFailed"/>.</param>
        /// <returns>The outcome with the new transaction or the unchanged input.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transaction"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="trigger"/> is <see cref="GatewayTransactionTrigger.RefundPartial"/> or <see cref="GatewayTransactionTrigger.RefundFull"/>.</exception>
        public static GatewayTransitionOutcome Apply(
            GatewayTransaction transaction,
            GatewayTransactionTrigger trigger,
            DateTime nowUtc,
            string? failureCode)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (trigger == GatewayTransactionTrigger.RefundPartial || trigger == GatewayTransactionTrigger.RefundFull)
            {
                throw new ArgumentException("Refund triggers must use ApplyRefund.", nameof(trigger));
            }

            return Transition(transaction, trigger, nowUtc, failureCode, transaction.AmountRefunded);
        }

        /// <summary>
        /// Applies a refund of the given amount. The trigger is <see cref="GatewayTransactionTrigger.RefundFull"/>
        /// when the total refunded equals the amount, otherwise <see cref="GatewayTransactionTrigger.RefundPartial"/>.
        /// </summary>
        /// <param name="transaction">The transaction to refund.</param>
        /// <param name="refundAmount">The refund amount in minor units; must be greater than zero.</param>
        /// <param name="nowUtc">The current time in UTC.</param>
        /// <returns>The outcome with the new transaction or the unchanged input.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transaction"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="refundAmount"/> is zero or negative.</exception>
        public static GatewayTransitionOutcome ApplyRefund(
            GatewayTransaction transaction,
            long refundAmount,
            DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(transaction);

            if (refundAmount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(refundAmount), refundAmount, "The refund amount must be greater than zero.");
            }

            long totalRefunded = transaction.AmountRefunded + refundAmount;
            if (totalRefunded > transaction.Amount)
            {
                return new GatewayTransitionOutcome(
                    false,
                    transaction,
                    transaction.State,
                    "refund exceeds remaining amount",
                    false);
            }

            GatewayTransactionTrigger trigger = totalRefunded == transaction.Amount
                ? GatewayTransactionTrigger.RefundFull
                : GatewayTransactionTrigger.RefundPartial;

            return Transition(transaction, trigger, nowUtc, null, totalRefunded);
        }

        /// <summary>
        /// Attaches the provider's reference and optional checkout URL. The same reference is a no-op; a different
        /// reference throws because a provider reference is never overwritten.
        /// </summary>
        /// <param name="transaction">The transaction to change.</param>
        /// <param name="externalReference">The provider's reference.</param>
        /// <param name="checkoutUrl">The hosted checkout URL, or null when there is none.</param>
        /// <param name="nowUtc">The current time in UTC.</param>
        /// <returns>The unchanged input when the reference matches, otherwise a new version with the reference set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transaction"/> or <paramref name="externalReference"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The transaction already has a different external reference.</exception>
        public static GatewayTransaction AttachExternalReference(
            GatewayTransaction transaction,
            string externalReference,
            string? checkoutUrl,
            DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ArgumentNullException.ThrowIfNull(externalReference);

            if (transaction.ExternalReference != null)
            {
                if (string.Equals(transaction.ExternalReference, externalReference, StringComparison.Ordinal))
                {
                    return transaction;
                }

                throw new InvalidOperationException(
                    "The external reference '" + transaction.ExternalReference + "' does not match the new reference '" + externalReference + "'.");
            }

            return new GatewayTransaction(
                transaction.InternalReference,
                externalReference,
                transaction.Provider,
                transaction.Amount,
                transaction.AmountRefunded,
                transaction.Currency,
                transaction.State,
                transaction.CreatedAtUtc,
                nowUtc,
                transaction.ExpiresAtUtc,
                checkoutUrl,
                transaction.FailureCode,
                transaction.Version + 1,
                transaction.Metadata);
        }

        /// <summary>
        /// Creates a new transaction in the <see cref="GatewayTransactionState.Created"/> state at version one.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="amount">The amount in minor units; must be greater than zero.</param>
        /// <param name="currency">The ISO 4217 currency code; exactly three ASCII upper-case letters.</param>
        /// <param name="nowUtc">The current time in UTC.</param>
        /// <param name="lifetime">How long the attempt stays valid; must be greater than zero.</param>
        /// <param name="metadata">Caller metadata; not null.</param>
        /// <returns>The new transaction, version one, with a generated internal reference.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> or <paramref name="lifetime"/> is out of range.</exception>
        /// <exception cref="ArgumentException"><paramref name="currency"/> is not three ASCII upper-case letters or <paramref name="nowUtc"/> is not UTC.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="metadata"/> is null.</exception>
        public static GatewayTransaction Create(
            PaymentProvider provider,
            long amount,
            string currency,
            DateTime nowUtc,
            TimeSpan lifetime,
            IReadOnlyDictionary<string, string> metadata)
        {
            ArgumentNullException.ThrowIfNull(currency);
            ArgumentNullException.ThrowIfNull(metadata);

            GatewayTransaction.ValidateAmount(amount, nameof(amount));
            GatewayTransaction.ValidateCurrency(currency, nameof(currency));

            if (lifetime <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "The lifetime must be greater than zero.");
            }

            if (nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The current time must be UTC.", nameof(nowUtc));
            }

            return new GatewayTransaction(
                InternalReferenceGenerator.Next(),
                null,
                provider,
                amount,
                0,
                currency,
                GatewayTransactionState.Created,
                nowUtc,
                nowUtc,
                nowUtc + lifetime,
                null,
                null,
                1,
                metadata);
        }

        private static StateMachineDefinition<GatewayTransactionState, GatewayTransactionTrigger> BuildDefinition()
        {
            return new StateMachineBuilder<GatewayTransactionState, GatewayTransactionTrigger>()
                .AddState(GatewayTransactionState.Created, false)
                .AddState(GatewayTransactionState.Pending, false)
                .AddState(GatewayTransactionState.Succeeded, false)
                .AddState(GatewayTransactionState.Failed, true)
                .AddState(GatewayTransactionState.Expired, false)
                .AddState(GatewayTransactionState.Cancelled, true)
                .AddState(GatewayTransactionState.PartiallyRefunded, false)
                .AddState(GatewayTransactionState.Refunded, true)
                .AddTransition(
                    "Created-ProviderAccepted",
                    GatewayTransactionState.Created,
                    GatewayTransactionTrigger.ProviderAccepted,
                    GatewayTransactionState.Pending)
                .AddTransition(
                    "Created-ProviderSucceeded",
                    GatewayTransactionState.Created,
                    GatewayTransactionTrigger.ProviderSucceeded,
                    GatewayTransactionState.Succeeded)
                .AddTransition(
                    "Created-ProviderFailed",
                    GatewayTransactionState.Created,
                    GatewayTransactionTrigger.ProviderFailed,
                    GatewayTransactionState.Failed)
                .AddTransition(
                    "Created-Expire",
                    GatewayTransactionState.Created,
                    GatewayTransactionTrigger.Expire,
                    GatewayTransactionState.Expired)
                .AddTransition(
                    "Created-Cancel",
                    GatewayTransactionState.Created,
                    GatewayTransactionTrigger.Cancel,
                    GatewayTransactionState.Cancelled)
                .AddTransition(
                    "Pending-ProviderSucceeded",
                    GatewayTransactionState.Pending,
                    GatewayTransactionTrigger.ProviderSucceeded,
                    GatewayTransactionState.Succeeded)
                .AddTransition(
                    "Pending-ProviderFailed",
                    GatewayTransactionState.Pending,
                    GatewayTransactionTrigger.ProviderFailed,
                    GatewayTransactionState.Failed)
                .AddTransition(
                    "Pending-Expire",
                    GatewayTransactionState.Pending,
                    GatewayTransactionTrigger.Expire,
                    GatewayTransactionState.Expired)
                .AddTransition(
                    "Pending-Cancel",
                    GatewayTransactionState.Pending,
                    GatewayTransactionTrigger.Cancel,
                    GatewayTransactionState.Cancelled)
                .AddTransition(
                    "Expired-ProviderSucceeded",
                    GatewayTransactionState.Expired,
                    GatewayTransactionTrigger.ProviderSucceeded,
                    GatewayTransactionState.Succeeded)
                .AddTransition(
                    "Succeeded-RefundPartial",
                    GatewayTransactionState.Succeeded,
                    GatewayTransactionTrigger.RefundPartial,
                    GatewayTransactionState.PartiallyRefunded)
                .AddTransition(
                    "Succeeded-RefundFull",
                    GatewayTransactionState.Succeeded,
                    GatewayTransactionTrigger.RefundFull,
                    GatewayTransactionState.Refunded)
                .AddTransition(
                    "PartiallyRefunded-RefundPartial",
                    GatewayTransactionState.PartiallyRefunded,
                    GatewayTransactionTrigger.RefundPartial,
                    GatewayTransactionState.PartiallyRefunded)
                .AddTransition(
                    "PartiallyRefunded-RefundFull",
                    GatewayTransactionState.PartiallyRefunded,
                    GatewayTransactionTrigger.RefundFull,
                    GatewayTransactionState.Refunded)
                .Build();
        }

        private static GatewayTransitionOutcome Transition(
            GatewayTransaction transaction,
            GatewayTransactionTrigger trigger,
            DateTime nowUtc,
            string? failureCode,
            long amountRefunded)
        {
            TransitionResult<GatewayTransactionState, GatewayTransactionTrigger> result = definition.Fire(transaction.State, trigger);

            if (result.Outcome != TransitionOutcome.Accepted)
            {
                return new GatewayTransitionOutcome(
                    false,
                    transaction,
                    transaction.State,
                    transaction.State.ToString() + " does not accept " + trigger.ToString(),
                    false);
            }

            string? nextFailureCode = trigger == GatewayTransactionTrigger.ProviderFailed
                ? failureCode
                : transaction.FailureCode;

            GatewayTransaction updated = new GatewayTransaction(
                transaction.InternalReference,
                transaction.ExternalReference,
                transaction.Provider,
                transaction.Amount,
                amountRefunded,
                transaction.Currency,
                result.ResultingState,
                transaction.CreatedAtUtc,
                nowUtc,
                transaction.ExpiresAtUtc,
                transaction.CheckoutUrl,
                nextFailureCode,
                transaction.Version + 1,
                transaction.Metadata);

            bool isLateSuccess = transaction.State == GatewayTransactionState.Expired
                && trigger == GatewayTransactionTrigger.ProviderSucceeded;

            return new GatewayTransitionOutcome(true, updated, transaction.State, null, isLateSuccess);
        }

    }
}
