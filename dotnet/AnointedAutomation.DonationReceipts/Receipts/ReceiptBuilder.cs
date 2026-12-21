// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Receipts
{
    /// <summary>
    /// Turns one gift into the written acknowledgment a donor keeps. The builder decides the acknowledgment level, the
    /// rule path and the exact goods-or-services statement through <see cref="ReceiptRules"/>, and reports what is
    /// wrong as typed <see cref="ReceiptFinding"/> values instead of throwing for a normal audit outcome. A receipt is
    /// data, not HTML: an <see cref="Abstractions.IReceiptTemplate"/> renders it.
    /// </summary>
    public static class ReceiptBuilder
    {
        /// <summary>Builds the acknowledgment for one gift.</summary>
        /// <param name="organization">The charity issuing the acknowledgment. Not null.</param>
        /// <param name="donor">The donor the gift belongs to. Not null.</param>
        /// <param name="gift">The gift to acknowledge. Not null.</param>
        /// <param name="options">Statement texts, clock, numbering and the optional filing deadline. Not null.</param>
        /// <returns>The acknowledgment as data.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">
        /// The gift belongs to another donor, its currency is not USD, or a statement cannot be written because a
        /// benefit that needs a value has none.
        /// </exception>
        public static Receipt Build(Organization organization, Donor donor, Gift gift, ReceiptOptions options)
        {
            ValidateArguments(organization, donor, gift, options);

            ReceiptRuleResult rules = ReceiptRules.Evaluate(organization, gift, options.Texts);
            string statement = rules.Statement;
            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            QuidProQuoResult? quidProQuoResult = null;
            if (rules.Path == ReceiptPath.QuidProQuo)
            {
                // IRS Publication 1771, "Quid pro quo contributions": a receipt for a payment over 75.00 that came
                // with goods or services states the deductible split right after the goods-or-services sentence, so the
                // donor reads one statement and not two.
                quidProQuoResult = QuidProQuo.Evaluate(gift, options.Texts, organization.IsReligiousOrg);
                findings.AddRange(quidProQuoResult.Findings);
                statement = AppendDisclosure(statement, quidProQuoResult);
            }

            DateOnly issuedOn = options.Clock.Today();
            AddFindings(gift, issuedOn, options, statement, findings);
            findings.Sort(CompareFindings);

            // The EIN is validated by the Organization constructor, so an invalid EIN is an argument error before this
            // method runs and receipt.org-ein-invalid is never reported. A single gift has one amount, so there is
            // nothing for receipt.amount-mismatch to compare: neither code is emitted, and neither is dead weight here.

            string receiptNumber = options.Numbering.Next();
            return new Receipt(
                receiptNumber,
                issuedOn,
                organization,
                donor,
                gift,
                rules,
                new Receipt.Details
                {
                    Findings = findings,
                    QuidProQuoResult = quidProQuoResult,
                    Statement = statement
                });
        }

        /// <summary>Adds the missing-statement and late-receipt findings in the order the rules define.</summary>
        private static void AddFindings(Gift gift, DateOnly issuedOn, ReceiptOptions options, string statement, List<ReceiptFinding> findings)
        {
            if (string.IsNullOrWhiteSpace(statement))
            {
                // IRS Publication 1771, "Written acknowledgment": an acknowledgment with no goods-or-services
                // statement cannot support the deduction, so an empty text is an error, not a silent pass.
                findings.Add(new ReceiptFinding(
                    "receipt.missing-statement",
                    ReceiptSeverity.Error,
                    "Receipt for gift " + gift.Id + " has no goods or services statement.",
                    gift.Id));
            }

            DateOnly? donorFilingDeadline = options.DonorFilingDeadline;
            if (donorFilingDeadline.HasValue && issuedOn > donorFilingDeadline.Value)
            {
                // IRS Publication 1771, "Written acknowledgment": the acknowledgment is contemporaneous only if the
                // donor has it by the earlier of the filing date or the due date. The caller supplies that date; the
                // rule is off when it is null.
                findings.Add(new ReceiptFinding(
                    "receipt.timing",
                    ReceiptSeverity.Warning,
                    "Receipt for gift " + gift.Id + " was issued on " + DateText(issuedOn) + ", after the donor's likely filing deadline of " + DateText(donorFilingDeadline.Value) + ".",
                    gift.Id));
            }
        }

        /// <summary>Appends the disclosure to the goods-or-services statement when the split must be shown.</summary>
        private static string AppendDisclosure(string statement, QuidProQuoResult result)
        {
            string? disclosure = result.Statement;
            if (result.DisclosureRequired && disclosure != null)
            {
                return statement + " " + disclosure;
            }

            return statement;
        }

        /// <summary>Orders findings by code, so the same inputs always produce the same list.</summary>
        private static int CompareFindings(ReceiptFinding left, ReceiptFinding right)
        {
            return string.Compare(left.Code, right.Code, StringComparison.Ordinal);
        }

        /// <summary>Formats a date as <c>yyyy-MM-dd</c> without the caller's culture.</summary>
        private static string DateText(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Rejects arguments that cannot make a receipt before any numbering or clock is used.</summary>
        private static void ValidateArguments(Organization organization, Donor donor, Gift gift, ReceiptOptions options)
        {
            if (organization == null)
            {
                throw new ArgumentNullException(nameof(organization));
            }
            if (donor == null)
            {
                throw new ArgumentNullException(nameof(donor));
            }
            if (gift == null)
            {
                throw new ArgumentNullException(nameof(gift));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (!string.Equals(gift.DonorId, donor.Id, StringComparison.Ordinal))
            {
                throw new ArgumentException("Gift " + gift.Id + " belongs to donor " + gift.DonorId + ", not " + donor.Id + ".");
            }

            // IRS Publication 1771, "Written acknowledgment": the thresholds are US dollar amounts, so a gift in any
            // other currency has no receipt rule this library can apply. Fail fast rather than convert.
            if (!string.Equals(gift.Currency, "USD", StringComparison.Ordinal))
            {
                throw new ArgumentException("Gift " + gift.Id + " currency " + gift.Currency + " is not USD; IRS receipt rules apply to USD only.");
            }
        }
    }
}
