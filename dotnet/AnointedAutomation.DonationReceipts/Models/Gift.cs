// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// One gift: the calendar date it was given, how it was given, the amount in integer minor units of the stated
    /// currency for a cash-type gift, or a description and category for a non-cash gift.
    /// </summary>
    public sealed class Gift
    {
        private readonly IReadOnlyList<GiftBenefit> _benefits;

        /// <summary>Creates a gift without a designation, a non-cash description or a category.</summary>
        /// <param name="id">The caller's stable gift id. Not null or empty.</param>
        /// <param name="donorId">The id of the <see cref="Donor"/> the gift came from.</param>
        /// <param name="date">The calendar date the gift was given, with no time zone.</param>
        /// <param name="kind">How the gift was given. A non-cash gift needs the full constructor.</param>
        /// <param name="amountMinor">The amount in integer minor units of <paramref name="currency"/>.</param>
        /// <param name="currency">Three-letter upper-case ISO 4217 code.</param>
        /// <param name="benefits">What the donor received in return. The list is copied.</param>
        /// <exception cref="ArgumentException">A field is missing or contradicts the gift kind.</exception>
        public Gift(string id, string donorId, DateOnly date, GiftKind kind, long? amountMinor, string currency, IReadOnlyList<GiftBenefit> benefits)
            : this(id, donorId, date, kind, amountMinor, currency, null, NonCashCategory.None, null, benefits)
        {
        }

        /// <summary>Creates a gift.</summary>
        /// <param name="id">The caller's stable gift id. Not null or empty.</param>
        /// <param name="donorId">The id of the <see cref="Donor"/> the gift came from.</param>
        /// <param name="date">The calendar date the gift was given, with no time zone.</param>
        /// <param name="kind">How the gift was given. <see cref="GiftKind.None"/> is rejected.</param>
        /// <param name="amountMinor">
        /// The amount in integer minor units of <paramref name="currency"/> (USD cents when the currency is USD).
        /// Required for a cash-type gift and rejected for a non-cash gift.
        /// </param>
        /// <param name="currency">Three-letter upper-case ISO 4217 code.</param>
        /// <param name="description">What was given; required for a non-cash gift.</param>
        /// <param name="nonCashCategory">What kind of property, for a non-cash gift.</param>
        /// <param name="fundOrNote">The designated fund or a free note, when there is one.</param>
        /// <param name="benefits">What the donor received in return. The list is copied.</param>
        /// <exception cref="ArgumentException">A field is missing or contradicts the gift kind.</exception>
        public Gift(string id, string donorId, DateOnly date, GiftKind kind, long? amountMinor, string currency, string? description, NonCashCategory nonCashCategory, string? fundOrNote, IReadOnlyList<GiftBenefit> benefits)
        {
            Id = id;
            DonorId = donorId;
            Date = date;
            Kind = kind;
            AmountMinor = amountMinor;
            Currency = currency;
            Description = description;
            NonCashCategory = nonCashCategory;
            FundOrNote = fundOrNote;
            _benefits = new List<GiftBenefit>(benefits).AsReadOnly();
            ModelValidator.Validate(this);
        }

        /// <summary>The amount in integer minor units of <see cref="Currency"/>, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long? AmountMinor { get; }

        /// <summary>What the donor received in return.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyList<GiftBenefit> Benefits { get { return _benefits; } }

        /// <summary>Three-letter upper-case ISO 4217 code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Currency { get; }

        /// <summary>The calendar date the gift was given, with no time zone.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateOnly Date { get; }

        /// <summary>What was given, for a non-cash gift.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? Description { get; }

        /// <summary>The id of the <see cref="Donor"/> the gift came from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string DonorId { get; }

        /// <summary>The designated fund or a free note, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string? FundOrNote { get; }

        /// <summary>The caller's stable gift id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>How the gift was given.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public GiftKind Kind { get; }

        /// <summary>What kind of property a non-cash gift is.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public NonCashCategory NonCashCategory { get; }
    }
}
