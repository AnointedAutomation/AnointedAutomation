// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// Builds one year-end giving statement per household: every gift of the calendar year in date then id order, the
    /// exact statement each gift needs, a deductible total after any quid pro quo reduction and the totals of each
    /// member. IRS Publication 1771 allows one acknowledgment to cover several gifts when it states what each gift
    /// needs, so the statement is that one document. Everything is integer minor units and stable order.
    /// </summary>
    public static class StatementBuilder
    {
        /// <summary>Builds the statements for one calendar year.</summary>
        /// <param name="organization">The charity that received the gifts. Not null.</param>
        /// <param name="donors">Every donor to group into households. Not null.</param>
        /// <param name="gifts">Every gift to consider; a gift outside the year is left out and counted. Not null.</param>
        /// <param name="year">The calendar year the statements cover.</param>
        /// <param name="options">Statement texts, clock, household rules and the optional filing deadline. Not null.</param>
        /// <returns>One statement per household, ordered by household id.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">
        /// A donor or gift is null, a donor id repeats, a gift names a donor that was not passed, or the gifts of one
        /// household mix currencies or are not in US dollars.
        /// </exception>
        public static IReadOnlyList<YearEndStatement> Build(
            Organization organization,
            IEnumerable<Donor> donors,
            IEnumerable<Gift> gifts,
            int year,
            StatementOptions options)
        {
            ArgumentNullException.ThrowIfNull(organization);
            ArgumentNullException.ThrowIfNull(donors);
            ArgumentNullException.ThrowIfNull(gifts);
            ArgumentNullException.ThrowIfNull(options);
            if (year < 1 || year > 9999)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "The year must be a four-digit calendar year.");
            }

            List<Donor> donorList = new List<Donor>();
            Dictionary<string, Donor> donorById = new Dictionary<string, Donor>(StringComparer.Ordinal);
            foreach (Donor donor in donors)
            {
                if (donor == null)
                {
                    throw new ArgumentException("A donor must not be null.", nameof(donors));
                }
                if (!donorById.TryAdd(donor.Id, donor))
                {
                    throw new ArgumentException("Donor id " + donor.Id + " appears more than once.");
                }

                donorList.Add(donor);
            }

            Dictionary<string, List<Gift>> giftsByDonor = GroupGifts(gifts, donorById);

            HouseholdResult households = HouseholdResolver.Resolve(donorList, options.Households);
            DateOnly issuedOn = options.Clock.Today();

            List<YearEndStatement> statements = new List<YearEndStatement>(households.Households.Count);
            for (int h = 0; h < households.Households.Count; h++)
            {
                statements.Add(BuildOne(organization, households.Households[h], giftsByDonor, year, issuedOn, options));
            }

            statements.Sort(CompareStatements);
            return statements.AsReadOnly();
        }

        /// <summary>Adds the findings that apply to a whole statement.</summary>
        /// <param name="findings">Receives the findings.</param>
        /// <param name="lines">The statement lines.</param>
        /// <param name="household">The household.</param>
        /// <param name="year">The year.</param>
        /// <param name="issuedOn">The issue date.</param>
        /// <param name="options">The statement options.</param>
        private static void AddStatementFindings(List<ReceiptFinding> findings, List<StatementLine> lines, Household household, int year, DateOnly issuedOn, StatementOptions options)
        {
            if (lines.Count == 0)
            {
                findings.Add(new ReceiptFinding(
                    "statement.no-gifts",
                    ReceiptSeverity.Info,
                    "Household " + household.Id + " has no gifts in " + YearText(year) + "; the statement is still issued.",
                    household.Id));
            }

            DateOnly? donorFilingDeadline = options.DonorFilingDeadline;
            if (donorFilingDeadline.HasValue && issuedOn > donorFilingDeadline.Value)
            {
                // IRS Publication 1771: the acknowledgment serves only the gifts the donor receives in time. When the
                // caller knows the filing date, every required line issued after it is a warning.
                for (int i = 0; i < lines.Count; i++)
                {
                    StatementLine line = lines[i];
                    if (line.Acknowledgment == AcknowledgmentLevel.Required)
                    {
                        findings.Add(new ReceiptFinding(
                            "statement.over-250-without-acknowledgment",
                            ReceiptSeverity.Warning,
                            "Statement for household " + household.Id + " was issued on " + DateText(issuedOn) + ", after the donor's likely filing deadline of " + DateText(donorFilingDeadline.Value) + ", so gift " + line.GiftId + " may not have a timely acknowledgment.",
                            line.GiftId));
                    }
                }
            }
        }

        /// <summary>Builds the statement of one household.</summary>
        /// <param name="organization">The organization.</param>
        /// <param name="household">The household.</param>
        /// <param name="giftsByDonor">The gifts of each donor.</param>
        /// <param name="year">The year.</param>
        /// <param name="issuedOn">The issue date.</param>
        /// <param name="options">The statement options.</param>
        /// <returns>The statement of the household.</returns>
        private static YearEndStatement BuildOne(
            Organization organization,
            Household household,
            Dictionary<string, List<Gift>> giftsByDonor,
            int year,
            DateOnly issuedOn,
            StatementOptions options)
        {
            List<MemberTotals> members = new List<MemberTotals>(household.Members.Count);
            List<StatementLine> lines = new List<StatementLine>();
            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            List<List<Gift>> includedByMember = IncludeGifts(household, giftsByDonor, year, out int excludedGiftCount);

            for (int m = 0; m < household.Members.Count; m++)
            {
                Donor member = household.Members[m].Donor;
                List<Gift> included = includedByMember[m];

                long cashTotalMinor = 0L;
                long deductibleTotalMinor = 0L;
                int nonCashCount = 0;
                for (int i = 0; i < included.Count; i++)
                {
                    Gift gift = included[i];
                    ReceiptRuleResult rules = ReceiptRules.Evaluate(organization, gift, options.Texts);
                    long? deductibleMinor = null;
                    if (gift.Kind == GiftKind.NonCash)
                    {
                        nonCashCount++;
                    }
                    else
                    {
                        long? amountMinor = gift.AmountMinor;
                        if (!amountMinor.HasValue)
                        {
                            // The model rejects a cash-type gift without an amount, so this cannot happen for a gift
                            // built through its constructor; a silent zero would be worse than an error.
                            throw new ArgumentException("Gift " + gift.Id + " is a cash-type gift without amountMinor.");
                        }

                        // IRS Publication 526: the donor subtracts the value of goods or services, so the deductible
                        // part of the line is the payment less that value, never below zero.
                        deductibleMinor = QuidProQuo.Evaluate(gift, options.Texts, organization.IsReligiousOrg).DeductibleMinor;
                        cashTotalMinor += amountMinor.Value;
                        deductibleTotalMinor += deductibleMinor.Value;
                    }

                    lines.Add(new StatementLine(
                        member.Id, gift, rules, deductibleMinor));

                    if (string.IsNullOrWhiteSpace(rules.Statement))
                    {
                        // IRS Publication 1771: a line without a goods-or-services statement cannot support the
                        // deduction for that gift, so it is an error rather than a silent pass.
                        findings.Add(new ReceiptFinding(
                            "statement.gift-missing-statement",
                            ReceiptSeverity.Error,
                            "Statement line for gift " + gift.Id + " has no goods or services statement.",
                            gift.Id));
                    }
                }

                members.Add(new MemberTotals(member.Id, cashTotalMinor, deductibleTotalMinor, nonCashCount));
            }

            AddStatementFindings(findings, lines, household, year, issuedOn, options);

            findings.Sort(CompareFindings);

            long householdCashTotalMinor = 0L;
            long householdDeductibleTotalMinor = 0L;
            int householdNonCashCount = 0;
            for (int i = 0; i < members.Count; i++)
            {
                householdCashTotalMinor += members[i].CashTotalMinor;
                householdDeductibleTotalMinor += members[i].DeductibleTotalMinor;
                householdNonCashCount += members[i].NonCashCount;
            }

            return new YearEndStatement(
                household.Id,
                year,
                (issuedOn, organization),
                members,
                lines,
                (householdCashTotalMinor, householdDeductibleTotalMinor, householdNonCashCount, excludedGiftCount),
                findings);
        }

        /// <summary>Orders findings by code, then subject, then message.</summary>
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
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

        /// <summary>Orders gift lines by date, then gift id ordinally, so the same gifts always print the same way.</summary>
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
        private static int CompareGifts(Gift left, Gift right)
        {
            int byDate = left.Date.CompareTo(right.Date);
            if (byDate != 0)
            {
                return byDate;
            }

            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>Orders statements by household id ordinally.</summary>
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
        private static int CompareStatements(YearEndStatement left, YearEndStatement right)
        {
            return string.CompareOrdinal(left.HouseholdId, right.HouseholdId);
        }

        /// <summary>Formats a date as <c>yyyy-MM-dd</c> without the caller's culture.</summary>
        /// <param name="date">The date.</param>
        /// <returns>The date as yyyy-MM-dd.</returns>
        private static string DateText(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>The gifts of one donor, or an empty list when the donor gave nothing.</summary>
        /// <param name="giftsByDonor">The gifts of each donor.</param>
        /// <param name="donorId">The donor id.</param>
        /// <returns>The gifts of the donor, empty when there are none.</returns>
        private static List<Gift> GiftsOf(Dictionary<string, List<Gift>> giftsByDonor, string donorId)
        {
            List<Gift>? gifts;
            if (giftsByDonor.TryGetValue(donorId, out gifts))
            {
                return gifts;
            }

            return new List<Gift>();
        }

        /// <summary>Groups gifts by donor, checking each against the known donors.</summary>
        /// <param name="gifts">The gifts.</param>
        /// <param name="donorById">The donors by id.</param>
        /// <returns>The gifts of each donor.</returns>
        private static Dictionary<string, List<Gift>> GroupGifts(IEnumerable<Gift> gifts, Dictionary<string, Donor> donorById)
        {
            Dictionary<string, List<Gift>> giftsByDonor = new Dictionary<string, List<Gift>>(StringComparer.Ordinal);
            foreach (Gift gift in gifts)
            {
                if (gift == null)
                {
                    throw new ArgumentException("A gift must not be null.", nameof(gifts));
                }
                if (!donorById.ContainsKey(gift.DonorId))
                {
                    throw new ArgumentException("Gift " + gift.Id + " references unknown donor " + gift.DonorId + ".");
                }

                List<Gift>? donorGifts;
                if (!giftsByDonor.TryGetValue(gift.DonorId, out donorGifts))
                {
                    donorGifts = new List<Gift>();
                    giftsByDonor.Add(gift.DonorId, donorGifts);
                }

                donorGifts.Add(gift);
            }
            return giftsByDonor;
        }

        /// <summary>Selects the gifts of a household for a year.</summary>
        /// <param name="household">The household.</param>
        /// <param name="giftsByDonor">The gifts of each donor.</param>
        /// <param name="year">The year.</param>
        /// <param name="excludedGiftCount">Receives the number of gifts left out.</param>
        /// <returns>The included gifts, grouped by donor.</returns>
        private static List<List<Gift>> IncludeGifts(Household household, Dictionary<string, List<Gift>> giftsByDonor, int year, out int excludedGiftCount)
        {
            excludedGiftCount = 0;

            // The year and the currency belong to the household, not to one member: a couple that gave in two currencies
            // must hear that, so every member's included gifts are gathered before any total is added up.
            List<List<Gift>> includedByMember = new List<List<Gift>>(household.Members.Count);
            List<Gift> householdGifts = new List<Gift>();
            for (int m = 0; m < household.Members.Count; m++)
            {
                Donor member = household.Members[m].Donor;
                List<Gift> donorGifts = GiftsOf(giftsByDonor, member.Id);

                List<Gift> included = new List<Gift>();
                for (int i = 0; i < donorGifts.Count; i++)
                {
                    Gift gift = donorGifts[i];
                    if (gift.Date.Year == year)
                    {
                        included.Add(gift);
                    }
                    else
                    {
                        // The year is chosen by the gift's own calendar date, so a gift given on 31 December stays in
                        // the year it was given. It is left out and counted, never moved and never an error.
                        excludedGiftCount++;
                    }
                }

                included.Sort(CompareGifts);
                includedByMember.Add(included);
                householdGifts.AddRange(included);
            }

            RequireOneCurrency(household.Id, householdGifts);
            return includedByMember;
        }

        /// <summary>
        /// Proves the included gifts of one household share one currency and that it is US dollars, so no statement adds
        /// dollars to another currency.
        /// </summary>
        /// <param name="householdId">The household id.</param>
        /// <param name="included">The gifts on the statement.</param>
        private static void RequireOneCurrency(string householdId, List<Gift> included)
        {
            List<string> currencies = new List<string>();
            for (int i = 0; i < included.Count; i++)
            {
                string currency = included[i].Currency;
                if (!currencies.Contains(currency))
                {
                    currencies.Add(currency);
                }
            }

            if (currencies.Count > 1)
            {
                currencies.Sort(StringComparer.Ordinal);
                throw new ArgumentException("Statement for household " + householdId + " mixes currencies " + currencies[0] + " and " + currencies[1] + ".");
            }

            if (currencies.Count == 1 && !string.Equals(currencies[0], "USD", StringComparison.Ordinal))
            {
                // IRS Publication 1771: the thresholds are US dollar amounts, so a statement of another currency has no
                // rule this library can apply. The message names the gift so the caller can find it.
                throw new ArgumentException("Gift " + included[0].Id + " currency " + included[0].Currency + " is not USD; IRS receipt rules apply to USD only.");
            }
        }

        /// <summary>Formats the year without the caller's culture.</summary>
        /// <param name="year">The year.</param>
        /// <returns>The year as text.</returns>
        private static string YearText(int year)
        {
            return year.ToString(CultureInfo.InvariantCulture);
        }
    }
}
