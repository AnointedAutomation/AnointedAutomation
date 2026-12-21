// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Statements
{
    /// <summary>
    /// Everything <see cref="StatementBuilder"/> needs from the caller: the statement wording, the clock that supplies
    /// the issue date, the household grouping and the optional date the donor is likely to file by. Nothing here has a
    /// hidden default.
    /// </summary>
    public sealed class StatementOptions
    {
        /// <summary>Creates statement options.</summary>
        /// <param name="texts">The statement texts to use. Not null.</param>
        /// <param name="clock">The only source of the issue date. Not null.</param>
        /// <param name="households">The grouping rules that decide who receives one statement. Not null.</param>
        /// <param name="donorFilingDeadline">
        /// The date by which the donor is likely to file, when the caller knows it. Leave it null to switch the
        /// <c>statement.over-250-without-acknowledgment</c> finding off.
        /// </param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public StatementOptions(StatementTexts texts, IClock clock, HouseholdOptions households, DateOnly? donorFilingDeadline)
        {
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (households == null)
            {
                throw new ArgumentNullException(nameof(households));
            }

            Texts = texts;
            Clock = clock;
            Households = households;
            DonorFilingDeadline = donorFilingDeadline;
        }

        /// <summary>The only source of the issue date.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IClock Clock { get; }

        /// <summary>The donor's likely filing date, or null when the timing rule is off.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public DateOnly? DonorFilingDeadline { get; }

        /// <summary>The grouping rules that decide who receives one statement.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public HouseholdOptions Households { get; }

        /// <summary>The statement texts to use.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public StatementTexts Texts { get; }
    }
}
