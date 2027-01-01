// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The one place a model is checked. Every constructor calls the matching overload after assigning, so an invalid
    /// model cannot exist and no caller has to remember to validate.
    /// </summary>
    internal static class ModelValidator
    {
        private const string GiftPrefix = "Gift ";

        /// <summary>Checks an organization.</summary>
        /// <param name="organization">The organization to check.</param>
        /// <exception cref="ArgumentException">The legal name is missing, or the EIN is malformed.</exception>
        internal static void Validate(Organization organization)
        {
            if (string.IsNullOrWhiteSpace(organization.LegalName))
            {
                throw new ArgumentException("Organization legalName is required.");
            }
            if (string.IsNullOrEmpty(organization.Ein) || !ReceiptFormat.IsEin(organization.Ein))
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
            if (string.IsNullOrEmpty(gift.Currency) || !ReceiptFormat.IsCurrency(gift.Currency))
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " currency must be a 3-letter upper-case ISO 4217 code.");
            }
            if (gift.Kind == GiftKind.None)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " kind is required.");
            }

            ValidateAmountAndKind(gift);
            ValidateBenefits(gift);
        }

        /// <summary>Decides whether a gift kind is a payment of money.</summary>
        /// <param name="kind">The gift kind.</param>
        /// <returns>True for money gifts.</returns>
        private static bool IsCashType(GiftKind kind)
        {
            return kind == GiftKind.Cash
                || kind == GiftKind.Check
                || kind == GiftKind.Card
                || kind == GiftKind.Ach;
        }

        /// <summary>Checks that the amount of a gift agrees with its kind.</summary>
        /// <param name="gift">The gift.</param>
        private static void ValidateAmountAndKind(Gift gift)
        {
            long? amountMinor = gift.AmountMinor;
            if (amountMinor.HasValue && amountMinor.Value < 0)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " amountMinor must not be negative.");
            }

            if (IsCashType(gift.Kind) && !amountMinor.HasValue)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is a cash-type gift and needs amountMinor.");
            }
            if (gift.Kind == GiftKind.NonCash && amountMinor.HasValue)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and must not have amountMinor.");
            }
            ValidateNonCashDetails(gift);
        }

        /// <summary>Checks the goods or services given in return for a gift.</summary>
        /// <param name="gift">The gift.</param>
        private static void ValidateBenefits(Gift gift)
        {
            for (int i = 0; i < gift.Benefits.Count; i++)
            {
                GiftBenefit benefit = gift.Benefits[i];
                long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                if (fairMarketValueMinor.HasValue && fairMarketValueMinor.Value < 0)
                {
                    throw new ArgumentException(GiftPrefix + gift.Id + " benefit fairMarketValueMinor must not be negative.");
                }
            }
        }

        /// <summary>Checks the description and category required of a non-cash gift.</summary>
        /// <param name="gift">The gift.</param>
        private static void ValidateNonCashDetails(Gift gift)
        {
            if (gift.Kind == GiftKind.NonCash && string.IsNullOrWhiteSpace(gift.Description))
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and needs a description.");
            }
            if (gift.Kind == GiftKind.NonCash && gift.NonCashCategory == NonCashCategory.None)
            {
                throw new ArgumentException(GiftPrefix + gift.Id + " is non-cash and needs a nonCashCategory.");
            }
        }
    }
}
