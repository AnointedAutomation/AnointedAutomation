// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// One gift on a year-end giving statement: who gave it, when, how much, what the donor may deduct and the exact
    /// goods-or-services statement the acknowledgment needs for that gift.
    /// </summary>
    public sealed class StatementLine
    {
        /// <summary>Creates a statement line. The builder constructs it; a caller reads it.</summary>
        /// <param name="donorId">The donor the gift belongs to.</param>
        /// <param name="giftId">The caller's stable gift id.</param>
        /// <param name="giftDate">The calendar date the gift was given.</param>
        /// <param name="kind">How the gift was given.</param>
        /// <param name="amountMinor">The cash amount in integer minor units, or null for a non-cash gift.</param>
        /// <param name="nonCashDescription">The <c>{category}: {description}</c> text, or null for a cash-type gift.</param>
        /// <param name="deductibleMinor">The deductible part in integer minor units, or null for a non-cash gift.</param>
        /// <param name="acknowledgment">Whether the IRS requires this acknowledgment for the gift.</param>
        /// <param name="statement">The exact goods-or-services statement for the gift.</param>
        internal StatementLine(
            string donorId,
            string giftId,
            DateOnly giftDate,
            GiftKind kind,
            long? amountMinor,
            string? nonCashDescription,
            long? deductibleMinor,
            AcknowledgmentLevel acknowledgment,
            string statement)
        {
            DonorId = donorId;
            GiftId = giftId;
            GiftDate = giftDate;
            Kind = kind;
            AmountMinor = amountMinor;
            NonCashDescription = nonCashDescription;
            DeductibleMinor = deductibleMinor;
            Acknowledgment = acknowledgment;
            Statement = statement;
        }

        /// <summary>The donor the gift belongs to.</summary>
        public string DonorId { get; }

        /// <summary>The caller's stable gift id.</summary>
        public string GiftId { get; }

        /// <summary>The calendar date the gift was given.</summary>
        public DateOnly GiftDate { get; }

        /// <summary>How the gift was given.</summary>
        public GiftKind Kind { get; }

        /// <summary>The cash amount in integer minor units, or null for a non-cash gift.</summary>
        public long? AmountMinor { get; }

        /// <summary>The non-cash description, for example <c>Vehicle: 2012 sedan</c>, or null for a cash-type gift.</summary>
        public string? NonCashDescription { get; }

        /// <summary>
        /// The part of the payment the donor may deduct in integer minor units, or null for a non-cash gift, whose
        /// value only the donor can report.
        /// </summary>
        public long? DeductibleMinor { get; }

        /// <summary>Whether the IRS requires this acknowledgment for the gift.</summary>
        public AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>The exact goods-or-services statement for the gift.</summary>
        public string Statement { get; }
    }
}
