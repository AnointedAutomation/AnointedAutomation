// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Recipes;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Acceptance tests for the year-end giving cleanup and statement data export recipe.</summary>
    public sealed class YearEndGivingCleanupRecipeTests
    {
        /// <summary>Proves planted duplicates/exceptions yield exact per-donor and per-fund totals that equal deposits after exceptions, and every gift is accounted for.</summary>
        [Fact]
        public async Task RunAsync_PlantedYear_ReconcilesTotalsAndAccountsForEveryGift()
        {
            YearEndGivingRecipeSpec spec = YearEndGivingCleanupRecipe.CreateSpec();
            List<YearEndDonorRow> donors = BuildDonors();
            List<YearEndGiftRow> gifts = BuildGifts();
            List<YearEndDepositRow> deposits = BuildDeposits();

            YearEndGivingResult result = await YearEndGivingCleanupRecipe.RunAsync(spec, donors, gifts, deposits, CancellationToken.None);

            Assert.Equal(gifts.Count, result.InputGiftCount);
            Assert.Equal(result.InputGiftCount, result.CountedGiftCount + result.ExceptedGiftCount);
            Assert.Equal(10, result.CountedGiftCount);
            Assert.Equal(7, result.ExceptedGiftCount);

            DonorTotalRow d1General = FindTotal(result, "D1", "General", "USD");
            DonorTotalRow d1Missions = FindTotal(result, "D1", "Missions", "USD");
            DonorTotalRow d3General = FindTotal(result, "D3", "General", "USD");
            Assert.Equal(150.00m, d1General.YearTotal);
            Assert.Equal(2, d1General.GiftCount);
            Assert.Equal(75.25m, d1Missions.YearTotal);
            Assert.Equal(1, d1Missions.GiftCount);
            Assert.Equal(200.00m, d3General.YearTotal);
            Assert.Equal(1, d3General.GiftCount);
            Assert.DoesNotContain(result.DonorTotals, row => string.Equals(row.DonorId, "D2", StringComparison.Ordinal));

            DepositReconciliationRow general = FindRecon(result, "General", "USD");
            DepositReconciliationRow missions = FindRecon(result, "Missions", "USD");
            Assert.Equal(350.00m, general.CountedGiftTotal);
            Assert.Equal(350.00m, general.DepositTotal);
            Assert.Equal(0m, general.Difference);
            Assert.Equal("balanced", general.Status);
            Assert.Equal(75.25m, missions.CountedGiftTotal);
            Assert.Equal(75.25m, missions.DepositTotal);
            Assert.Equal(0m, missions.Difference);
            Assert.Equal("balanced", missions.Status);

            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "duplicate-gift-id", StringComparison.Ordinal) && string.Equals(row.GiftId, "G2", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "missing-donor", StringComparison.Ordinal) && string.Equals(row.GiftId, "G4", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "unknown-donor", StringComparison.Ordinal) && string.Equals(row.GiftId, "G5", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "wrong-year", StringComparison.Ordinal) && string.Equals(row.GiftId, "G6", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "wrong-year", StringComparison.Ordinal) && string.Equals(row.GiftId, "G7", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "deposit-not-found", StringComparison.Ordinal) && string.Equals(row.GiftId, "G8", StringComparison.Ordinal));
            Assert.Contains(result.Exceptions, row => string.Equals(row.ReasonCode, "fund-mismatch", StringComparison.Ordinal) && string.Equals(row.GiftId, "G10", StringComparison.Ordinal));
            Assert.Equal(7, result.Exceptions.Count);

            DonorReviewRow merged = Assert.Single(result.DonorReviewQueue, row => string.Equals(row.Status, "merged", StringComparison.Ordinal));
            Assert.Equal("D1", merged.CanonicalDonorId);
            Assert.Equal(new[] { "D1", "D2" }, merged.DonorIds.ToArray());
            Assert.Equal("duplicate-donor", merged.ReasonCode);

            decimal countedTotal = result.DonorTotals.Sum(row => row.YearTotal);
            decimal countedByRecon = result.DepositReconciliation.Sum(row => row.CountedGiftTotal);
            decimal depositTotal = result.DepositReconciliation.Sum(row => row.DepositTotal);
            Assert.Equal(countedTotal, countedByRecon);
            Assert.Equal(countedByRecon, depositTotal);
        }

        /// <summary>Proves year boundaries and source time zones are normalized to UTC before year selection (end-of-year local offset counted, next-year local excluded).</summary>
        [Fact]
        public async Task RunAsync_YearBoundaryAndTimeZone_UsesNormalizedUtcYear()
        {
            YearEndGivingRecipeSpec spec = new YearEndGivingRecipeSpec("year-end-giving-cleanup", "1.0.0", "Year-end giving cleanup and statement data export", 2025, -300);
            List<YearEndDonorRow> donors = new List<YearEndDonorRow> { new YearEndDonorRow("D1", "Ada Example", "ada@example.org") };
            List<YearEndDepositRow> deposits = new List<YearEndDepositRow> { new YearEndDepositRow("DEP1", "General", "100.00", "USD", "2025-12-31T23:30:00-05:00") };
            List<YearEndGiftRow> gifts = new List<YearEndGiftRow>
            {
                new YearEndGiftRow("G1", "D1", "General", "100.00", "USD", "2025-12-31T23:30:00", "DEP1"),
                new YearEndGiftRow("G2", "D1", "General", "50.00", "USD", "2026-01-01T00:30:00+00:00", "DEP1")
            };

            YearEndGivingResult result = await YearEndGivingCleanupRecipe.RunAsync(spec, donors, gifts, deposits, CancellationToken.None);

            Assert.Equal(1, result.CountedGiftCount);
            Assert.Equal(1, result.ExceptedGiftCount);
            Assert.Equal(100.00m, result.DonorTotals.Single().YearTotal);
            Assert.Contains(result.Exceptions, row => string.Equals(row.GiftId, "G2", StringComparison.Ordinal) && string.Equals(row.ReasonCode, "wrong-year", StringComparison.Ordinal));
            DepositReconciliationRow recon = Assert.Single(result.DepositReconciliation);
            Assert.Equal(100.00m, recon.CountedGiftTotal);
            Assert.Equal(100.00m, recon.DepositTotal);
            Assert.Equal("balanced", recon.Status);
        }

        /// <summary>Proves a repeat run over the same inputs is identical (deterministic ordering and values).</summary>
        [Fact]
        public async Task RunAsync_SameInputsTwice_ProducesIdenticalResults()
        {
            YearEndGivingRecipeSpec spec = YearEndGivingCleanupRecipe.CreateSpec();
            List<YearEndDonorRow> donors = BuildDonors();
            List<YearEndGiftRow> gifts = BuildGifts();
            List<YearEndDepositRow> deposits = BuildDeposits();

            YearEndGivingResult first = await YearEndGivingCleanupRecipe.RunAsync(spec, donors, gifts, deposits, CancellationToken.None);
            YearEndGivingResult second = await YearEndGivingCleanupRecipe.RunAsync(spec, donors, gifts, deposits, CancellationToken.None);

            Assert.Equal(Serialize(first), Serialize(second));
        }

        /// <summary>Proves ambiguous duplicate donor signals are quarantined to review and related gifts are excepted, never auto-merged.</summary>
        [Fact]
        public async Task RunAsync_AmbiguousDonorDuplicate_RoutesToReviewAndExceptions()
        {
            YearEndGivingRecipeSpec spec = YearEndGivingCleanupRecipe.CreateSpec();
            List<YearEndDonorRow> donors = new List<YearEndDonorRow>
            {
                new YearEndDonorRow("D1", "Alex Doe", "alex@example.org"),
                new YearEndDonorRow("D2", "Alex Doe", "other@example.org")
            };
            List<YearEndDepositRow> deposits = new List<YearEndDepositRow> { new YearEndDepositRow("DEP1", "General", "0.00", "USD", "2025-06-01T12:00:00Z") };
            List<YearEndGiftRow> gifts = new List<YearEndGiftRow> { new YearEndGiftRow("G1", "D1", "General", "10.00", "USD", "2025-06-01T12:00:00Z", "DEP1") };

            YearEndGivingResult result = await YearEndGivingCleanupRecipe.RunAsync(spec, donors, gifts, deposits, CancellationToken.None);

            DonorReviewRow review = Assert.Single(result.DonorReviewQueue);
            Assert.Equal("review", review.Status);
            Assert.Equal("conflicting-duplicate-signals", review.ReasonCode);
            Assert.Equal(new[] { "D1", "D2" }, review.DonorIds.ToArray());
            GiftExceptionRow exception = Assert.Single(result.Exceptions);
            Assert.Equal("ambiguous-donor", exception.ReasonCode);
            Assert.Empty(result.DonorTotals);
            Assert.Equal(0, result.CountedGiftCount);
            Assert.Equal(1, result.ExceptedGiftCount);
        }

        private static List<YearEndDonorRow> BuildDonors()
        {
            return new List<YearEndDonorRow>
            {
                new YearEndDonorRow("D1", "Ada Example", "ada@example.org"),
                new YearEndDonorRow("D2", "  ADA   EXAMPLE  ", "ADA@example.org"),
                new YearEndDonorRow("D3", "Chris Sample", "chris@example.org")
            };
        }

        private static List<YearEndDepositRow> BuildDeposits()
        {
            return new List<YearEndDepositRow>
            {
                new YearEndDepositRow("DEP-GEN-1", "General", "350.00", "USD", "2025-12-31T18:00:00Z"),
                new YearEndDepositRow("DEP-MIS-1", "Missions", "75.25", "USD", "2025-07-02T12:00:00Z")
            };
        }

        private static List<YearEndGiftRow> BuildGifts()
        {
            return new List<YearEndGiftRow>
            {
                new YearEndGiftRow("G1", "D1", "General", "100.00", "USD", "2025-01-15T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G2", "D2", "General", "50.00", "USD", "2025-02-01T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G2", "D2", "General", "50.00", "USD", "2025-02-01T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G3", "D3", "General", "200.00", "USD", "2025-03-03T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G4", "", "General", "10.00", "USD", "2025-03-04T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G5", "D404", "General", "10.00", "USD", "2025-03-05T10:00:00Z", "DEP-GEN-1"),
                new YearEndGiftRow("G6", "D1", "General", "10.00", "USD", "2024-12-31T23:59:59Z", "DEP-GEN-1"),
                new YearEndGiftRow("G7", "D1", "General", "10.00", "USD", "2025-12-31T20:00:00-05:00", "DEP-GEN-1"),
                new YearEndGiftRow("G8", "D1", "General", "10.00", "USD", "2025-04-01T10:00:00Z", "DEP-MISSING"),
                new YearEndGiftRow("G9", "D1", "Missions", "75.25", "USD", "2025-07-01T10:00:00Z", "DEP-MIS-1"),
                new YearEndGiftRow("G10", "D3", "Missions", "20.00", "USD", "2025-07-03T10:00:00Z", "DEP-GEN-1")
            };
        }

        private static DonorTotalRow FindTotal(YearEndGivingResult result, string donorId, string fund, string currency)
        {
            DonorTotalRow? row = result.DonorTotals.FirstOrDefault(item => string.Equals(item.DonorId, donorId, StringComparison.Ordinal) && string.Equals(item.Fund, fund, StringComparison.Ordinal) && string.Equals(item.Currency, currency, StringComparison.Ordinal));
            Assert.NotNull(row);
            return row;
        }

        private static DepositReconciliationRow FindRecon(YearEndGivingResult result, string fund, string currency)
        {
            DepositReconciliationRow? row = result.DepositReconciliation.FirstOrDefault(item => string.Equals(item.Fund, fund, StringComparison.Ordinal) && string.Equals(item.Currency, currency, StringComparison.Ordinal));
            Assert.NotNull(row);
            return row;
        }

        private static string Serialize(YearEndGivingResult result)
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.AppendLine(result.Spec.RecipeId + "|" + result.Spec.Version + "|" + result.Spec.Year + "|" + result.Spec.SourceTimeZoneOffsetMinutes);
            foreach (DonorTotalRow row in result.DonorTotals)
            {
                builder.AppendLine("T|" + row.DonorId + "|" + row.Fund + "|" + row.Currency + "|" + row.YearTotal.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + row.GiftCount);
            }

            foreach (GiftExceptionRow row in result.Exceptions)
            {
                builder.AppendLine("E|" + row.ReasonCode + "|" + row.GiftId + "|" + row.DonorId + "|" + row.Fund + "|" + row.Amount + "|" + row.Currency + "|" + row.GiftDate + "|" + row.DepositId);
            }

            foreach (DonorReviewRow row in result.DonorReviewQueue)
            {
                builder.AppendLine("R|" + row.Status + "|" + row.CanonicalDonorId + "|" + string.Join(",", row.DonorIds) + "|" + row.ReasonCode);
            }

            foreach (DepositReconciliationRow row in result.DepositReconciliation)
            {
                builder.AppendLine("D|" + row.Fund + "|" + row.Currency + "|" + row.CountedGiftTotal.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + row.DepositTotal.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + row.Difference.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + row.Status);
            }

            builder.AppendLine("C|" + result.InputGiftCount + "|" + result.CountedGiftCount + "|" + result.ExceptedGiftCount);
            return builder.ToString();
        }
    }
}
