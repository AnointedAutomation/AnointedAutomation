// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Serialization;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The written acknowledgment of one gift as data: who issued it, to whom, for which gift, at which acknowledgment
    /// level, with the exact goods-or-services statement and the findings the rules produced. It is built by
    /// <see cref="ReceiptBuilder"/> and rendered by <see cref="Abstractions.IReceiptTemplate"/>; it carries no HTML.
    /// </summary>
    public sealed class Receipt
    {
        private readonly IReadOnlyList<ReceiptFinding> _findings;

        /// <summary>Creates a receipt from the gift, its rule decision and the builder's output.</summary>
        /// <param name="receiptNumber">The receipt number from the caller's sequence.</param>
        /// <param name="issuedOn">The date the acknowledgment was issued, from the caller's clock.</param>
        /// <param name="organization">The charity that issued the acknowledgment. Not null.</param>
        /// <param name="donor">The donor the gift belongs to. Not null.</param>
        /// <param name="gift">The gift that was acknowledged. Not null.</param>
        /// <param name="rules">The shared rule decision for that gift. Not null.</param>
        /// <param name="details">The statement, disclosure and findings the builder produced. Not null.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal Receipt(
            string receiptNumber,
            DateOnly issuedOn,
            Organization organization,
            Donor donor,
            Gift gift,
            ReceiptRuleResult rules,
            Details details)
        {
            ReceiptNumber = receiptNumber;
            IssuedOn = issuedOn;
            OrganizationName = organization.LegalName;
            OrganizationEin = organization.Ein;
            SignerName = organization.SignerName;
            SignerTitle = organization.SignerTitle;
            DonorId = donor.Id;
            DonorName = donor.DisplayName;
            GiftId = gift.Id;
            GiftDate = gift.Date;
            AmountMinor = gift.AmountMinor;
            NonCashDescription = rules.NonCashDescription;
            Acknowledgment = rules.Acknowledgment;
            Path = rules.Path;
            Statement = details.Statement;
            QuidProQuoResult = details.QuidProQuoResult;
            _findings = new List<ReceiptFinding>(details.Findings).AsReadOnly();
        }

        /// <summary>Whether the IRS requires this acknowledgment or only recommends it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>The cash amount in integer minor units, or null for a non-cash gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public long? AmountMinor { get; }

        /// <summary>The caller's stable donor id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string DonorId { get; }

        /// <summary>The donor name printed on the acknowledgment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string DonorName { get; }

        /// <summary>The findings the rules produced, ordered by code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>The calendar date the gift was given, with no time zone.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public DateOnly GiftDate { get; }

        /// <summary>The caller's stable gift id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string GiftId { get; }

        /// <summary>The date the acknowledgment was issued, from the caller's clock.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public DateOnly IssuedOn { get; }

        /// <summary>
        /// The non-cash description as <c>{category}: {description}</c>, never a value, or null for a cash-type gift.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? NonCashDescription { get; }

        /// <summary>The charity's employer identification number, in <c>NN-NNNNNNN</c> form.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string OrganizationEin { get; }

        /// <summary>The legal name of the charity that issued the acknowledgment.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string OrganizationName { get; }

        /// <summary>Which rule path produced this receipt.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public ReceiptPath Path { get; }

        /// <summary>
        /// The quid pro quo split and disclosure, for a cash-type gift that came with goods or services; null on every
        /// other path, where no disclosure applies.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public QuidProQuoResult? QuidProQuoResult { get; }

        /// <summary>The receipt number from the caller's sequence.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ReceiptNumber { get; }

        /// <summary>The name of the person who signs the acknowledgment, when the organization has one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonIgnore]
        public string? SignerName { get; }

        /// <summary>The title of the person who signs the acknowledgment, when the organization has one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonIgnore]
        public string? SignerTitle { get; }

        /// <summary>The goods-or-services statement, filled from the caller's statement texts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public string Statement { get; }

        /// <summary>Serializes the receipt as indented camelCase JSON, with dates as <c>yyyy-MM-dd</c>.</summary>
        /// <returns>The JSON text. The same receipt always produces the same bytes.</returns>
        public string ToJson()
        {
            return ReceiptJson.Serialize(this);
        }

        /// <summary>The builder output that is added to the gift and donor data to make a receipt.</summary>
        internal sealed class Details
        {
            /// <summary>The findings the rules produced, ordered by code. Not null.</summary>
            internal required IReadOnlyList<ReceiptFinding> Findings { get; init; }

            /// <summary>The quid pro quo split and disclosure, or null when no disclosure applies.</summary>
            internal QuidProQuoResult? QuidProQuoResult { get; init; }

            /// <summary>The goods-or-services statement, with any disclosure appended. Not null.</summary>
            internal required string Statement { get; init; }
        }
    }
}
