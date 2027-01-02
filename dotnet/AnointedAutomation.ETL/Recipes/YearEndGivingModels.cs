// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>Editable, versioned sample spec for the year-end giving cleanup recipe.</summary>
    public sealed class YearEndGivingRecipeSpec
    {
        /// <summary>Creates the spec.</summary>
        public YearEndGivingRecipeSpec(string recipeId, string version, string name, int year, int sourceTimeZoneOffsetMinutes)
        {
            if (string.IsNullOrWhiteSpace(recipeId)) { throw new ArgumentException("The recipe id must not be empty.", nameof(recipeId)); }
            if (string.IsNullOrWhiteSpace(version)) { throw new ArgumentException("The version must not be empty.", nameof(version)); }
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The name must not be empty.", nameof(name)); }
            if (year < 1 || year > 9999) { throw new ArgumentOutOfRangeException("year", "The year must be between 1 and 9999."); }
            if (sourceTimeZoneOffsetMinutes < -840 || sourceTimeZoneOffsetMinutes > 840)
            {
                throw new ArgumentOutOfRangeException("sourceTimeZoneOffsetMinutes", "The source time zone offset minutes must be between -840 and 840.");
            }

            RecipeId = recipeId;
            Version = version;
            Name = name;
            Year = year;
            SourceTimeZoneOffsetMinutes = sourceTimeZoneOffsetMinutes;
        }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }
        /// <summary>Gets the version.</summary>
        public string Version { get; }
        /// <summary>Gets the display name.</summary>
        public string Name { get; }
        /// <summary>Gets the statement year to report.</summary>
        public int Year { get; }
        /// <summary>Gets the source time zone offset minutes used when a date has no explicit offset.</summary>
        public int SourceTimeZoneOffsetMinutes { get; }

        /// <summary>Validates the spec.</summary>
        public void Validate()
        {
            if (Year < 1 || Year > 9999) { throw new InvalidOperationException("The year must be between 1 and 9999."); }
            if (SourceTimeZoneOffsetMinutes < -840 || SourceTimeZoneOffsetMinutes > 840)
            {
                throw new InvalidOperationException("The source time zone offset minutes must be between -840 and 840.");
            }
        }
    }

    /// <summary>Donor input row.</summary>
    public sealed class YearEndDonorRow
    {
        /// <summary>Creates a donor row.</summary>
        public YearEndDonorRow(string donorId, string displayName, string? email)
        {
            DonorId = donorId ?? throw new ArgumentNullException(nameof(donorId));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            Email = email;
        }
        /// <summary>Gets donor id.</summary>
        public string DonorId { get; }
        /// <summary>Gets display name.</summary>
        public string DisplayName { get; }
        /// <summary>Gets email.</summary>
        public string? Email { get; }
    }

    /// <summary>Gift input row.</summary>
    public sealed class YearEndGiftRow
    {
        /// <summary>Creates a gift row.</summary>
        public YearEndGiftRow(string? giftId, string? donorId, string? fund, string? amountRaw, string? currency, string? giftDateRaw, string? depositId)
        {
            GiftId = giftId; DonorId = donorId; Fund = fund; AmountRaw = amountRaw; Currency = currency; GiftDateRaw = giftDateRaw; DepositId = depositId;
        }
        /// <summary>Gets gift id.</summary>
        public string? GiftId { get; }
        /// <summary>Gets donor id.</summary>
        public string? DonorId { get; }
        /// <summary>Gets fund.</summary>
        public string? Fund { get; }
        /// <summary>Gets amount raw text.</summary>
        public string? AmountRaw { get; }
        /// <summary>Gets currency.</summary>
        public string? Currency { get; }
        /// <summary>Gets gift date raw text.</summary>
        public string? GiftDateRaw { get; }
        /// <summary>Gets deposit id.</summary>
        public string? DepositId { get; }
    }

    /// <summary>Deposit/payout input row.</summary>
    public sealed class YearEndDepositRow
    {
        /// <summary>Creates a deposit row.</summary>
        public YearEndDepositRow(string depositId, string fund, string amountRaw, string currency, string depositDateRaw)
        {
            DepositId = depositId ?? throw new ArgumentNullException(nameof(depositId));
            Fund = fund ?? throw new ArgumentNullException(nameof(fund));
            AmountRaw = amountRaw ?? throw new ArgumentNullException(nameof(amountRaw));
            Currency = currency ?? throw new ArgumentNullException(nameof(currency));
            DepositDateRaw = depositDateRaw ?? throw new ArgumentNullException(nameof(depositDateRaw));
        }
        /// <summary>Gets deposit id.</summary>
        public string DepositId { get; }
        /// <summary>Gets fund.</summary>
        public string Fund { get; }
        /// <summary>Gets amount raw text.</summary>
        public string AmountRaw { get; }
        /// <summary>Gets currency.</summary>
        public string Currency { get; }
        /// <summary>Gets deposit date raw text.</summary>
        public string DepositDateRaw { get; }
    }

    /// <summary>Per-donor per-fund counted total row.</summary>
    public sealed class DonorTotalRow
    {
        /// <summary>Creates the row.</summary>
        public DonorTotalRow(string donorId, string fund, string currency, decimal yearTotal, int giftCount)
        {
            DonorId = donorId; Fund = fund; Currency = currency; YearTotal = yearTotal; GiftCount = giftCount;
        }
        /// <summary>Gets donor id.</summary>
        public string DonorId { get; }
        /// <summary>Gets fund.</summary>
        public string Fund { get; }
        /// <summary>Gets currency.</summary>
        public string Currency { get; }
        /// <summary>Gets exact year total.</summary>
        public decimal YearTotal { get; }
        /// <summary>Gets counted gift count.</summary>
        public int GiftCount { get; }
    }

    /// <summary>A gift exception row.</summary>
    public sealed class GiftExceptionRow
    {
        /// <summary>Creates the row.</summary>
        public GiftExceptionRow(string giftId, string donorId, string fund, string amount, string currency, string giftDate, string depositId, string reasonCode, string detail)
        {
            GiftId = giftId; DonorId = donorId; Fund = fund; Amount = amount; Currency = currency; GiftDate = giftDate; DepositId = depositId; ReasonCode = reasonCode; Detail = detail;
        }
        /// <summary>Gets gift id.</summary>
        public string GiftId { get; }
        /// <summary>Gets donor id.</summary>
        public string DonorId { get; }
        /// <summary>Gets fund.</summary>
        public string Fund { get; }
        /// <summary>Gets amount.</summary>
        public string Amount { get; }
        /// <summary>Gets currency.</summary>
        public string Currency { get; }
        /// <summary>Gets gift date.</summary>
        public string GiftDate { get; }
        /// <summary>Gets deposit id.</summary>
        public string DepositId { get; }
        /// <summary>Gets reason code.</summary>
        public string ReasonCode { get; }
        /// <summary>Gets detail.</summary>
        public string Detail { get; }
    }

    /// <summary>Donor review queue row.</summary>
    public sealed class DonorReviewRow
    {
        /// <summary>Creates the row.</summary>
        public DonorReviewRow(string canonicalDonorId, IReadOnlyList<string> donorIds, string status, string reasonCode)
        {
            if (canonicalDonorId == null) { throw new ArgumentNullException(nameof(canonicalDonorId)); }
            CanonicalDonorId = canonicalDonorId;
            DonorIds = new ReadOnlyCollection<string>(donorIds.ToList());
            Status = status;
            ReasonCode = reasonCode;
        }
        /// <summary>Gets canonical donor id.</summary>
        public string CanonicalDonorId { get; }
        /// <summary>Gets donor ids.</summary>
        public IReadOnlyList<string> DonorIds { get; }
        /// <summary>Gets status.</summary>
        public string Status { get; }
        /// <summary>Gets reason code.</summary>
        public string ReasonCode { get; }
    }

    /// <summary>Per-fund deposit reconciliation row.</summary>
    public sealed class DepositReconciliationRow
    {
        /// <summary>Creates the row.</summary>
        public DepositReconciliationRow(string fund, string currency, decimal countedGiftTotal, decimal depositTotal, decimal difference, int countedGiftCount, int depositCount, string status)
        {
            Fund = fund; Currency = currency; CountedGiftTotal = countedGiftTotal; DepositTotal = depositTotal; Difference = difference; CountedGiftCount = countedGiftCount; DepositCount = depositCount; Status = status;
        }
        /// <summary>Gets fund.</summary>
        public string Fund { get; }
        /// <summary>Gets currency.</summary>
        public string Currency { get; }
        /// <summary>Gets counted gift total.</summary>
        public decimal CountedGiftTotal { get; }
        /// <summary>Gets deposit total.</summary>
        public decimal DepositTotal { get; }
        /// <summary>Gets difference.</summary>
        public decimal Difference { get; }
        /// <summary>Gets counted gift count.</summary>
        public int CountedGiftCount { get; }
        /// <summary>Gets deposit count.</summary>
        public int DepositCount { get; }
        /// <summary>Gets status.</summary>
        public string Status { get; }
    }

    /// <summary>Result of the year-end giving cleanup recipe.</summary>
    public sealed class YearEndGivingResult
    {
        /// <summary>Creates the result.</summary>
        public YearEndGivingResult(YearEndGivingRecipeSpec spec, IReadOnlyList<DonorTotalRow> donorTotals, IReadOnlyList<GiftExceptionRow> exceptions, IReadOnlyList<DonorReviewRow> donorReviewQueue, IReadOnlyList<DepositReconciliationRow> depositReconciliation, int inputGiftCount, int countedGiftCount, int exceptedGiftCount)
        {
            Spec = spec;
            DonorTotals = donorTotals;
            Exceptions = exceptions;
            DonorReviewQueue = donorReviewQueue;
            DepositReconciliation = depositReconciliation;
            InputGiftCount = inputGiftCount;
            CountedGiftCount = countedGiftCount;
            ExceptedGiftCount = exceptedGiftCount;
        }
        /// <summary>Gets the spec.</summary>
        public YearEndGivingRecipeSpec Spec { get; }
        /// <summary>Gets per-donor per-fund totals.</summary>
        public IReadOnlyList<DonorTotalRow> DonorTotals { get; }
        /// <summary>Gets gift exceptions.</summary>
        public IReadOnlyList<GiftExceptionRow> Exceptions { get; }
        /// <summary>Gets donor review queue.</summary>
        public IReadOnlyList<DonorReviewRow> DonorReviewQueue { get; }
        /// <summary>Gets deposit reconciliation rows.</summary>
        public IReadOnlyList<DepositReconciliationRow> DepositReconciliation { get; }
        /// <summary>Gets input gift count.</summary>
        public int InputGiftCount { get; }
        /// <summary>Gets counted gift count.</summary>
        public int CountedGiftCount { get; }
        /// <summary>Gets excepted gift count.</summary>
        public int ExceptedGiftCount { get; }
    }
}
