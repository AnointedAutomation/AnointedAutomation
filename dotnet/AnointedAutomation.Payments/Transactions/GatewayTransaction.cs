// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Payments.Transactions
{
    /// <summary>
    /// An immutable provider-neutral record of one payment attempt. It carries our own reference and the provider's
    /// reference, and every change returns a new instance with <see cref="Version"/> increased by one.
    /// </summary>
    public sealed class GatewayTransaction
    {
        /// <summary>
        /// Creates a copy of an existing transaction. Gives callers a smaller overload while the full constructor
        /// remains available for store rehydration.
        /// </summary>
        /// <param name="source">The transaction to copy.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public GatewayTransaction(GatewayTransaction source)
        {
            ArgumentNullException.ThrowIfNull(source);

            InternalReference = source.InternalReference;
            ExternalReference = source.ExternalReference;
            Provider = source.Provider;
            Amount = source.Amount;
            AmountRefunded = source.AmountRefunded;
            Currency = source.Currency;
            State = source.State;
            CreatedAtUtc = source.CreatedAtUtc;
            UpdatedAtUtc = source.UpdatedAtUtc;
            ExpiresAtUtc = source.ExpiresAtUtc;
            CheckoutUrl = source.CheckoutUrl;
            FailureCode = source.FailureCode;
            Version = source.Version;
            Metadata = source.Metadata;
        }

        /// <summary>
        /// Creates a transaction from the given properties. Validates the same invariants as
        /// <see cref="GatewayTransactionLifecycle.Create"/>; used by stores to rehydrate a saved record.
        /// </summary>
        /// <param name="internalReference">Our reference in the <c>gtx_</c> format.</param>
        /// <param name="externalReference">The provider's reference, or null when the provider has not issued one yet.</param>
        /// <param name="provider">The payment provider.</param>
        /// <param name="amount">The amount in minor units; must be greater than zero.</param>
        /// <param name="amountRefunded">The refunded amount in minor units; must be zero or more and at most <paramref name="amount"/>.</param>
        /// <param name="currency">The ISO 4217 currency code; exactly three ASCII upper-case letters.</param>
        /// <param name="state">The current lifecycle state.</param>
        /// <param name="createdAtUtc">When the attempt was created, in UTC.</param>
        /// <param name="updatedAtUtc">When the attempt was last changed, in UTC.</param>
        /// <param name="expiresAtUtc">When the attempt expires, in UTC; must be after <paramref name="createdAtUtc"/>.</param>
        /// <param name="checkoutUrl">The hosted checkout URL, or null when there is none.</param>
        /// <param name="failureCode">The provider failure code, or null when the attempt has not failed.</param>
        /// <param name="version">The optimistic concurrency version; must be one or more.</param>
        /// <param name="metadata">Caller metadata; not null.</param>
        /// <exception cref="ArgumentException"><paramref name="internalReference"/> is not valid, <paramref name="currency"/> is not three ASCII upper-case letters, or <paramref name="createdAtUtc"/> is not UTC.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/>, <paramref name="amountRefunded"/> or <paramref name="version"/> is out of range, or <paramref name="expiresAtUtc"/> is not after <paramref name="createdAtUtc"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="metadata"/> is null.</exception>
        public GatewayTransaction(
            string internalReference,
            string? externalReference,
            PaymentProvider provider,
            long amount,
            long amountRefunded,
            string currency,
            GatewayTransactionState state,
            DateTime createdAtUtc,
            DateTime updatedAtUtc,
            DateTime expiresAtUtc,
            string? checkoutUrl,
            string? failureCode,
            int version,
            IReadOnlyDictionary<string, string> metadata)
        {
            ArgumentNullException.ThrowIfNull(internalReference);
            ArgumentNullException.ThrowIfNull(currency);
            ArgumentNullException.ThrowIfNull(metadata);

            if (!InternalReferenceGenerator.IsValid(internalReference))
            {
                throw new ArgumentException("The internal reference is not a valid gateway transaction reference.", nameof(internalReference));
            }

            ValidateAmount(amount, nameof(amount));
            if (amountRefunded < 0 || amountRefunded > amount)
            {
                throw new ArgumentOutOfRangeException(nameof(amountRefunded), amountRefunded, "The refunded amount must be between zero and the transaction amount.");
            }

            ValidateCurrency(currency, nameof(currency));

            if (createdAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The creation time must be UTC.", nameof(createdAtUtc));
            }

            if (updatedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The update time must be UTC.", nameof(updatedAtUtc));
            }

            if (expiresAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The expiry time must be UTC.", nameof(expiresAtUtc));
            }

            if (expiresAtUtc <= createdAtUtc)
            {
                throw new ArgumentOutOfRangeException(nameof(expiresAtUtc), expiresAtUtc, "The expiry time must be after the creation time.");
            }

            if (version < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(version), version, "The version must be one or more.");
            }

            InternalReference = internalReference;
            ExternalReference = externalReference;
            Provider = provider;
            Amount = amount;
            AmountRefunded = amountRefunded;
            Currency = currency;
            State = state;
            CreatedAtUtc = createdAtUtc;
            UpdatedAtUtc = updatedAtUtc;
            ExpiresAtUtc = expiresAtUtc;
            CheckoutUrl = checkoutUrl;
            FailureCode = failureCode;
            Version = version;
            Metadata = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(metadata, StringComparer.Ordinal));
        }

        /// <summary>
        /// Gets the amount in minor units.
        /// </summary>
        public long Amount { get; }

        /// <summary>
        /// Gets the refunded amount in minor units.
        /// </summary>
        public long AmountRefunded { get; }

        /// <summary>
        /// Gets the hosted checkout URL, or null when there is none.
        /// </summary>
        public string? CheckoutUrl { get; }

        /// <summary>
        /// Gets when the attempt was created, in UTC.
        /// </summary>
        public DateTime CreatedAtUtc { get; }

        /// <summary>
        /// Gets the ISO 4217 currency code.
        /// </summary>
        public string Currency { get; }

        /// <summary>
        /// Gets when the attempt expires, in UTC.
        /// </summary>
        public DateTime ExpiresAtUtc { get; }

        /// <summary>
        /// Gets the provider's reference, or null when the provider has not issued one yet.
        /// </summary>
        public string? ExternalReference { get; }

        /// <summary>
        /// Gets the provider failure code, or null when the attempt has not failed.
        /// </summary>
        public string? FailureCode { get; }

        /// <summary>
        /// Gets our reference for this attempt, the provider idempotency key in the <c>gtx_</c> format.
        /// </summary>
        public string InternalReference { get; }

        /// <summary>
        /// Gets the caller metadata supplied when the attempt was created.
        /// </summary>
        public IReadOnlyDictionary<string, string> Metadata { get; }

        /// <summary>
        /// Gets the payment provider.
        /// </summary>
        public PaymentProvider Provider { get; }

        /// <summary>
        /// Gets the current lifecycle state.
        /// </summary>
        public GatewayTransactionState State { get; }

        /// <summary>
        /// Gets when the attempt was last changed, in UTC.
        /// </summary>
        public DateTime UpdatedAtUtc { get; }

        /// <summary>
        /// Gets the optimistic concurrency version; every change returns a new instance with this value plus one.
        /// </summary>
        public int Version { get; }

        internal static void ValidateAmount(long amount, string parameterName)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, amount, "The amount must be greater than zero.");
            }
        }

        internal static void ValidateCurrency(string currency, string parameterName)
        {
            if (currency.Length != 3)
            {
                throw new ArgumentException("The currency must be exactly three ASCII upper-case letters.", parameterName);
            }

            if (currency.Any(character => character < 'A' || character > 'Z'))
            {
                throw new ArgumentException("The currency must be exactly three ASCII upper-case letters.", parameterName);
            }
        }
    }
}
