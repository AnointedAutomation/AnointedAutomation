// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ETL
{
    /// <summary>The neutral record kinds that export source readers produce.</summary>
    public enum ExportRecordKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,
        /// <summary>A sale or money movement from a payment processor.</summary>
        Payment = 1,
        /// <summary>A fee charged by a payment processor or account.</summary>
        Fee = 2,
        /// <summary>A refund returned to a customer.</summary>
        Refund = 3,
        /// <summary>A payout batch from a payment processor or marketplace.</summary>
        Payout = 4,
        /// <summary>A deposit into a bank account or bookkeeping account.</summary>
        Deposit = 5,
        /// <summary>An invoice issued by a bookkeeping tool.</summary>
        Invoice = 6
    }

    /// <summary>
    /// One neutral record shared by every export source reader: the record kind, the provider's own ids,
    /// the currency, the amount as a decimal, and the date with its explicit time zone.
    /// </summary>
    public sealed class ExportRecord
    {
        /// <summary>Creates a neutral record.</summary>
        /// <param name="kind">The record kind. Not null.</param>
        /// <param name="providerId">The provider's own id for the source, or null when the kind has none.</param>
        /// <param name="recordId">The provider's own id for the row, or null when the kind has none.</param>
        /// <param name="currency">The record currency, or null when the kind has none.</param>
        /// <param name="amount">The record amount as a decimal.</param>
        /// <param name="date">The record date with its explicit time zone, or null when the kind has none.</param>
        public ExportRecord(ExportRecordKind kind, string? providerId, string? recordId, string? currency, decimal amount, DateTimeOffset? date)
        {
            if (kind == ExportRecordKind.Unknown)
            {
                throw new ArgumentException("The record kind must be specified.", nameof(kind));
            }

            Kind = kind;
            ProviderId = providerId;
            RecordId = recordId;
            Currency = currency;
            Amount = amount;
            Date = date;
        }

        /// <summary>Gets the record kind.</summary>
        public ExportRecordKind Kind { get; }

        /// <summary>Gets the provider's own id for the source, or null when the kind has none.</summary>
        public string? ProviderId { get; }

        /// <summary>Gets the provider's own id for the row, or null when the kind has none.</summary>
        public string? RecordId { get; }

        /// <summary>Gets the record currency, or null when the kind has none.</summary>
        public string? Currency { get; }

        /// <summary>Gets the record amount as a decimal.</summary>
        public decimal Amount { get; }

        /// <summary>Gets the record date with its explicit time zone, or null when the kind has none.</summary>
        public DateTimeOffset? Date { get; }
    }
}
