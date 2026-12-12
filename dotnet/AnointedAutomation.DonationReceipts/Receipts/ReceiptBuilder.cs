// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Receipts
{
    /// <summary>
    /// Turns one gift into the written acknowledgment a donor keeps. The builder decides the acknowledgment level, the
    /// rule path and the exact goods-or-services statement, and reports what is wrong as typed
    /// <see cref="ReceiptFinding"/> values instead of throwing for a normal audit outcome. A non-cash gift is described
    /// as <c>{category}: {description}</c> and never valued (IRS Publication 526). A receipt is data, not HTML: an
    /// <see cref="Abstractions.IReceiptTemplate"/> renders it.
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

            List<GiftBenefit> reportableBenefits = ReportableBenefits(organization, gift);
            ReceiptPath path = PathFor(gift, reportableBenefits);
            string statement = StatementFor(organization, gift, reportableBenefits, options.Texts);

            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            QuidProQuoResult? quidProQuoResult = null;
            if (path == ReceiptPath.QuidProQuo)
            {
                // IRS Publication 1771, "Quid pro quo contributions": a receipt for a payment over 75.00 that came
                // with goods or services states the deductible split right after the goods-or-services sentence, so the
                // donor reads one statement and not two.
                quidProQuoResult = QuidProQuo.Evaluate(gift, options.Texts, organization.IsReligiousOrg);
                findings.AddRange(quidProQuoResult.Findings);
                string? disclosure = quidProQuoResult.Statement;
                if (quidProQuoResult.DisclosureRequired && disclosure != null)
                {
                    statement = statement + " " + disclosure;
                }
            }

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

            DateOnly issuedOn = options.Clock.Today();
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

            findings.Sort(CompareFindings);

            // The EIN is validated by the Organization constructor, so an invalid EIN is an argument error before this
            // method runs and receipt.org-ein-invalid is never reported. A single gift has one amount, so there is
            // nothing for receipt.amount-mismatch to compare: neither code is emitted, and neither is dead weight here.

            // IRS Publication 526, "Noncash Contributions": the acknowledgment describes the property and never
            // values it, so the category names what kind of property was given and no amount is printed.
            string? nonCashDescription = gift.Kind == GiftKind.NonCash
                ? gift.NonCashCategory.ToString() + ": " + gift.Description
                : null;
            AcknowledgmentLevel acknowledgment = AcknowledgmentPolicy.For(gift);
            string receiptNumber = options.Numbering.Next();

            return new Receipt(
                receiptNumber,
                issuedOn,
                organization.LegalName,
                organization.Ein,
                donor.Id,
                donor.DisplayName,
                gift.Id,
                gift.Date,
                gift.AmountMinor,
                nonCashDescription,
                acknowledgment,
                path,
                statement,
                quidProQuoResult,
                findings);
        }

        /// <summary>
        /// The benefits that count as goods or services: substantial, and at a religious organization not an
        /// intangible religious benefit, which IRS Publication 1771 does not treat as goods or services.
        /// </summary>
        private static List<GiftBenefit> ReportableBenefits(Organization organization, Gift gift)
        {
            List<GiftBenefit> benefits = new List<GiftBenefit>();
            for (int i = 0; i < gift.Benefits.Count; i++)
            {
                GiftBenefit benefit = gift.Benefits[i];
                if (benefit.IsInsubstantial)
                {
                    continue;
                }
                // IRS Publication 1771, "Written acknowledgment": a religious organization may state that the only
                // goods or services were intangible religious benefits, so they never trigger the quid pro quo path.
                if (organization.IsReligiousOrg && benefit.IsIntangibleReligious)
                {
                    continue;
                }
                benefits.Add(benefit);
            }
            return benefits;
        }

        /// <summary>Chooses the rule path: property, quid pro quo, or the standard no-benefits receipt.</summary>
        private static ReceiptPath PathFor(Gift gift, List<GiftBenefit> reportableBenefits)
        {
            if (gift.Kind == GiftKind.NonCash)
            {
                return ReceiptPath.NonCash;
            }
            if (reportableBenefits.Count > 0)
            {
                return ReceiptPath.QuidProQuo;
            }
            return ReceiptPath.Standard;
        }

        /// <summary>Chooses and fills the one statement the receipt carries.</summary>
        private static string StatementFor(Organization organization, Gift gift, List<GiftBenefit> reportableBenefits, StatementTexts texts)
        {
            // IRS Publication 1771, "Written acknowledgment": whenever the charity provided goods or services, the
            // acknowledgment describes them and gives a good-faith estimate of their value. The deductible split
            // itself is a later rule; this receipt only states what was provided and what it was worth. The test is
            // the benefits, not the path: a non-cash gift that also came with goods or services owes the same
            // statement, and it must never claim that nothing was provided.
            if (reportableBenefits.Count > 0)
            {
                List<string> descriptions = new List<string>();
                long valueMinor = 0L;
                for (int i = 0; i < reportableBenefits.Count; i++)
                {
                    GiftBenefit benefit = reportableBenefits[i];
                    long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                    if (!fairMarketValueMinor.HasValue)
                    {
                        throw new ArgumentException("Gift " + gift.Id + " benefit '" + benefit.Description + "' needs fairMarketValueMinor.");
                    }
                    descriptions.Add(benefit.Description);
                    valueMinor += fairMarketValueMinor.Value;
                }
                return texts.GoodsOrServicesProvided
                    .Replace("{description}", string.Join(", ", descriptions))
                    .Replace("{value}", MoneyFormat.Usd(valueMinor));
            }

            if (organization.IsReligiousOrg && gift.Benefits.Count > 0)
            {
                bool areAllIntangibleReligious = true;
                for (int i = 0; i < gift.Benefits.Count; i++)
                {
                    if (!gift.Benefits[i].IsIntangibleReligious)
                    {
                        areAllIntangibleReligious = false;
                        break;
                    }
                }
                if (areAllIntangibleReligious)
                {
                    // IRS Publication 1771, "Written acknowledgment": only a religious organization may use this
                    // statement, and only when every benefit is intangible and religious.
                    return texts.IntangibleReligiousBenefits;
                }
            }

            // IRS Publication 1771, "Written acknowledgment": the acknowledgment states whether the charity provided
            // any goods or services, and this is the exact kind of statement for "none".
            return texts.NoGoodsOrServices;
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
    }
}
