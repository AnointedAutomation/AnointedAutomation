// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Reconciliation;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Year-end giving cleanup and statement data export recipe. Composes donor dedupe, per-fund
    /// gift/deposit reconciliation and per-donor totals. Produces data only (no statement wording,
    /// no tax claim). Local-only synthetic inputs; no network, no clock.
    /// </summary>
    public static class YearEndGivingCleanupRecipe
    {
        /// <summary>The recipe id.</summary>
        public const string RecipeId = "year-end-giving-cleanup";

        /// <summary>The recipe version.</summary>
        public const string RecipeVersion = "1.0.0";

        /// <summary>Creates the editable sample recipe spec (input mappings + parameters).</summary>
        /// <returns>The versioned sample spec.</returns>
        public static YearEndGivingRecipeSpec CreateSpec()
        {
            return new YearEndGivingRecipeSpec(
                RecipeId,
                RecipeVersion,
                "Year-end giving cleanup and statement data export",
                2025,
                0);
        }

        /// <summary>
        /// Runs the recipe. Every gift is accounted for as counted or excepted. Per-donor/per-fund totals
        /// are exact decimal sums of counted gifts in the requested year. Deposit reconciliation is per fund.
        /// </summary>
        /// <param name="spec">Versioned recipe spec.</param>
        /// <param name="donors">Donor rows.</param>
        /// <param name="gifts">Gift rows.</param>
        /// <param name="deposits">Deposit rows.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Deterministic result with totals, exceptions, review queue and reconciliation.</returns>
        public static Task<YearEndGivingResult> RunAsync(
            YearEndGivingRecipeSpec spec,
            IReadOnlyList<YearEndDonorRow> donors,
            IReadOnlyList<YearEndGiftRow> gifts,
            IReadOnlyList<YearEndDepositRow> deposits,
            CancellationToken cancellationToken)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (donors == null) { throw new ArgumentNullException(nameof(donors)); }
            if (gifts == null) { throw new ArgumentNullException(nameof(gifts)); }
            if (deposits == null) { throw new ArgumentNullException(nameof(deposits)); }
            cancellationToken.ThrowIfCancellationRequested();
            spec.Validate();

            Dictionary<string, YearEndDonorRow> donorById = ReadDonors(donors);
            DonorResolution resolution = ResolveDonors(donorById);
            List<GiftExceptionRow> exceptions = new List<GiftExceptionRow>();
            List<CountedGiftRow> counted = new List<CountedGiftRow>();
            ProcessGifts(spec, gifts, donorById, resolution, counted, exceptions, cancellationToken);
            List<DepositRecordRow> depositRecords = ReadDeposits(spec, deposits);
            ReconciliationBuild reconciliation = BuildDepositReconciliation(counted, depositRecords, exceptions);
            IReadOnlyList<DonorTotalRow> totals = BuildDonorTotals(reconciliation.CountedGifts);
            IReadOnlyList<GiftExceptionRow> orderedExceptions = OrderExceptions(exceptions);
            IReadOnlyList<DonorReviewRow> review = BuildReviewRows(resolution);
            ValidateAccounting(gifts.Count, reconciliation.CountedGifts.Count, orderedExceptions.Count);

            YearEndGivingResult result = new YearEndGivingResult(
                spec,
                totals,
                orderedExceptions,
                review,
                reconciliation.Rows,
                gifts.Count,
                reconciliation.CountedGifts.Count,
                orderedExceptions.Count);
            return Task.FromResult(result);
        }

        private static Dictionary<string, YearEndDonorRow> ReadDonors(IReadOnlyList<YearEndDonorRow> donors)
        {
            Dictionary<string, YearEndDonorRow> map = new Dictionary<string, YearEndDonorRow>(StringComparer.Ordinal);
            for (int index = 0; index < donors.Count; index++)
            {
                YearEndDonorRow row = donors[index];
                if (row == null) { throw new ArgumentException("The donors contain a null entry at index " + index + ".", nameof(donors)); }
                string id = Require(row.DonorId, "donor_id", "donors", index);
                if (map.ContainsKey(id)) { throw new ArgumentException("The donors input contains duplicate donor_id '" + id + "'.", nameof(donors)); }
                Require(row.DisplayName, "display_name", "donors", index);
                map[id] = row;
            }

            return map;
        }

        private static DonorResolution ResolveDonors(Dictionary<string, YearEndDonorRow> donorById)
        {
            Dictionary<string, string> donorToCanonical = new Dictionary<string, string>(StringComparer.Ordinal);
            List<DonorReviewRow> duplicateGroups = new List<DonorReviewRow>();
            List<DonorReviewRow> ambiguousGroups = new List<DonorReviewRow>();
            HashSet<string> assigned = new HashSet<string>(StringComparer.Ordinal);
            List<YearEndDonorRow> ordered = donorById.Values.OrderBy(v => v.DonorId, StringComparer.Ordinal).ToList();
            for (int index = 0; index < ordered.Count; index++)
            {
                YearEndDonorRow donor = ordered[index];
                if (assigned.Contains(donor.DonorId)) { continue; }
                List<YearEndDonorRow> candidates = CollectDuplicateCandidates(ordered, index, assigned);
                if (candidates.Count == 0)
                {
                    donorToCanonical[donor.DonorId] = donor.DonorId;
                    assigned.Add(donor.DonorId);
                    continue;
                }

                List<string> ids = BuildSortedIds(donor.DonorId, candidates);
                if (HasConflict(donor, candidates))
                {
                    ambiguousGroups.Add(new DonorReviewRow(string.Empty, ids, "review", "conflicting-duplicate-signals"));
                    MarkAssigned(assigned, ids);
                }
                else
                {
                    string canonical = ids[0];
                    AssignCanonical(donorToCanonical, assigned, ids, canonical);
                    duplicateGroups.Add(new DonorReviewRow(canonical, ids, "merged", "duplicate-donor"));
                }
            }

            return new DonorResolution(donorToCanonical, duplicateGroups, ambiguousGroups);
        }

        private static List<YearEndDonorRow> CollectDuplicateCandidates(List<YearEndDonorRow> ordered, int index, HashSet<string> assigned)
        {
            List<YearEndDonorRow> candidates = new List<YearEndDonorRow>();
            YearEndDonorRow donor = ordered[index];
            for (int other = index + 1; other < ordered.Count; other++)
            {
                YearEndDonorRow candidate = ordered[other];
                if (!assigned.Contains(candidate.DonorId) && IsDuplicate(donor, candidate))
                {
                    candidates.Add(candidate);
                }
            }

            return candidates;
        }

        private static List<string> BuildSortedIds(string donorId, List<YearEndDonorRow> candidates)
        {
            List<string> ids = new List<string> { donorId };
            for (int index = 0; index < candidates.Count; index++) { ids.Add(candidates[index].DonorId); }
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static void MarkAssigned(HashSet<string> assigned, List<string> ids)
        {
            for (int index = 0; index < ids.Count; index++) { assigned.Add(ids[index]); }
        }

        private static void AssignCanonical(Dictionary<string, string> donorToCanonical, HashSet<string> assigned, List<string> ids, string canonical)
        {
            for (int index = 0; index < ids.Count; index++)
            {
                donorToCanonical[ids[index]] = canonical;
                assigned.Add(ids[index]);
            }
        }

        private static bool IsDuplicate(YearEndDonorRow left, YearEndDonorRow right)
        {
            bool sameEmail = HasValue(left.Email) && string.Equals(NormalizeUpper(left.Email), NormalizeUpper(right.Email), StringComparison.Ordinal);
            bool sameName = string.Equals(CanonicalName(left.DisplayName), CanonicalName(right.DisplayName), StringComparison.Ordinal);
            return sameEmail || sameName;
        }

        private static bool HasConflict(YearEndDonorRow anchor, List<YearEndDonorRow> candidates)
        {
            bool anchorHasEmail = HasValue(anchor.Email);
            string anchorName = CanonicalName(anchor.DisplayName);
            string anchorEmail = NormalizeUpper(anchor.Email);
            for (int index = 0; index < candidates.Count; index++)
            {
                YearEndDonorRow candidate = candidates[index];
                bool sameName = string.Equals(anchorName, CanonicalName(candidate.DisplayName), StringComparison.Ordinal);
                bool candidateHasEmail = HasValue(candidate.Email);
                string candidateEmail = NormalizeUpper(candidate.Email);
                bool sameEmail = anchorHasEmail && candidateHasEmail && string.Equals(anchorEmail, candidateEmail, StringComparison.Ordinal);
                if (sameName && anchorHasEmail && candidateHasEmail && !sameEmail) { return true; }
                if (sameEmail && !sameName) { return true; }
            }

            return false;
        }

        private static string CanonicalName(string value)
        {
            string[] parts = value.Trim().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parts).ToUpperInvariant();
        }

        private static void ProcessGifts(YearEndGivingRecipeSpec spec, IReadOnlyList<YearEndGiftRow> gifts, Dictionary<string, YearEndDonorRow> donorById, DonorResolution resolution, List<CountedGiftRow> counted, List<GiftExceptionRow> exceptions, CancellationToken cancellationToken)
        {
            HashSet<string> seenGiftIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < gifts.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProcessGiftRow(spec, gifts[index], index, seenGiftIds, donorById, resolution, counted, exceptions);
            }
        }

        private static void ProcessGiftRow(YearEndGivingRecipeSpec spec, YearEndGiftRow? row, int index, HashSet<string> seenGiftIds, Dictionary<string, YearEndDonorRow> donorById, DonorResolution resolution, List<CountedGiftRow> counted, List<GiftExceptionRow> exceptions)
        {
            if (row == null) { throw new ArgumentException("The gifts contain a null entry at index " + index + ".", nameof(row)); }
            GiftDraft draft = new GiftDraft(row, index);
            if (!seenGiftIds.Add(draft.GiftId))
            {
                AddException(exceptions, draft, draft.AmountText, draft.DateText, "duplicate-gift-id", "Gift id appears more than once.");
                return;
            }

            string? donorIssue = ValidateDonor(draft.DonorId, donorById, resolution);
            if (donorIssue != null)
            {
                AddException(exceptions, draft, draft.AmountText, draft.DateText, donorIssue, DonorIssueDetail(donorIssue));
                return;
            }

            if (draft.Fund.Length == 0)
            {
                AddException(exceptions, draft, draft.AmountText, draft.DateText, "missing-fund", "Gift has no fund.");
                return;
            }

            if (!TryParseAmount(draft.AmountText, out decimal amount))
            {
                AddException(exceptions, draft, draft.AmountText, draft.DateText, "invalid-amount", "Gift amount is missing or not a valid decimal.");
                return;
            }

            string amountText = FormatAmount(amount);
            if (draft.Currency.Length == 0)
            {
                AddException(exceptions, draft, amountText, draft.DateText, "missing-currency", "Gift has no currency.");
                return;
            }

            if (!TryParseDateUtc(draft.DateText, spec.SourceTimeZoneOffsetMinutes, out DateTimeOffset giftDateUtc))
            {
                AddException(exceptions, draft, amountText, draft.DateText, "invalid-gift-date", "Gift date is missing or not a valid date/time.");
                return;
            }

            string giftDate = FormatUtc(giftDateUtc);
            if (giftDateUtc.Year != spec.Year)
            {
                AddException(exceptions, draft, amountText, giftDate, "wrong-year", "Gift falls outside the requested statement year after time zone normalization.");
                return;
            }

            if (draft.DepositId.Length == 0)
            {
                AddException(exceptions, draft, amountText, giftDate, "missing-deposit", "Gift has no deposit_id.");
                return;
            }

            counted.Add(new CountedGiftRow(draft.GiftId, draft.DonorId, resolution.Resolve(draft.DonorId), draft.Fund, amount, draft.Currency, giftDateUtc, draft.DepositId));
        }

        private static string? ValidateDonor(string donorId, Dictionary<string, YearEndDonorRow> donorById, DonorResolution resolution)
        {
            if (donorId.Length == 0) { return "missing-donor"; }
            if (!donorById.ContainsKey(donorId)) { return "unknown-donor"; }
            if (resolution.IsAmbiguous(donorId)) { return "ambiguous-donor"; }
            return null;
        }

        private static string DonorIssueDetail(string reasonCode)
        {
            if (string.Equals(reasonCode, "missing-donor", StringComparison.Ordinal)) { return "Gift has no donor_id."; }
            if (string.Equals(reasonCode, "unknown-donor", StringComparison.Ordinal)) { return "Gift references a donor_id not present in donors."; }
            return "Gift references a donor in an ambiguous duplicate group; review required.";
        }

        private static void AddException(List<GiftExceptionRow> exceptions, GiftDraft draft, string amount, string giftDate, string reasonCode, string detail)
        {
            exceptions.Add(new GiftExceptionRow(draft.GiftId, draft.DonorId, draft.Fund, amount, draft.Currency, giftDate, draft.DepositId, reasonCode, detail));
        }

        private static List<DepositRecordRow> ReadDeposits(YearEndGivingRecipeSpec spec, IReadOnlyList<YearEndDepositRow> deposits)
        {
            List<DepositRecordRow> records = new List<DepositRecordRow>(deposits.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < deposits.Count; index++)
            {
                YearEndDepositRow row = deposits[index];
                if (row == null) { throw new ArgumentException("The deposits contain a null entry at index " + index + ".", nameof(deposits)); }
                string depositId = Require(row.DepositId, "deposit_id", "deposits", index);
                if (!seen.Add(depositId)) { throw new ArgumentException("The deposits input contains duplicate deposit_id '" + depositId + "'.", nameof(deposits)); }
                string fund = Require(row.Fund, "fund", "deposits", index).Trim();
                string currency = NormalizeUpper(Require(row.Currency, "currency", "deposits", index));
                if (!TryParseAmount(row.AmountRaw, out decimal amount)) { throw new ArgumentException("The deposits row for deposit_id '" + depositId + "' has an invalid amount.", nameof(deposits)); }
                if (!TryParseDateUtc(row.DepositDateRaw, spec.SourceTimeZoneOffsetMinutes, out DateTimeOffset depositDateUtc)) { throw new ArgumentException("The deposits row for deposit_id '" + depositId + "' has an invalid deposit_date.", nameof(deposits)); }
                records.Add(new DepositRecordRow(depositId, fund, amount, currency, depositDateUtc, depositDateUtc.Year == spec.Year));
            }

            return records;
        }

        private static ReconciliationBuild BuildDepositReconciliation(List<CountedGiftRow> counted, List<DepositRecordRow> deposits, List<GiftExceptionRow> exceptions)
        {
            Dictionary<string, DepositRecordRow> depositById = IndexDeposits(deposits);
            AddDepositExceptions(counted, depositById, exceptions);
            List<CountedGiftRow> validCounted = FilterCounted(counted, exceptions);
            Dictionary<string, ReconciliationAccumulator> accumulators = new Dictionary<string, ReconciliationAccumulator>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            AddGiftTotals(validCounted, accumulators, order);
            AddDepositTotals(deposits, accumulators, order);
            return new ReconciliationBuild(validCounted, BuildReconciliationRows(accumulators, order));
        }

        private static Dictionary<string, DepositRecordRow> IndexDeposits(List<DepositRecordRow> deposits)
        {
            Dictionary<string, DepositRecordRow> depositById = new Dictionary<string, DepositRecordRow>(StringComparer.Ordinal);
            for (int index = 0; index < deposits.Count; index++) { depositById[deposits[index].DepositId] = deposits[index]; }
            return depositById;
        }

        private static void AddDepositExceptions(List<CountedGiftRow> counted, Dictionary<string, DepositRecordRow> depositById, List<GiftExceptionRow> exceptions)
        {
            for (int index = 0; index < counted.Count; index++)
            {
                CountedGiftRow gift = counted[index];
                string? reason = DepositIssue(gift, depositById);
                if (reason != null)
                {
                    exceptions.Add(new GiftExceptionRow(gift.GiftId, gift.OriginalDonorId, gift.Fund, FormatAmount(gift.Amount), gift.Currency, FormatUtc(gift.GiftDateUtc), gift.DepositId, reason, DepositIssueDetail(reason)));
                }
            }
        }

        private static string? DepositIssue(CountedGiftRow gift, Dictionary<string, DepositRecordRow> depositById)
        {
            if (!depositById.TryGetValue(gift.DepositId, out DepositRecordRow? deposit)) { return "deposit-not-found"; }
            if (!string.Equals(gift.Fund, deposit.Fund, StringComparison.Ordinal)) { return "fund-mismatch"; }
            if (!string.Equals(gift.Currency, deposit.Currency, StringComparison.Ordinal)) { return "currency-mismatch"; }
            if (!deposit.InStatementYear) { return "deposit-wrong-year"; }
            return null;
        }

        private static string DepositIssueDetail(string reasonCode)
        {
            if (string.Equals(reasonCode, "deposit-not-found", StringComparison.Ordinal)) { return "Gift references a deposit_id not present in deposits."; }
            if (string.Equals(reasonCode, "fund-mismatch", StringComparison.Ordinal)) { return "Gift fund does not match deposit fund."; }
            if (string.Equals(reasonCode, "currency-mismatch", StringComparison.Ordinal)) { return "Gift currency does not match deposit currency."; }
            return "Deposit falls outside the requested statement year after time zone normalization.";
        }

        private static List<CountedGiftRow> FilterCounted(List<CountedGiftRow> counted, List<GiftExceptionRow> exceptions)
        {
            HashSet<string> exceptedGiftIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < exceptions.Count; index++) { exceptedGiftIds.Add(exceptions[index].GiftId); }
            List<CountedGiftRow> validCounted = new List<CountedGiftRow>();
            for (int index = 0; index < counted.Count; index++)
            {
                if (!exceptedGiftIds.Contains(counted[index].GiftId)) { validCounted.Add(counted[index]); }
            }

            return validCounted;
        }

        private static void AddGiftTotals(List<CountedGiftRow> validCounted, Dictionary<string, ReconciliationAccumulator> accumulators, List<string> order)
        {
            for (int index = 0; index < validCounted.Count; index++)
            {
                CountedGiftRow gift = validCounted[index];
                ReconciliationAccumulator accumulator = GetOrCreateAccumulator(accumulators, order, MakeFundKey(gift.Fund, gift.Currency), gift.Fund, gift.Currency);
                accumulator.CountedGiftTotal += gift.Amount;
                accumulator.CountedGiftCount++;
            }
        }

        private static void AddDepositTotals(List<DepositRecordRow> deposits, Dictionary<string, ReconciliationAccumulator> accumulators, List<string> order)
        {
            for (int index = 0; index < deposits.Count; index++)
            {
                DepositRecordRow deposit = deposits[index];
                if (deposit.InStatementYear)
                {
                    ReconciliationAccumulator accumulator = GetOrCreateAccumulator(accumulators, order, MakeFundKey(deposit.Fund, deposit.Currency), deposit.Fund, deposit.Currency);
                    accumulator.DepositTotal += deposit.Amount;
                    accumulator.DepositCount++;
                }
            }
        }

        private static IReadOnlyList<DepositReconciliationRow> BuildReconciliationRows(Dictionary<string, ReconciliationAccumulator> accumulators, List<string> order)
        {
            HashSet<string> balancedFunds = BuildBalancedFundKeys(accumulators, order);
            List<DepositReconciliationRow> rows = new List<DepositReconciliationRow>(order.Count);
            for (int index = 0; index < order.Count; index++)
            {
                ReconciliationAccumulator accumulator = accumulators[order[index]];
                decimal difference = accumulator.CountedGiftTotal - accumulator.DepositTotal;
                string status = difference == 0m && balancedFunds.Contains(MakeFundKey(accumulator.Fund, accumulator.Currency)) ? "balanced" : "exception";
                rows.Add(new DepositReconciliationRow(accumulator.Fund, accumulator.Currency, accumulator.CountedGiftTotal, accumulator.DepositTotal, difference, accumulator.CountedGiftCount, accumulator.DepositCount, status));
            }

            rows.Sort((left, right) =>
            {
                int byFund = string.CompareOrdinal(left.Fund, right.Fund);
                if (byFund != 0) { return byFund; }
                return string.CompareOrdinal(left.Currency, right.Currency);
            });
            return rows.AsReadOnly();
        }

        private static IReadOnlyList<DonorTotalRow> BuildDonorTotals(List<CountedGiftRow> counted)
        {
            Dictionary<string, DonorFundTotal> totals = new Dictionary<string, DonorFundTotal>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            for (int index = 0; index < counted.Count; index++)
            {
                CountedGiftRow gift = counted[index];
                string key = gift.CanonicalDonorId + "\u001f" + gift.Fund + "\u001f" + gift.Currency;
                if (!totals.TryGetValue(key, out DonorFundTotal? total))
                {
                    total = new DonorFundTotal(gift.CanonicalDonorId, gift.Fund, gift.Currency);
                    totals[key] = total;
                    order.Add(key);
                }

                total.Add(gift.Amount);
            }

            List<DonorTotalRow> rows = new List<DonorTotalRow>(order.Count);
            for (int index = 0; index < order.Count; index++)
            {
                DonorFundTotal total = totals[order[index]];
                rows.Add(new DonorTotalRow(total.DonorId, total.Fund, total.Currency, total.Amount, total.Count));
            }

            rows.Sort((left, right) =>
            {
                int byDonor = string.CompareOrdinal(left.DonorId, right.DonorId);
                if (byDonor != 0) { return byDonor; }
                int byFund = string.CompareOrdinal(left.Fund, right.Fund);
                if (byFund != 0) { return byFund; }
                return string.CompareOrdinal(left.Currency, right.Currency);
            });
            return rows.AsReadOnly();
        }

        private static IReadOnlyList<GiftExceptionRow> OrderExceptions(List<GiftExceptionRow> exceptions)
        {
            List<GiftExceptionRow> rows = new List<GiftExceptionRow>(exceptions);
            rows.Sort((left, right) =>
            {
                int byReason = string.CompareOrdinal(left.ReasonCode, right.ReasonCode);
                if (byReason != 0) { return byReason; }
                int byGift = string.CompareOrdinal(left.GiftId, right.GiftId);
                if (byGift != 0) { return byGift; }
                return string.CompareOrdinal(left.DepositId, right.DepositId);
            });
            return rows.AsReadOnly();
        }

        private static IReadOnlyList<DonorReviewRow> BuildReviewRows(DonorResolution resolution)
        {
            List<DonorReviewRow> rows = new List<DonorReviewRow>();
            rows.AddRange(resolution.DuplicateGroups);
            rows.AddRange(resolution.AmbiguousGroups);
            rows.Sort((left, right) =>
            {
                int byStatus = string.CompareOrdinal(left.Status, right.Status);
                if (byStatus != 0) { return byStatus; }
                return string.CompareOrdinal(string.Join("|", left.DonorIds), string.Join("|", right.DonorIds));
            });
            return rows.AsReadOnly();
        }

        private static void ValidateAccounting(int inputGiftCount, int countedGiftCount, int exceptedGiftCount)
        {
            if (inputGiftCount != countedGiftCount + exceptedGiftCount)
            {
                throw new InvalidOperationException("Gift accounting mismatch: input gifts " + inputGiftCount.ToString(CultureInfo.InvariantCulture) + " must equal counted " + countedGiftCount.ToString(CultureInfo.InvariantCulture) + " plus excepted " + exceptedGiftCount.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }

        private static ReconciliationAccumulator GetOrCreateAccumulator(Dictionary<string, ReconciliationAccumulator> accumulators, List<string> order, string key, string fund, string currency)
        {
            if (!accumulators.TryGetValue(key, out ReconciliationAccumulator? accumulator))
            {
                accumulator = new ReconciliationAccumulator(fund, currency);
                accumulators[key] = accumulator;
                order.Add(key);
            }

            return accumulator;
        }

        private static HashSet<string> BuildBalancedFundKeys(Dictionary<string, ReconciliationAccumulator> accumulators, List<string> order)
        {
            List<ReconRecord> left = new List<ReconRecord>(order.Count);
            List<ReconRecord> right = new List<ReconRecord>(order.Count);
            for (int index = 0; index < order.Count; index++)
            {
                ReconciliationAccumulator accumulator = accumulators[order[index]];
                Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
                keys["fund"] = accumulator.Fund;
                keys["currency"] = accumulator.Currency;
                string id = MakeFundKey(accumulator.Fund, accumulator.Currency);
                left.Add(new ReconRecord(id, keys, accumulator.Currency, accumulator.CountedGiftTotal));
                right.Add(new ReconRecord(id, keys, accumulator.Currency, accumulator.DepositTotal));
            }

            ReconciliationResult reconciliation = Reconciler.Reconcile(left, right, new ReconciliationOptions(new string[] { "fund", "currency" }, 0m));
            HashSet<string> balanced = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < reconciliation.Matched.Count; index++)
            {
                balanced.Add(reconciliation.Matched[index].LeftId);
            }

            return balanced;
        }

        private static string MakeFundKey(string fund, string currency)
        {
            return fund + "\u001f" + currency;
        }

        private static string Require(string? value, string column, string inputName, int rowIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("The " + inputName + " input row " + (rowIndex + 1).ToString(CultureInfo.InvariantCulture) + " is missing required column '" + column + "'.", nameof(value));
            }

            return value.Trim();
        }



        internal static bool HasValue(string? value)
        {
            return !string.IsNullOrWhiteSpace(value);
        }

        internal static string TrimOrEmpty(string? value)
        {
            if (value == null) { return string.Empty; }
            return value.Trim();
        }

        internal static string NormalizeUpper(string? value)
        {
            if (value == null) { return string.Empty; }
            return value.Trim().ToUpperInvariant();
        }

        private static bool TryParseAmount(string? text, out decimal amount)
        {
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
        }

        private static bool TryParseDateUtc(string? text, int offsetMinutes, out DateTimeOffset value)
        {
            value = default;
            if (string.IsNullOrWhiteSpace(text)) { return false; }
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTimeOffset parsed))
            {
                value = parsed.ToUniversalTime();
                return true;
            }

            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime localDateTime))
            {
                TimeSpan offset = TimeSpan.FromMinutes(offsetMinutes);
                DateTimeOffset local = new DateTimeOffset(DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified), offset);
                value = local.ToUniversalTime();
                return true;
            }

            return false;
        }

        private static string FormatAmount(decimal value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string FormatUtc(DateTimeOffset value)
        {
            return value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
        }

        private sealed class DonorResolution
        {
            private readonly HashSet<string> ambiguous;
            private readonly Dictionary<string, string> donorToCanonical;

            public DonorResolution(Dictionary<string, string> donorToCanonical, List<DonorReviewRow> duplicateGroups, List<DonorReviewRow> ambiguousGroups)
            {
                this.donorToCanonical = donorToCanonical;
                DuplicateGroups = duplicateGroups;
                AmbiguousGroups = ambiguousGroups;
                ambiguous = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < ambiguousGroups.Count; index++)
                {
                    IReadOnlyList<string> ids = ambiguousGroups[index].DonorIds;
                    for (int idIndex = 0; idIndex < ids.Count; idIndex++) { ambiguous.Add(ids[idIndex]); }
                }
            }

            public List<DonorReviewRow> AmbiguousGroups { get; }
            public List<DonorReviewRow> DuplicateGroups { get; }

            public bool IsAmbiguous(string donorId) { return ambiguous.Contains(donorId); }

            public string Resolve(string donorId)
            {
                if (donorToCanonical.TryGetValue(donorId, out string? canonical)) { return canonical; }
                return donorId;
            }
        }

        private sealed class CountedGiftRow
        {
            public CountedGiftRow(string giftId, string originalDonorId, string canonicalDonorId, string fund, decimal amount, string currency, DateTimeOffset giftDateUtc, string depositId)
            {
                GiftId = giftId;
                OriginalDonorId = originalDonorId;
                CanonicalDonorId = canonicalDonorId;
                Fund = fund;
                Amount = amount;
                Currency = currency;
                GiftDateUtc = giftDateUtc;
                DepositId = depositId;
            }

            public decimal Amount { get; }
            public string CanonicalDonorId { get; }
            public string Currency { get; }
            public string DepositId { get; }
            public string Fund { get; }
            public DateTimeOffset GiftDateUtc { get; }
            public string GiftId { get; }
            public string OriginalDonorId { get; }
        }

        private sealed class DepositRecordRow
        {
            public DepositRecordRow(string depositId, string fund, decimal amount, string currency, DateTimeOffset depositDateUtc, bool inStatementYear)
            {
                DepositId = depositId;
                Fund = fund;
                Amount = amount;
                Currency = currency;
                DepositDateUtc = depositDateUtc;
                InStatementYear = inStatementYear;
            }

            public decimal Amount { get; }
            public string Currency { get; }
            public DateTimeOffset DepositDateUtc { get; }
            public string DepositId { get; }
            public string Fund { get; }
            public bool InStatementYear { get; }
        }

        private sealed class DonorFundTotal
        {
            public DonorFundTotal(string donorId, string fund, string currency)
            {
                DonorId = donorId;
                Fund = fund;
                Currency = currency;
            }

            public decimal Amount { get; private set; }
            public int Count { get; private set; }
            public string Currency { get; }
            public string DonorId { get; }
            public string Fund { get; }

            public void Add(decimal amount)
            {
                Amount += amount;
                Count++;
            }
        }

        private sealed class ReconciliationAccumulator
        {
            public ReconciliationAccumulator(string fund, string currency)
            {
                Fund = fund;
                Currency = currency;
            }

            public int CountedGiftCount { get; set; }
            public decimal CountedGiftTotal { get; set; }
            public string Currency { get; }
            public int DepositCount { get; set; }
            public decimal DepositTotal { get; set; }
            public string Fund { get; }
        }

        private sealed class ReconciliationBuild
        {
            public ReconciliationBuild(List<CountedGiftRow> countedGifts, IReadOnlyList<DepositReconciliationRow> rows)
            {
                CountedGifts = countedGifts;
                Rows = rows;
            }

            public List<CountedGiftRow> CountedGifts { get; }
            public IReadOnlyList<DepositReconciliationRow> Rows { get; }
        }

        private sealed class GiftDraft
        {
            public GiftDraft(YearEndGiftRow row, int index)
            {
                GiftId = YearEndGivingCleanupRecipe.HasValue(row.GiftId) ? row.GiftId!.Trim() : "gift-row-" + (index + 1).ToString(CultureInfo.InvariantCulture);
                DonorId = YearEndGivingCleanupRecipe.TrimOrEmpty(row.DonorId);
                Fund = YearEndGivingCleanupRecipe.TrimOrEmpty(row.Fund);
                Currency = YearEndGivingCleanupRecipe.NormalizeUpper(row.Currency);
                DepositId = YearEndGivingCleanupRecipe.TrimOrEmpty(row.DepositId);
                AmountText = row.AmountRaw == null ? string.Empty : row.AmountRaw;
                DateText = YearEndGivingCleanupRecipe.TrimOrEmpty(row.GiftDateRaw);
            }

            public string AmountText { get; }
            public string Currency { get; }
            public string DateText { get; }
            public string DepositId { get; }
            public string DonorId { get; }
            public string Fund { get; }
            public string GiftId { get; }
        }
    }
}
