// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Finance
{
    /// <summary>
    /// Profit as a share of price, and the price that yields a target share over cost.
    /// </summary>
    public static class MarginMath
    {
        /// <summary>
        /// Returns the profit margin as a share of price: (price - cost) / price. A result below zero means the price
        /// is below cost.
        /// </summary>
        /// <param name="price">The selling price. Must be greater than zero.</param>
        /// <param name="cost">The cost. Must not be negative.</param>
        /// <returns>The margin as a share of price, which may be negative when the price is below cost.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="price"/> is zero or less, or <paramref name="cost"/> is negative.</exception>
        /// <example>A price of 40 over a cost of 28: <c>Margin(40m, 28m)</c> returns 0.30.</example>
        [Algorithm(
            "margin",
            "Profit as a share of price: markup health, catalog pricing, ad spend break-even.",
            "price (decimal > 0), cost (decimal >= 0)",
            "decimal margin share (may be negative)",
            "margin 40 28 => 0.30")]
        public static decimal Margin(decimal price, decimal cost)
        {
            if (price <= 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(price),
                    "The price must be greater than zero, but it is " + price + ".");
            }

            if (cost < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cost),
                    "The cost must not be negative, but it is " + cost + ".");
            }

            return (price - cost) / price;
        }

        /// <summary>
        /// Returns the price that yields the target margin over cost: cost / (1 - margin). No rounding is applied; the
        /// caller rounds to the currency's precision.
        /// </summary>
        /// <param name="cost">The cost. Must not be negative.</param>
        /// <param name="margin">The target margin share. Must be zero or greater and less than 1.</param>
        /// <returns>The price that yields the target margin.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="cost"/> is negative, or <paramref name="margin"/> is negative or not less than 1.</exception>
        /// <example>A cost of 28 at a 30 percent margin: <c>PriceForMargin(28m, 0.30m)</c> returns 40.</example>
        [Algorithm(
            "price-for-margin",
            "Price that yields a target profit share over cost: catalog pricing, quote building, margin targets.",
            "cost (decimal >= 0), margin (decimal >= 0 and < 1)",
            "decimal price",
            "price-for-margin 28 0.30 => 40")]
        public static decimal PriceForMargin(decimal cost, decimal margin)
        {
            if (cost < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cost),
                    "The cost must not be negative, but it is " + cost + ".");
            }

            if (margin < 0m || margin >= 1m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(margin),
                    "The margin must be zero or greater and less than 1, but it is " + margin + ".");
            }

            return cost / (1m - margin);
        }
    }
}
