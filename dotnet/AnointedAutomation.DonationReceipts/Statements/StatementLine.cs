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
        /// <summary>Creates a statement line from the gift and the shared rule decision.</summary>
        /// <param name="donorId">The donor the gift belongs to.</param>
        /// <param name="gift">The gift the line prints. Not null.</param>
        /// <param name="rules">The shared rule decision for that gift. Not null.</param>
        /// <param name="deductibleMinor">The deductible part in integer minor units, or null for a non-cash gift.</param>
        internal StatementLine(string donorId, Gift gift, ReceiptRuleResult rules, long? deductibleMinor)
        {
            DonorId = donorId;
            GiftId = gift.Id;
            GiftDate = gift.Date;
            Kind = gift.Kind;
            AmountMinor = gift.AmountMinor;
            NonCashDescription = rules.NonCashDescription;
            DeductibleMinor = deductibleMinor;
            Acknowledgment = rules.Acknowledgment;
            Statement = rules.Statement;
        }

        /// <summary>Whether the IRS requires this acknowledgment for the gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>The cash amount in integer minor units, or null for a non-cash gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long? AmountMinor { get; }

        /// <summary>
        /// The part of the payment the donor may deduct in integer minor units, or null for a non-cash gift, whose
        /// value only the donor can report.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public long? DeductibleMinor { get; }

        /// <summary>The donor the gift belongs to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string DonorId { get; }

        /// <summary>The calendar date the gift was given.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateOnly GiftDate { get; }

        /// <summary>The caller's stable gift id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string GiftId { get; }

        /// <summary>How the gift was given.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public GiftKind Kind { get; }

        /// <summary>The non-cash description, for example <c>Vehicle: 2012 sedan</c>, or null for a cash-type gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? NonCashDescription { get; }

        /// <summary>The exact goods-or-services statement for the gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string Statement { get; }
    }
}
