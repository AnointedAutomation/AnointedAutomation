// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using AnointedAutomation.DonationReceipts.Serialization;
using AnointedAutomation.DonationReceipts.Statements;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// One household's giving for one calendar year as data: the members and their totals, one line per gift with the
    /// statement that gift needs, the combined cash and deductible totals and the findings the rules produced. IRS
    /// Publication 1771 allows one acknowledgment to cover several gifts when it states what each gift needs, so this
    /// one document serves a donor's year. It is built by <see cref="StatementBuilder"/> and rendered by a template.
    /// </summary>
    public sealed class YearEndStatement
    {
        private readonly IReadOnlyList<ReceiptFinding> _findings;
        private readonly IReadOnlyList<StatementLine> _lines;
        private readonly IReadOnlyList<MemberTotals> _members;

        /// <summary>Creates a year-end statement. The builder constructs it; a caller reads it.</summary>
        /// <param name="householdId">The household that receives the statement.</param>
        /// <param name="year">The calendar year the statement covers.</param>
        /// <param name="issuedOn">The date the statement was issued, from the caller's clock.</param>
        /// <param name="organization">The charity that received the gifts. Not null.</param>
        /// <param name="members">The members and their totals, sorted by donor id. The list is copied.</param>
        /// <param name="lines">The gift lines, in date then gift id order. The list is copied.</param>
        /// <param name="totals">The household totals and findings. Not null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        /// <exception cref="ArgumentException">The household id is missing, the year is outside 1 to 9999, or a count is negative.</exception>
        internal YearEndStatement(
            string householdId,
            int year,
            DateOnly issuedOn,
            Organization organization,
            IReadOnlyList<MemberTotals> members,
            IReadOnlyList<StatementLine> lines,
            Totals totals)
        {
            if (string.IsNullOrWhiteSpace(householdId))
            {
                throw new ArgumentException("A year-end statement needs a household id.", nameof(householdId));
            }
            if (year < 1 || year > 9999)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "The year must be a four-digit calendar year.");
            }
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }
            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }
            if (totals == null)
            {
                throw new ArgumentNullException(nameof(totals));
            }
            if (totals.NonCashCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totals), "totals.NonCashCount cannot be negative.");
            }
            if (totals.ExcludedGiftCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totals), "totals.ExcludedGiftCount cannot be negative.");
            }

            HouseholdId = householdId;
            Year = year;
            IssuedOn = issuedOn;
            OrganizationName = organization.LegalName;
            OrganizationEin = organization.Ein;
            SignerName = organization.SignerName;
            SignerTitle = organization.SignerTitle;
            _members = new List<MemberTotals>(members).AsReadOnly();
            _lines = new List<StatementLine>(lines).AsReadOnly();
            CashTotalMinor = totals.CashTotalMinor;
            DeductibleTotalMinor = totals.DeductibleTotalMinor;
            NonCashCount = totals.NonCashCount;
            ExcludedGiftCount = totals.ExcludedGiftCount;
            _findings = new List<ReceiptFinding>(totals.Findings).AsReadOnly();
        }

        /// <summary>The cash given by the whole household in integer minor units.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public long CashTotalMinor { get; }

        /// <summary>The part of that cash the household may deduct, after any quid pro quo reductions.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public long DeductibleTotalMinor { get; }

        /// <summary>How many of the household's gifts fall outside the year and were left out.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public int ExcludedGiftCount { get; }

        /// <summary>The findings the rules produced, ordered by code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>The household that receives the statement.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string HouseholdId { get; }

        /// <summary>The date the statement was issued, from the caller's clock.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateOnly IssuedOn { get; }

        /// <summary>The gift lines, in date then gift id order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public IReadOnlyList<StatementLine> Lines { get { return _lines; } }

        /// <summary>The members and their totals, sorted by donor id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<MemberTotals> Members { get { return _members; } }

        /// <summary>How many non-cash gifts the household gave in the year, which has no dollar total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public int NonCashCount { get; }

        /// <summary>The charity's employer identification number, in <c>NN-NNNNNNN</c> form.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string OrganizationEin { get; }

        /// <summary>The legal name of the charity.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string OrganizationName { get; }

        /// <summary>The name of the person who signs the statement, when the organization has one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonIgnore]
        public string? SignerName { get; }

        /// <summary>The title of the person who signs the statement, when the organization has one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonIgnore]
        public string? SignerTitle { get; }

        /// <summary>The calendar year the statement covers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Year { get; }

        /// <summary>Serializes the statement as indented camelCase JSON, with dates as <c>yyyy-MM-dd</c>.</summary>
        /// <returns>The JSON text. The same statement always produces the same bytes.</returns>
        public string ToJson()
        {
            return ReceiptJson.Serialize(this);
        }

        /// <summary>The household-wide totals and findings the builder adds to the members and lines.</summary>
        internal sealed class Totals
        {
            /// <summary>The cash given by the whole household in integer minor units.</summary>
            internal required long CashTotalMinor { get; init; }

            /// <summary>The deductible part for the whole household in integer minor units.</summary>
            internal required long DeductibleTotalMinor { get; init; }

            /// <summary>How many of the household's gifts fall outside the year.</summary>
            internal required int ExcludedGiftCount { get; init; }

            /// <summary>The findings the rules produced, ordered by code. Not null.</summary>
            internal required IReadOnlyList<ReceiptFinding> Findings { get; init; }

            /// <summary>How many non-cash gifts the household gave in the year.</summary>
            internal required int NonCashCount { get; init; }
        }
    }
}
