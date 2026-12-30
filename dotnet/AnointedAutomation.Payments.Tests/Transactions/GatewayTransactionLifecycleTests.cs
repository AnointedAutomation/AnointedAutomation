// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Transactions;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Transactions
{
    /// <summary>
    /// Proves the gateway transaction lifecycle: creation invariants, every listed and unlisted state transition,
    /// late success after expiry, refund tracking and the single-write external reference.
    /// </summary>
    public class GatewayTransactionLifecycleTests
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
        private static readonly DateTime Now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Proves two half refunds move Succeeded through PartiallyRefunded to Refunded and track the refunded
        /// amount.
        /// </summary>
        [Fact]
        public void ApplyRefund_HalfThenHalf_PartialThenRefunded()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Succeeded);

            GatewayTransitionOutcome first = GatewayTransactionLifecycle.ApplyRefund(transaction, 50, Now.AddMinutes(1));
            Assert.True(first.Applied);
            Assert.Equal(GatewayTransactionState.PartiallyRefunded, first.Transaction.State);
            Assert.Equal(50, first.Transaction.AmountRefunded);

            GatewayTransitionOutcome second = GatewayTransactionLifecycle.ApplyRefund(first.Transaction, 50, Now.AddMinutes(2));
            Assert.True(second.Applied);
            Assert.Equal(GatewayTransactionState.Refunded, second.Transaction.State);
            Assert.Equal(100, second.Transaction.AmountRefunded);
            Assert.Equal(first.Transaction.Version + 1, second.Transaction.Version);
        }

        /// <summary>
        /// Proves a refund on Pending is rejected by the state machine.
        /// </summary>
        [Fact]
        public void ApplyRefund_OnPending_NotApplied()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Pending);

            GatewayTransitionOutcome outcome = GatewayTransactionLifecycle.ApplyRefund(transaction, 10, Now.AddMinutes(1));

            Assert.False(outcome.Applied);
            Assert.Same(transaction, outcome.Transaction);
            Assert.Equal("Pending does not accept RefundPartial", outcome.RejectionReason);
        }

        /// <summary>
        /// Proves a refund past the remaining amount is rejected with the over-refund reason and leaves the record
        /// unchanged.
        /// </summary>
        [Fact]
        public void ApplyRefund_OverRemaining_NotApplied()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Succeeded);

            GatewayTransitionOutcome first = GatewayTransactionLifecycle.ApplyRefund(transaction, 60, Now.AddMinutes(1));
            GatewayTransitionOutcome second = GatewayTransactionLifecycle.ApplyRefund(first.Transaction, 50, Now.AddMinutes(2));

            Assert.False(second.Applied);
            Assert.Same(first.Transaction, second.Transaction);
            Assert.Equal("refund exceeds remaining amount", second.RejectionReason);
            Assert.Equal(60, second.Transaction.AmountRefunded);
        }

        /// <summary>
        /// Proves every listed state and trigger pair reaches its listed target and increases the version by one.
        /// </summary>
        /// <param name="from">The starting state.</param>
        /// <param name="trigger">The trigger to fire.</param>
        /// <param name="target">The expected state after the trigger.</param>
        [Theory]
        [MemberData(nameof(ListedTransitions))]
        public void Apply_EveryListedTransition_ReachesTarget(
            GatewayTransactionState from,
            GatewayTransactionTrigger trigger,
            GatewayTransactionState target)
        {
            GatewayTransaction transaction = MakeInState(from);
            int expectedVersion = transaction.Version + 1;

            GatewayTransitionOutcome outcome = Fire(transaction, trigger);

            Assert.True(outcome.Applied);
            Assert.Null(outcome.RejectionReason);
            Assert.Equal(target, outcome.Transaction.State);
            Assert.Equal(expectedVersion, outcome.Transaction.Version);
            Assert.Equal(from, outcome.From);
        }

        /// <summary>
        /// Proves every pair that is not listed is rejected without changing the transaction and with the reason
        /// text naming the source state and trigger.
        /// </summary>
        /// <param name="from">The starting state.</param>
        /// <param name="trigger">The trigger to fire.</param>
        [Theory]
        [MemberData(nameof(UnlistedPairs))]
        public void Apply_EveryUnlistedPair_NotAppliedWithReason(
            GatewayTransactionState from,
            GatewayTransactionTrigger trigger)
        {
            GatewayTransaction transaction = MakeInState(from);

            GatewayTransitionOutcome outcome = Fire(transaction, trigger);

            bool isTerminalRefund = from == GatewayTransactionState.Refunded
                && (trigger == GatewayTransactionTrigger.RefundPartial || trigger == GatewayTransactionTrigger.RefundFull);
            string expectedReason = isTerminalRefund
                ? "refund exceeds remaining amount"
                : from.ToString() + " does not accept " + trigger.ToString();

            Assert.False(outcome.Applied);
            Assert.Same(transaction, outcome.Transaction);
            Assert.Equal(from, outcome.From);
            Assert.Equal(expectedReason, outcome.RejectionReason);
            Assert.False(outcome.IsLateSuccess);
        }

        /// <summary>
        /// Proves a provider success after expiry moves the record to Succeeded and flags it as a late success.
        /// </summary>
        [Fact]
        public void Apply_ExpiredThenProviderSucceeded_IsLateSuccess()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Expired);

            GatewayTransitionOutcome outcome = GatewayTransactionLifecycle.Apply(
                transaction,
                GatewayTransactionTrigger.ProviderSucceeded,
                Now.AddMinutes(31),
                null);

            Assert.True(outcome.Applied);
            Assert.True(outcome.IsLateSuccess);
            Assert.Equal(GatewayTransactionState.Succeeded, outcome.Transaction.State);
            Assert.Equal(transaction.Version + 1, outcome.Transaction.Version);
        }

        /// <summary>
        /// Proves Apply throws when given one of the refund triggers instead of silently ignoring it.
        /// </summary>
        [Fact]
        public void Apply_RefundTrigger_Throws()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Succeeded);

            Assert.Throws<ArgumentException>(() => GatewayTransactionLifecycle.Apply(
                transaction,
                GatewayTransactionTrigger.RefundPartial,
                Now.AddMinutes(1),
                null));
        }

        /// <summary>
        /// Proves a provider failure after success never overwrites Succeeded.
        /// </summary>
        [Fact]
        public void Apply_SucceededThenProviderFailed_StaysSucceeded()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Succeeded);

            GatewayTransitionOutcome outcome = GatewayTransactionLifecycle.Apply(
                transaction,
                GatewayTransactionTrigger.ProviderFailed,
                Now.AddMinutes(2),
                "card_declined");

            Assert.False(outcome.Applied);
            Assert.Same(transaction, outcome.Transaction);
            Assert.Equal(GatewayTransactionState.Succeeded, outcome.Transaction.State);
            Assert.Equal("Succeeded does not accept ProviderFailed", outcome.RejectionReason);
        }

        /// <summary>
        /// Proves a different external reference is never written over the stored one.
        /// </summary>
        [Fact]
        public void AttachExternalReference_DifferentValue_Throws()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Created);
            GatewayTransaction attached = GatewayTransactionLifecycle.AttachExternalReference(
                transaction,
                "pi_123",
                null,
                Now.AddMinutes(1));

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
                GatewayTransactionLifecycle.AttachExternalReference(attached, "pi_456", null, Now.AddMinutes(2)));

            Assert.Contains("pi_123", exception.Message);
            Assert.Contains("pi_456", exception.Message);
        }

        /// <summary>
        /// Proves attaching the same external reference twice returns the input unchanged on the second call.
        /// </summary>
        [Fact]
        public void AttachExternalReference_SameValueTwice_Unchanged()
        {
            GatewayTransaction transaction = MakeInState(GatewayTransactionState.Created);

            GatewayTransaction attached = GatewayTransactionLifecycle.AttachExternalReference(
                transaction,
                "pi_123",
                "https://checkout.example.test/session",
                Now.AddMinutes(1));

            Assert.Equal("pi_123", attached.ExternalReference);
            Assert.Equal(transaction.Version + 1, attached.Version);

            GatewayTransaction again = GatewayTransactionLifecycle.AttachExternalReference(
                attached,
                "pi_123",
                "https://checkout.example.test/session",
                Now.AddMinutes(2));

            Assert.Same(attached, again);
        }

        /// <summary>
        /// Proves the clock invariant: a local time is rejected at create.
        /// </summary>
        [Fact]
        public void Create_LocalKindTime_Throws()
        {
            Dictionary<string, string> metadata = new Dictionary<string, string>();
            DateTime localTime = DateTime.SpecifyKind(Now, DateTimeKind.Local);

            Assert.Throws<ArgumentException>(() => GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                100,
                "USD",
                localTime,
                Lifetime,
                metadata));
        }

        /// <summary>
        /// Proves the currency invariant: lower-case letters are rejected.
        /// </summary>
        [Fact]
        public void Create_LowercaseCurrency_Throws()
        {
            Dictionary<string, string> metadata = new Dictionary<string, string>();

            Assert.Throws<ArgumentException>(() => GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                100,
                "usd",
                Now,
                Lifetime,
                metadata));
        }

        /// <summary>
        /// Proves that a valid create starts in Created at version 1, sets the expiry from the lifetime and issues a
        /// valid internal reference.
        /// </summary>
        [Fact]
        public void Create_ValidInput_StartsCreatedVersionOne()
        {
            Dictionary<string, string> metadata = new Dictionary<string, string> { ["orderId"] = "A-1001" };

            GatewayTransaction transaction = GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                1999,
                "USD",
                Now,
                Lifetime,
                metadata);

            Assert.Equal(GatewayTransactionState.Created, transaction.State);
            Assert.Equal(1, transaction.Version);
            Assert.Equal(Now + Lifetime, transaction.ExpiresAtUtc);
            Assert.Equal(Now, transaction.CreatedAtUtc);
            Assert.Equal(Now, transaction.UpdatedAtUtc);
            Assert.Equal(0, transaction.AmountRefunded);
            Assert.Null(transaction.ExternalReference);
            Assert.True(InternalReferenceGenerator.IsValid(transaction.InternalReference));
        }

        /// <summary>
        /// Proves the boundary that an amount of zero is rejected at create.
        /// </summary>
        [Fact]
        public void Create_ZeroAmount_Throws()
        {
            Dictionary<string, string> metadata = new Dictionary<string, string>();

            Assert.Throws<ArgumentOutOfRangeException>(() => GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                0,
                "USD",
                Now,
                Lifetime,
                metadata));
        }

        /// <summary>
        /// Proves the boundary that a zero lifetime is rejected at create.
        /// </summary>
        [Fact]
        public void Create_ZeroLifetime_Throws()
        {
            Dictionary<string, string> metadata = new Dictionary<string, string>();

            Assert.Throws<ArgumentOutOfRangeException>(() => GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                100,
                "USD",
                Now,
                TimeSpan.Zero,
                metadata));
        }

        /// <summary>
        /// Supplies every listed state and trigger pair with its target state.
        /// </summary>
        /// <returns>The listed transitions.</returns>
        public static IEnumerable<object[]> ListedTransitions()
        {
            yield return new object[] { GatewayTransactionState.Created, GatewayTransactionTrigger.ProviderAccepted, GatewayTransactionState.Pending };
            yield return new object[] { GatewayTransactionState.Created, GatewayTransactionTrigger.ProviderSucceeded, GatewayTransactionState.Succeeded };
            yield return new object[] { GatewayTransactionState.Created, GatewayTransactionTrigger.ProviderFailed, GatewayTransactionState.Failed };
            yield return new object[] { GatewayTransactionState.Created, GatewayTransactionTrigger.Expire, GatewayTransactionState.Expired };
            yield return new object[] { GatewayTransactionState.Created, GatewayTransactionTrigger.Cancel, GatewayTransactionState.Cancelled };
            yield return new object[] { GatewayTransactionState.Pending, GatewayTransactionTrigger.ProviderSucceeded, GatewayTransactionState.Succeeded };
            yield return new object[] { GatewayTransactionState.Pending, GatewayTransactionTrigger.ProviderFailed, GatewayTransactionState.Failed };
            yield return new object[] { GatewayTransactionState.Pending, GatewayTransactionTrigger.Expire, GatewayTransactionState.Expired };
            yield return new object[] { GatewayTransactionState.Pending, GatewayTransactionTrigger.Cancel, GatewayTransactionState.Cancelled };
            yield return new object[] { GatewayTransactionState.Expired, GatewayTransactionTrigger.ProviderSucceeded, GatewayTransactionState.Succeeded };
            yield return new object[] { GatewayTransactionState.Succeeded, GatewayTransactionTrigger.RefundPartial, GatewayTransactionState.PartiallyRefunded };
            yield return new object[] { GatewayTransactionState.Succeeded, GatewayTransactionTrigger.RefundFull, GatewayTransactionState.Refunded };
            yield return new object[] { GatewayTransactionState.PartiallyRefunded, GatewayTransactionTrigger.RefundPartial, GatewayTransactionState.PartiallyRefunded };
            yield return new object[] { GatewayTransactionState.PartiallyRefunded, GatewayTransactionTrigger.RefundFull, GatewayTransactionState.Refunded };
        }

        /// <summary>
        /// Supplies every state and trigger pair that is not listed.
        /// </summary>
        /// <returns>The unlisted pairs.</returns>
        public static IEnumerable<object[]> UnlistedPairs()
        {
            Type stateType = typeof(GatewayTransactionState);
            Type triggerType = typeof(GatewayTransactionTrigger);
            foreach (GatewayTransactionState state in Enum.GetValues(stateType))
            {
                foreach (GatewayTransactionTrigger trigger in Enum.GetValues(triggerType))
                {
                    if (!IsListed(state, trigger))
                    {
                        yield return new object[] { state, trigger };
                    }
                }
            }
        }

        private static GatewayTransitionOutcome Fire(GatewayTransaction transaction, GatewayTransactionTrigger trigger)
        {
            if (trigger == GatewayTransactionTrigger.RefundPartial)
            {
                return GatewayTransactionLifecycle.ApplyRefund(transaction, 1, Now.AddMinutes(1));
            }

            if (trigger == GatewayTransactionTrigger.RefundFull)
            {
                long remaining = transaction.Amount - transaction.AmountRefunded;
                long refundAmount = remaining > 0 ? remaining : 1;
                return GatewayTransactionLifecycle.ApplyRefund(transaction, refundAmount, Now.AddMinutes(1));
            }

            return GatewayTransactionLifecycle.Apply(transaction, trigger, Now.AddMinutes(1), "provider_error");
        }

        private static bool IsListed(GatewayTransactionState state, GatewayTransactionTrigger trigger)
        {
            foreach (object[] row in ListedTransitions())
            {
                if ((GatewayTransactionState)row[0] == state && (GatewayTransactionTrigger)row[1] == trigger)
                {
                    return true;
                }
            }

            return false;
        }

        private static GatewayTransaction MakeInState(GatewayTransactionState state)
        {
            GatewayTransaction transaction = GatewayTransactionLifecycle.Create(
                PaymentProvider.Stripe,
                100,
                "USD",
                Now,
                Lifetime,
                new Dictionary<string, string>());

            if (state == GatewayTransactionState.Created)
            {
                return transaction;
            }

            if (state == GatewayTransactionState.Failed)
            {
                return GatewayTransactionLifecycle.Apply(transaction, GatewayTransactionTrigger.ProviderFailed, Now, "card_declined").Transaction;
            }

            if (state == GatewayTransactionState.Cancelled)
            {
                return GatewayTransactionLifecycle.Apply(transaction, GatewayTransactionTrigger.Cancel, Now, null).Transaction;
            }

            if (state == GatewayTransactionState.Expired)
            {
                return GatewayTransactionLifecycle.Apply(transaction, GatewayTransactionTrigger.Expire, Now, null).Transaction;
            }

            if (state == GatewayTransactionState.Pending)
            {
                return GatewayTransactionLifecycle.Apply(transaction, GatewayTransactionTrigger.ProviderAccepted, Now, null).Transaction;
            }

            GatewayTransaction succeeded = GatewayTransactionLifecycle.Apply(
                transaction,
                GatewayTransactionTrigger.ProviderSucceeded,
                Now,
                null).Transaction;

            if (state == GatewayTransactionState.Succeeded)
            {
                return succeeded;
            }

            if (state == GatewayTransactionState.PartiallyRefunded)
            {
                return GatewayTransactionLifecycle.ApplyRefund(succeeded, 50, Now).Transaction;
            }

            if (state == GatewayTransactionState.Refunded)
            {
                return GatewayTransactionLifecycle.ApplyRefund(succeeded, 100, Now).Transaction;
            }

            throw new InvalidOperationException("The test has no builder for state " + state.ToString() + ".");
        }
    }
}
