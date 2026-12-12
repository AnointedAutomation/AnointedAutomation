// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// Builds the year-end statement for one donor and one calendar year from the receipts already issued. The builder
    /// selects the gifts that fall in the year, orders them, totals the cash gifts, repeats each gift's goods-or-services
    /// statement and reports what staff should fix as typed findings. Issues are never guessed: a receipt outside the
    /// year is reported, not stretched, and a non-cash gift is listed without a value.
    /// </summary>
    public static class YearEndStatementBuilder
    {
        /// <summary>
        /// Builds the statement for one donor and one year.
        /// </summary>
        /// <param name="organization">The charity issuing the statement. Not null.</param>
        /// <param name="donor">The donor the statement belongs to. Not null.</param>
        /// <param name="receipts">The receipts issued to that donor, any years included. Not null.</param>
        /// <param name="year">The calendar year to summarize, 1900 to 9999.</param>
        /// <returns>The statement as data.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is outside 1900 to 9999.</exception>
        /// <exception cref="ArgumentException">
        /// An element of <paramref name="receipts"/> is null or belongs to another donor, or the donor has no gift in
        /// the year, so there is no statement to build.
        /// </exception>
        public static YearEndStatement Build(Organization organization, Donor donor, IReadOnlyList<Receipt> receipts, int year)
        {
            if (organization == null)
            {
                throw new ArgumentNullException(nameof(organization));
            }
            if (donor == null)
            {
                throw new ArgumentNullException(nameof(donor));
            }
            if (receipts == null)
            {
                throw new ArgumentNullException(nameof(receipts));
            }
            if (year < 1900 || year > 9999)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "A statement year must be between 1900 and 9999.");
            }

            List<YearEndLine> lines = new List<YearEndLine>();
            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            HashSet<string> seenNumbers = new HashSet<string>(StringComparer.Ordinal);
            long totalCashMinor = 0L;
            int nonCashGiftCount = 0;

            for (int i = 0; i < receipts.Count; i++)
            {
                Receipt receipt = receipts[i];
                if (receipt == null)
                {
                    throw new ArgumentException("A receipt must not be null.", nameof(receipts));
                }
                if (!string.Equals(receipt.DonorId, donor.Id, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "Receipt " + receipt.ReceiptNumber + " belongs to donor " + receipt.DonorId + ", not " + donor.Id + ".",
                        nameof(receipts));
                }

                if (receipt.GiftDate.Year != year)
                {
                    // A gift in another year belongs to that year's statement. Saying so is a note for staff, not a
                    // reason to build a wrong total.
                    findings.Add(new ReceiptFinding(
                        "statement.gift-outside-year",
                        ReceiptSeverity.Info,
                        "Receipt " + receipt.ReceiptNumber + " is dated " + receipt.GiftDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + " and is not part of the " + year + " statement.",
                        receipt.GiftId));
                    continue;
                }

                if (!seenNumbers.Add(receipt.ReceiptNumber))
                {
                    // Two gifts with one receipt number would let a donor claim the same acknowledgment twice.
                    findings.Add(new ReceiptFinding(
                        "statement.duplicate-receipt",
                        ReceiptSeverity.Error,
                        "Receipt number " + receipt.ReceiptNumber + " appears more than once in the " + year + " statement.",
                        receipt.GiftId));
                }

                lines.Add(new YearEndLine(receipt.ReceiptNumber, receipt.GiftDate, receipt.AmountMinor, receipt.NonCashDescription, receipt.Statement));
                long? amountMinor = receipt.AmountMinor;
                if (amountMinor.HasValue)
                {
                    totalCashMinor += amountMinor.Value;
                }
                else
                {
                    nonCashGiftCount++;
                }
            }

            if (lines.Count == 0)
            {
                throw new ArgumentException("Donor " + donor.Id + " has no receipt in " + year + ", so there is no statement to build.");
            }

            lines.Sort(CompareLines);
            findings.Sort(CompareFindings);

            string statement = "This statement lists the gifts " + donor.DisplayName + " made to " + organization.LegalName
                + " during " + year + ". Each line states what, if anything, was provided in exchange for that gift.";
            return new YearEndStatement(
                year,
                organization.LegalName,
                organization.Ein,
                donor.Id,
                donor.DisplayName,
                lines,
                totalCashMinor,
                nonCashGiftCount,
                statement,
                findings);
        }

        /// <summary>Orders lines by gift date, then receipt number ordinally, so the same inputs give the same order.</summary>
        private static int CompareLines(YearEndLine left, YearEndLine right)
        {
            int byDate = left.GiftDate.CompareTo(right.GiftDate);
            if (byDate != 0)
            {
                return byDate;
            }

            return string.CompareOrdinal(left.ReceiptNumber, right.ReceiptNumber);
        }

        /// <summary>Orders findings by code, then subject, then message.</summary>
        private static int CompareFindings(ReceiptFinding left, ReceiptFinding right)
        {
            int byCode = string.CompareOrdinal(left.Code, right.Code);
            if (byCode != 0)
            {
                return byCode;
            }

            string leftSubject = left.SubjectId == null ? string.Empty : left.SubjectId;
            string rightSubject = right.SubjectId == null ? string.Empty : right.SubjectId;
            int bySubject = string.CompareOrdinal(leftSubject, rightSubject);
            if (bySubject != 0)
            {
                return bySubject;
            }

            return string.CompareOrdinal(left.Message, right.Message);
        }
    }
}
