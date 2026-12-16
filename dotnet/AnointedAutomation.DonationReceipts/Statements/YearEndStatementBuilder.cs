// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// Builds one household's year-end statement from receipts that were already issued. A gift from another year is
    /// left out and counted, the lines stay in date then gift id order, and the totals are integer minor units.
    /// </summary>
    public static class YearEndStatementBuilder
    {
        /// <summary>Builds the year-end statement of one donor from the receipts that were issued.</summary>
        /// <param name="organization">The charity that issued the receipts. Not null.</param>
        /// <param name="donor">The donor the statement covers. Not null.</param>
        /// <param name="receipts">The receipts to consider; a receipt outside the year is left out and counted. Not null.</param>
        /// <param name="year">The calendar year the statement covers.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A receipt is null, no receipt was passed, or the year is outside 1 to 9999.</exception>
        public static YearEndStatement Build(
            Organization organization,
            Donor donor,
            IEnumerable<Receipt> receipts,
            int year)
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
            if (year < 1 || year > 9999)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "The year must be a four-digit calendar year.");
            }

            List<Receipt> all = new List<Receipt>();
            foreach (Receipt receipt in receipts)
            {
                if (receipt == null)
                {
                    throw new ArgumentException("A receipt must not be null.", nameof(receipts));
                }

                all.Add(receipt);
            }

            if (all.Count == 0)
            {
                throw new ArgumentException("A year-end statement needs at least one receipt.", nameof(receipts));
            }

            List<Receipt> included = new List<Receipt>();
            int excludedGiftCount = 0;
            DateOnly issuedOn = all[0].IssuedOn;
            for (int i = 0; i < all.Count; i++)
            {
                Receipt receipt = all[i];
                if (receipt.IssuedOn > issuedOn)
                {
                    issuedOn = receipt.IssuedOn;
                }

                if (receipt.GiftDate.Year == year)
                {
                    included.Add(receipt);
                }
                else
                {
                    excludedGiftCount++;
                }
            }

            included.Sort(CompareReceipts);

            List<StatementLine> lines = new List<StatementLine>(included.Count);
            long cashTotalMinor = 0L;
            long deductibleTotalMinor = 0L;
            int nonCashCount = 0;
            for (int i = 0; i < included.Count; i++)
            {
                Receipt receipt = included[i];
                GiftKind kind = receipt.AmountMinor.HasValue ? GiftKind.Cash : GiftKind.NonCash;
                long? deductibleMinor = null;
                if (receipt.AmountMinor.HasValue)
                {
                    cashTotalMinor += receipt.AmountMinor.Value;
                    if (receipt.QuidProQuoResult != null)
                    {
                        deductibleMinor = receipt.QuidProQuoResult.DeductibleMinor;
                    }
                    else
                    {
                        deductibleMinor = receipt.AmountMinor.Value;
                    }

                    deductibleTotalMinor += deductibleMinor.Value;
                }
                else
                {
                    nonCashCount++;
                }

                lines.Add(new StatementLine(
                    donor.Id,
                    receipt.GiftId,
                    receipt.GiftDate,
                    kind,
                    receipt.AmountMinor,
                    receipt.NonCashDescription,
                    deductibleMinor,
                    receipt.Acknowledgment,
                    receipt.Statement));
            }

            List<MemberTotals> members = new List<MemberTotals>(1);
            members.Add(new MemberTotals(donor.Id, cashTotalMinor, deductibleTotalMinor, nonCashCount));

            string householdId = donor.HouseholdId != null && donor.HouseholdId.Length > 0
                ? donor.HouseholdId
                : "hh-" + donor.Id;

            return new YearEndStatement(
                householdId,
                year,
                issuedOn,
                organization.LegalName,
                organization.Ein,
                members,
                lines,
                cashTotalMinor,
                deductibleTotalMinor,
                nonCashCount,
                excludedGiftCount,
                new List<ReceiptFinding>());
        }

        /// <summary>Orders receipts by gift date, then gift id ordinally, so the same gifts print the same way.</summary>
        private static int CompareReceipts(Receipt left, Receipt right)
        {
            int byDate = left.GiftDate.CompareTo(right.GiftDate);
            if (byDate != 0)
            {
                return byDate;
            }

            return string.CompareOrdinal(left.GiftId, right.GiftId);
        }
    }
}
