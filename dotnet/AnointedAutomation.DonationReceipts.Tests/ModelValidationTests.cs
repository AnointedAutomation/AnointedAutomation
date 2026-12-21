// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #826: the shared model fails fast on an invalid field with the agreed message.</summary>
    public class ModelValidationTests
    {

        /// <summary>Proves a benefit with a negative fair market value is rejected and the message names the gift.</summary>
        [Fact]
        public void Benefit_NegativeValue_Throws()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A dinner", -1L, false, false) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.Cash, 100L, "USD", null, NonCashCategory.None, benefits));

            Assert.Equal("Gift gift-1 benefit fairMarketValueMinor must not be negative.", error.Message);
        }

        /// <summary>Proves a donor without an id is rejected before any message tries to name it.</summary>
        [Fact]
        public void Donor_EmptyId_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Donor(string.Empty, "Example Donor", "Donor", Address(), new List<string>(), null));

            Assert.Equal("Donor id is required.", error.Message);
        }

        /// <summary>Proves a cash-type gift without an amount is rejected instead of defaulting to zero.</summary>
        [Fact]
        public void Gift_CashWithoutAmount_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.Cash, null, "USD", null, NonCashCategory.None, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 is a cash-type gift and needs amountMinor.", error.Message);
        }

        /// <summary>Proves a lower-case currency is rejected: ISO 4217 codes are upper case, and no casing is silently fixed.</summary>
        [Fact]
        public void Gift_LowerCaseCurrency_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.Cash, 100L, "usd", null, NonCashCategory.None, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 currency must be a 3-letter upper-case ISO 4217 code.", error.Message);
        }

        /// <summary>Proves a negative amount is rejected and the message names the gift id, not a generic field.</summary>
        [Fact]
        public void Gift_NegativeAmount_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.Cash, -1L, "USD", null, NonCashCategory.None, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 amountMinor must not be negative.", error.Message);
        }

        /// <summary>Proves a non-cash gift carrying a cash amount is rejected, so the two cannot be mixed.</summary>
        [Fact]
        public void Gift_NonCashWithAmount_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.NonCash, 5000L, "USD", "A used piano", NonCashCategory.Property, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 is non-cash and must not have amountMinor.", error.Message);
        }

        /// <summary>Proves a non-cash gift without a description is rejected: the acknowledgment must say what was given.</summary>
        [Fact]
        public void Gift_NonCashWithoutDescription_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.NonCash, null, "USD", null, NonCashCategory.Property, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 is non-cash and needs a description.", error.Message);
        }

        /// <summary>Proves the undetermined kind is rejected, so an unknown gift type never reaches a rule.</summary>
        [Fact]
        public void Gift_NoneKind_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Gift(GiftKind.None, 100L, "USD", null, NonCashCategory.None, new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 kind is required.", error.Message);
        }

        /// <summary>Proves the short constructor keeps a cash gift exactly as given, so callers need not pass unused fields.</summary>
        [Fact]
        public void Gift_ShortConstructor_KeepsFields()
        {
            DateOnly date = new DateOnly(2026, 12, 1);
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A dinner", 2500L, false, false) };
            Gift gift = new Gift("gift-1", "donor-1", date, GiftKind.Cash, 12500L, "USD", benefits);

            Assert.Equal("gift-1", gift.Id);
            Assert.Equal("donor-1", gift.DonorId);
            Assert.Equal(date, gift.Date);
            Assert.Equal(GiftKind.Cash, gift.Kind);
            Assert.Equal(12500L, gift.AmountMinor);
            Assert.Equal("USD", gift.Currency);
            Assert.Null(gift.Description);
            Assert.Equal(NonCashCategory.None, gift.NonCashCategory);
            Assert.Null(gift.FundOrNote);
            Assert.Single(gift.Benefits);
            Assert.Equal("A dinner", gift.Benefits[0].Description);
        }

        /// <summary>Proves the short constructor cannot bypass non-cash validation by omitting the description.</summary>
        [Fact]
        public void Gift_ShortConstructor_NonCash_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Gift("gift-1", "donor-1", new DateOnly(2026, 12, 1), GiftKind.NonCash, null, "USD", new List<GiftBenefit>()));

            Assert.Equal("Gift gift-1 is non-cash and needs a description.", error.Message);
        }

        /// <summary>Proves a valid cash gift is kept exactly as given: every property and the copied lists match the input.</summary>
        [Fact]
        public void Gift_Valid_KeepsFields()
        {
            DateOnly date = new DateOnly(2026, 12, 1);
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A dinner", 2500L, false, false) };
            Gift gift = new Gift("gift-1", "donor-1", date, GiftKind.Cash, 12500L, "USD", null, NonCashCategory.None, "General fund", benefits);

            Assert.Equal("gift-1", gift.Id);
            Assert.Equal("donor-1", gift.DonorId);
            Assert.Equal(date, gift.Date);
            Assert.Equal(GiftKind.Cash, gift.Kind);
            Assert.Equal(12500L, gift.AmountMinor);
            Assert.Equal("USD", gift.Currency);
            Assert.Null(gift.Description);
            Assert.Equal(NonCashCategory.None, gift.NonCashCategory);
            Assert.Equal("General fund", gift.FundOrNote);
            Assert.Single(gift.Benefits);
            Assert.Equal("A dinner", gift.Benefits[0].Description);
            Assert.Equal(2500L, gift.Benefits[0].FairMarketValueMinor);
            Assert.False(gift.Benefits[0].IsInsubstantial);
            Assert.False(gift.Benefits[0].IsIntangibleReligious);
        }

        /// <summary>Proves an EIN without the NN-NNNNNNN dash is rejected with the exact message consumers match on.</summary>
        [Fact]
        public void Organization_BadEin_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Organization("Example Charity", "123456789", Address(), false, null, null));

            Assert.Equal("Organization ein must match NN-NNNNNNN.", error.Message);
        }

        /// <summary>Proves the other validated models keep their fields too, so validation never rewrites input.</summary>
        [Fact]
        public void Valid_Models_KeepFields()
        {
            Organization organization = Organization();
            Donor donor = Donor();

            Assert.Equal("Example Charity", organization.LegalName);
            Assert.Equal("12-3456789", organization.Ein);
            Assert.False(organization.IsReligiousOrg);
            Assert.Equal("donor-1", donor.Id);
            Assert.Equal("Example Donor", donor.DisplayName);
            Assert.Empty(donor.Emails);
            Assert.Null(donor.HouseholdId);
        }
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        private static Donor Donor()
        {
            return new Donor("donor-1", "Example Donor", "Donor", Address(), new List<string>(), null);
        }

        private static Gift Gift(DateOnly date, GiftKind kind, long? amountMinor, string currency, string? description, NonCashCategory nonCashCategory, IReadOnlyList<GiftBenefit> benefits)
        {
            return new Gift("gift-1", "donor-1", date, kind, amountMinor, currency, description, nonCashCategory, null, benefits);
        }

        private static Gift Gift(GiftKind kind, long? amountMinor, string currency, string? description, NonCashCategory nonCashCategory, IReadOnlyList<GiftBenefit> benefits)
        {
            return Gift(new DateOnly(2026, 12, 1), kind, amountMinor, currency, description, nonCashCategory, benefits);
        }

        private static Organization Organization()
        {
            return new Organization("Example Charity", "12-3456789", Address(), false, null, null);
        }
    }
}
