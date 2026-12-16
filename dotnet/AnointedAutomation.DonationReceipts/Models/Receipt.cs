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

        internal Receipt(
            string receiptNumber,
            DateOnly issuedOn,
            string organizationName,
            string organizationEin,
            string? signerName,
            string? signerTitle,
            string donorId,
            string donorName,
            string giftId,
            DateOnly giftDate,
            long? amountMinor,
            string? nonCashDescription,
            AcknowledgmentLevel acknowledgment,
            ReceiptPath path,
            string statement,
            QuidProQuoResult? quidProQuoResult,
            IReadOnlyList<ReceiptFinding> findings)
        {
            ReceiptNumber = receiptNumber;
            IssuedOn = issuedOn;
            OrganizationName = organizationName;
            OrganizationEin = organizationEin;
            SignerName = signerName;
            SignerTitle = signerTitle;
            DonorId = donorId;
            DonorName = donorName;
            GiftId = giftId;
            GiftDate = giftDate;
            AmountMinor = amountMinor;
            NonCashDescription = nonCashDescription;
            Acknowledgment = acknowledgment;
            Path = path;
            Statement = statement;
            QuidProQuoResult = quidProQuoResult;
            _findings = new List<ReceiptFinding>(findings).AsReadOnly();
        }

        /// <summary>The receipt number from the caller's sequence.</summary>
        public string ReceiptNumber { get; }

        /// <summary>The date the acknowledgment was issued, from the caller's clock.</summary>
        public DateOnly IssuedOn { get; }

        /// <summary>The legal name of the charity that issued the acknowledgment.</summary>
        public string OrganizationName { get; }

        /// <summary>The charity's employer identification number, in <c>NN-NNNNNNN</c> form.</summary>
        public string OrganizationEin { get; }

        /// <summary>The name of the person who signs the acknowledgment, when the organization has one.</summary>
        [JsonIgnore]
        public string? SignerName { get; }

        /// <summary>The title of the person who signs the acknowledgment, when the organization has one.</summary>
        [JsonIgnore]
        public string? SignerTitle { get; }

        /// <summary>The caller's stable donor id.</summary>
        public string DonorId { get; }

        /// <summary>The donor name printed on the acknowledgment.</summary>
        public string DonorName { get; }

        /// <summary>The caller's stable gift id.</summary>
        public string GiftId { get; }

        /// <summary>The calendar date the gift was given, with no time zone.</summary>
        public DateOnly GiftDate { get; }

        /// <summary>The cash amount in integer minor units, or null for a non-cash gift.</summary>
        public long? AmountMinor { get; }

        /// <summary>
        /// The non-cash description as <c>{category}: {description}</c>, never a value, or null for a cash-type gift.
        /// </summary>
        public string? NonCashDescription { get; }

        /// <summary>Whether the IRS requires this acknowledgment or only recommends it.</summary>
        public AcknowledgmentLevel Acknowledgment { get; }

        /// <summary>Which rule path produced this receipt.</summary>
        public ReceiptPath Path { get; }

        /// <summary>The goods-or-services statement, filled from the caller's statement texts.</summary>
        public string Statement { get; }

        /// <summary>
        /// The quid pro quo split and disclosure, for a cash-type gift that came with goods or services; null on every
        /// other path, where no disclosure applies.
        /// </summary>
        public QuidProQuoResult? QuidProQuoResult { get; }

        /// <summary>The findings the rules produced, ordered by code.</summary>
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>Serializes the receipt as indented camelCase JSON, with dates as <c>yyyy-MM-dd</c>.</summary>
        /// <returns>The JSON text. The same receipt always produces the same bytes.</returns>
        public string ToJson()
        {
            return ReceiptJson.Serialize(this);
        }
    }
}
