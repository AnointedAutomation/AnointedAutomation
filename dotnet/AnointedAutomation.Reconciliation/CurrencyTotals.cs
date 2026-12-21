// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// The amounts of one currency across both sides of a reconciliation. The totals balance:
    /// <c>LeftTotal == MatchedLeft + RemainingLeft</c> and <c>RightTotal == MatchedRight + RemainingRight</c>,
    /// where everything not in a matched pair is remaining.
    /// </summary>
    public sealed class CurrencyTotals
    {
        /// <summary>
        /// Creates the totals of one currency.
        /// </summary>
        /// <param name="currency">The ISO 4217 currency code.</param>
        /// <param name="leftTotal">The sum of every left amount in the currency.</param>
        /// <param name="rightTotal">The sum of every right amount in the currency.</param>
        /// <param name="matchedLeft">The sum of the left amounts that are in a matched pair.</param>
        /// <param name="matchedRight">The sum of the right amounts that are in a matched pair.</param>
        /// <param name="remainingLeft">The left amounts that are not in a matched pair.</param>
        /// <param name="remainingRight">The right amounts that are not in a matched pair.</param>
        internal CurrencyTotals(
            string currency,
            decimal leftTotal,
            decimal rightTotal,
            decimal matchedLeft,
            decimal matchedRight,
            decimal remainingLeft,
            decimal remainingRight)
        {
            Currency = currency;
            LeftTotal = leftTotal;
            RightTotal = rightTotal;
            MatchedLeft = matchedLeft;
            MatchedRight = matchedRight;
            RemainingLeft = remainingLeft;
            RemainingRight = remainingRight;
        }

        /// <summary>Gets the ISO 4217 currency code the totals are in.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Currency { get; }

        /// <summary>Gets the sum of every left record amount in <see cref="Currency"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public decimal LeftTotal { get; }

        /// <summary>Gets the sum of the left amounts in matched pairs.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public decimal MatchedLeft { get; }

        /// <summary>Gets the sum of the right amounts in matched pairs.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public decimal MatchedRight { get; }

        /// <summary>Gets <see cref="LeftTotal"/> less <see cref="MatchedLeft"/>: every left amount that is not matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public decimal RemainingLeft { get; }

        /// <summary>Gets <see cref="RightTotal"/> less <see cref="MatchedRight"/>: every right amount that is not matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public decimal RemainingRight { get; }

        /// <summary>Gets the sum of every right record amount in <see cref="Currency"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal RightTotal { get; }
    }
}
