// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Serialization;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// One gift on a year-end statement: the receipt number it was acknowledged with, its calendar date, its cash amount
    /// or its property description, and the goods-or-services statement that gift carries. It repeats the receipt, it
    /// does not replace it; a donor still keeps the per-gift acknowledgment.
    /// </summary>
    public sealed class YearEndLine
    {
        /// <summary>Creates a statement line.</summary>
        /// <param name="receiptNumber">The receipt number of the gift. Not null or empty.</param>
        /// <param name="giftDate">The calendar date the gift was given.</param>
        /// <param name="amountMinor">The cash amount in integer minor units, or null for a non-cash gift.</param>
        /// <param name="nonCashDescription">The property description, or null for a cash-type gift.</param>
        /// <param name="statement">The goods-or-services statement the receipt carries. Not null or empty.</param>
        /// <exception cref="ArgumentException">A required text is null or empty.</exception>
        public YearEndLine(string receiptNumber, DateOnly giftDate, long? amountMinor, string? nonCashDescription, string statement)
        {
            if (string.IsNullOrWhiteSpace(receiptNumber))
            {
                throw new ArgumentException("A statement line needs a receipt number.", nameof(receiptNumber));
            }
            if (string.IsNullOrWhiteSpace(statement))
            {
                throw new ArgumentException("A statement line needs the goods or services statement.", nameof(statement));
            }

            ReceiptNumber = receiptNumber;
            GiftDate = giftDate;
            AmountMinor = amountMinor;
            NonCashDescription = nonCashDescription;
            Statement = statement;
        }

        /// <summary>The receipt number of the gift.</summary>
        public string ReceiptNumber { get; }

        /// <summary>The calendar date the gift was given.</summary>
        public DateOnly GiftDate { get; }

        /// <summary>The cash amount in integer minor units, or null for a non-cash gift.</summary>
        public long? AmountMinor { get; }

        /// <summary>The property description of a non-cash gift, or null.</summary>
        public string? NonCashDescription { get; }

        /// <summary>The goods-or-services statement this gift carries.</summary>
        public string Statement { get; }
    }

    /// <summary>
    /// A year-end statement for one donor and one calendar year: the organization, the donor, one line per gift that
    /// falls in the year, the cash total, how many non-cash gifts are listed, the summary sentence and the typed
    /// findings. IRS Publication 1771 sets what a per-gift acknowledgment must say; this statement repeats every gift's
    /// statement, so a donor has one document to file.
    /// </summary>
    public sealed class YearEndStatement
    {
        private readonly IReadOnlyList<YearEndLine> _lines;
        private readonly IReadOnlyList<ReceiptFinding> _findings;

        internal YearEndStatement(
            int year,
            string organizationName,
            string organizationEin,
            string donorId,
            string donorName,
            IReadOnlyList<YearEndLine> lines,
            long totalCashMinor,
            int nonCashGiftCount,
            string statement,
            IReadOnlyList<ReceiptFinding> findings)
        {
            Year = year;
            OrganizationName = organizationName;
            OrganizationEin = organizationEin;
            DonorId = donorId;
            DonorName = donorName;
            _lines = new List<YearEndLine>(lines).AsReadOnly();
            TotalCashMinor = totalCashMinor;
            NonCashGiftCount = nonCashGiftCount;
            Statement = statement;
            _findings = new List<ReceiptFinding>(findings).AsReadOnly();
        }

        /// <summary>The calendar year the statement covers.</summary>
        public int Year { get; }

        /// <summary>The legal name of the charity that issues the statement.</summary>
        public string OrganizationName { get; }

        /// <summary>The charity's employer identification number.</summary>
        public string OrganizationEin { get; }

        /// <summary>The caller's stable donor id.</summary>
        public string DonorId { get; }

        /// <summary>The donor name printed on the statement.</summary>
        public string DonorName { get; }

        /// <summary>The gifts in the year, ordered by gift date and then receipt number.</summary>
        public IReadOnlyList<YearEndLine> Lines { get { return _lines; } }

        /// <summary>The summed cash gifts in integer minor units; non-cash gifts are not valued and not counted.</summary>
        public long TotalCashMinor { get; }

        /// <summary>How many listed gifts were non-cash.</summary>
        public int NonCashGiftCount { get; }

        /// <summary>The summary sentence the statement carries.</summary>
        public string Statement { get; }

        /// <summary>The findings the statement rules produced, ordered by code and subject.</summary>
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>Serializes the statement as indented camelCase JSON, with dates as <c>yyyy-MM-dd</c>.</summary>
        /// <returns>The JSON text. The same statement always produces the same bytes.</returns>
        public string ToJson()
        {
            return StatementJson.Serialize(this);
        }
    }
}
