// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The outcome of the quid pro quo rules for one cash gift: whether IRS Publication 1771 requires a written
    /// disclosure, how much of the payment the donor may deduct, the exact disclosure text and the findings the rules
    /// produced. It is built by <see cref="QuidProQuo"/> and carried on <see cref="Receipt.QuidProQuoResult"/>.
    /// </summary>
    public sealed class QuidProQuoResult
    {
        private readonly IReadOnlyList<ReceiptFinding> _findings;

        /// <summary>
        /// Creates a result. The rules construct it; a caller reads it.
        /// </summary>
        /// <param name="disclosureRequired">True when the payment is over 75.00 and came with a substantial benefit.</param>
        /// <param name="paymentMinor">The whole payment in integer minor units.</param>
        /// <param name="benefitValueMinor">The summed good-faith value of the benefits in integer minor units.</param>
        /// <param name="deductibleMinor">The deductible part of the payment in integer minor units, never below zero.</param>
        /// <param name="statement">The disclosure text, or null when no disclosure is required.</param>
        /// <param name="findings">The findings the rules produced. The list is copied.</param>
        internal QuidProQuoResult(
            bool disclosureRequired,
            long paymentMinor,
            long benefitValueMinor,
            long deductibleMinor,
            string? statement,
            IReadOnlyList<ReceiptFinding> findings)
        {
            DisclosureRequired = disclosureRequired;
            PaymentMinor = paymentMinor;
            BenefitValueMinor = benefitValueMinor;
            DeductibleMinor = deductibleMinor;
            Statement = statement;
            _findings = new List<ReceiptFinding>(findings).AsReadOnly();
        }

        /// <summary>The summed good-faith value of the goods or services in integer minor units.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long BenefitValueMinor { get; }

        /// <summary>The part of the payment the donor may deduct in integer minor units, never below zero.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long DeductibleMinor { get; }

        /// <summary>
        /// True when IRS Publication 1771 requires the written quid pro quo disclosure: the payment is over 75.00 and
        /// the donor received goods or services that are not insubstantial.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool DisclosureRequired { get; }

        /// <summary>The findings the rules produced, in rule order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<ReceiptFinding> Findings { get { return _findings; } }

        /// <summary>The whole payment in integer minor units, which is the amount the 75.00 test uses.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long PaymentMinor { get; }

        /// <summary>
        /// The disclosure sentence with the payment and the benefit value filled in, or null when no disclosure is
        /// required.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Statement { get; }
    }
}
