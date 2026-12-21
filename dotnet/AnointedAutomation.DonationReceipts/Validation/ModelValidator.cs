// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The one place a model is checked. Every constructor calls the matching overload after assigning, so an invalid
    /// model cannot exist and no caller has to remember to validate.
    /// </summary>
    internal static class ModelValidator
    {
        private const string GiftPrefix = "Gift ";

        private static readonly Regex CurrencyPattern = new Regex("^[A-Z]{3}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly Regex EinPattern = new Regex("^\\d{2}-\\d{7}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>Checks an organization.</summary>
        /// <param name="organization">The organization to check.</param>
        /// <exception cref="ArgumentException">The legal name is missing, or the EIN is malformed.</exception>
        internal static void Validate(Organization organization)
        {
            if (string.IsNullOrWhiteSpace(organization.LegalName))
            {
                throw new ArgumentException("Organization legalName is required.");
            }
            if (string.IsNullOrEmpty(organization.Ein) || !EinPattern.IsMatch(organization.Ein))
            {
                throw new ArgumentException("Organization ein must match NN-NNNNNNN.");
            }
        }

        /// <summary>Checks a donor.</summary>
        /// <param name="donor">The donor to check.</param>
        /// <exception cref="ArgumentException">The id or the display name is missing.</exception>
        internal static void Validate(Donor donor)
        {
            if (string.IsNullOrWhiteSpace(donor.Id))
            {
                throw new ArgumentException("Donor id is required.");
            }
            if (string.IsNullOrWhiteSpace(donor.DisplayName))
            {
                throw new ArgumentException("Donor " + donor.Id + " displayName is required.");
            }
        }

        /// <summary>Checks a gift, including its benefits.</summary>
        /// <param name="gift">The gift to check.</param>
        /// <exception cref="ArgumentException">A field is missing or contradicts the gift kind.</exception>
        internal static void Validate(Gift gift)
        {
            if (string.IsNullOrWhiteSpace(gift.Id))
            {
                throw new ArgumentException("Gift id is required.");
            }
            if (string.IsNullOrEmpty(gift.Currency) || !CurrencyPattern.IsMatch(gift.Currency))
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " currency must be a 3-letter upper-case ISO 4217 code.");
            }
            if (gift.Kind == GiftKind.None)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " kind is required.");
            }

            ValidateAmount(gift);
            ValidateBenefits(gift);
        }

        /// <summary>True for the four kinds whose gift is a payment of money.</summary>
        private static bool IsCashType(GiftKind kind)
        {
            return kind == GiftKind.Cash
                || kind == GiftKind.Check
                || kind == GiftKind.Card
                || kind == GiftKind.Ach;
        }

        /// <summary>Checks the amount against the gift kind, keeping cash and non-cash apart.</summary>
        private static void ValidateAmount(Gift gift)
        {
            long? amountMinor = gift.AmountMinor;
            if (amountMinor.HasValue && amountMinor.Value < 0L)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " amountMinor must not be negative.");
            }
            if (gift.Kind == GiftKind.NonCash)
            {
                ValidateNonCash(gift, amountMinor);
                return;
            }
            if (IsCashType(gift.Kind) && !amountMinor.HasValue)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is a cash-type gift and needs amountMinor.");
            }
        }

        /// <summary>Checks that every benefit that carries a value has a non-negative one.</summary>
        private static void ValidateBenefits(Gift gift)
        {
            for (int i = 0; i < gift.Benefits.Count; i++)
            {
                GiftBenefit benefit = gift.Benefits[i];
                long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                if (fairMarketValueMinor.HasValue && fairMarketValueMinor.Value < 0L)
                {
                    throw new ArgumentException(GiftPrefix + gift.Id + " benefit fairMarketValueMinor must not be negative.");
                }
            }
        }

        /// <summary>Checks the fields a non-cash gift needs instead of an amount.</summary>
        private static void ValidateNonCash(Gift gift, long? amountMinor)
        {
            if (amountMinor.HasValue)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and must not have amountMinor.");
            }
            if (string.IsNullOrWhiteSpace(gift.Description))
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and needs a description.");
            }
            if (gift.NonCashCategory == NonCashCategory.None)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and needs a nonCashCategory.");
            }
        }
    }
}
