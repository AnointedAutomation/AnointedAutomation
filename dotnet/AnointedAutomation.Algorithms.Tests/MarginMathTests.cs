// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Finance;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for margin math: margin is profit as a share of price and the inverse recovers price from cost and a
    /// target margin, with invalid inputs refused where they are typed.
    /// </summary>
    public class MarginMathTests
    {
        /// <summary>
        /// Proves the boundary where price equals cost yields zero margin.
        /// </summary>
        [Fact]
        public void Margin_BreakEven_ReturnsZero()
        {
            Assert.Equal(0m, MarginMath.Margin(50m, 50m));
        }

        /// <summary>
        /// Proves that a price below cost yields a negative margin, so a loss is represented rather than hidden.
        /// </summary>
        [Fact]
        public void Margin_LossSale_ReturnsNegativeShare()
        {
            Assert.Equal(-0.20m, MarginMath.Margin(25m, 30m));
        }

        /// <summary>
        /// Proves that a negative cost is refused, because cost cannot be less than zero in this model.
        /// </summary>
        [Fact]
        public void Margin_NegativeCost_Throws()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.Margin(10m, -1m));

            Assert.Equal("cost", ex.ParamName);
        }

        /// <summary>
        /// Proves that a zero or negative price is refused, because margin is undefined when price is not positive.
        /// </summary>
        [Fact]
        public void Margin_PriceNotPositive_Throws()
        {
            ArgumentOutOfRangeException zero = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.Margin(0m, 5m));
            ArgumentOutOfRangeException negative = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.Margin(-1m, 5m));

            Assert.Equal("price", zero.ParamName);
            Assert.Equal("price", negative.ParamName);
        }

        /// <summary>
        /// Proves the core identity Margin = (price - cost) / price for a normal profitable sale.
        /// </summary>
        [Fact]
        public void Margin_ProfitableSale_ReturnsShare()
        {
            Assert.Equal(0.30m, MarginMath.Margin(40m, 28m));
        }

        /// <summary>
        /// Proves the inverse identity at a 50 percent margin boundary case.
        /// </summary>
        [Fact]
        public void PriceForMargin_HalfMargin_ReturnsDoubleCost()
        {
            Assert.Equal(20m, MarginMath.PriceForMargin(10m, 0.5m));
        }

        /// <summary>
        /// Proves that a margin of 1 or greater is refused, because it would divide by zero or invert the price.
        /// </summary>
        [Fact]
        public void PriceForMargin_MarginAtOrAboveOne_Throws()
        {
            ArgumentOutOfRangeException atOne = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.PriceForMargin(10m, 1m));
            ArgumentOutOfRangeException aboveOne = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.PriceForMargin(10m, 1.2m));

            Assert.Equal("margin", atOne.ParamName);
            Assert.Equal("margin", aboveOne.ParamName);
        }

        /// <summary>
        /// Proves that a negative cost is refused for price calculation.
        /// </summary>
        [Fact]
        public void PriceForMargin_NegativeCost_Throws()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.PriceForMargin(-1m, 0.2m));

            Assert.Equal("cost", ex.ParamName);
        }

        /// <summary>
        /// Proves that a negative margin is refused for price calculation, because it would mean paying to sell below cost by target.
        /// </summary>
        [Fact]
        public void PriceForMargin_NegativeMargin_Throws()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => MarginMath.PriceForMargin(10m, -0.1m));

            Assert.Equal("margin", ex.ParamName);
        }

        /// <summary>
        /// Proves the round-trip identity: PriceForMargin applied to a cost and Margin(price,cost) recovers the original price.
        /// </summary>
        [Fact]
        public void PriceForMargin_RoundTripsWithMargin_ReturnsOriginalPrice()
        {
            decimal price = 40m;
            decimal cost = 28m;
            decimal margin = MarginMath.Margin(price, cost);

            Assert.Equal(price, MarginMath.PriceForMargin(cost, margin));
        }

        /// <summary>
        /// Proves the inverse identity PriceForMargin = cost / (1 - margin) for a standard target margin.
        /// </summary>
        [Fact]
        public void PriceForMargin_StandardMargin_ReturnsPrice()
        {
            Assert.Equal(40m, MarginMath.PriceForMargin(28m, 0.30m));
        }

        /// <summary>
        /// Proves the zero-cost boundary returns zero price for any valid margin.
        /// </summary>
        [Fact]
        public void PriceForMargin_ZeroCost_ReturnsZero()
        {
            Assert.Equal(0m, MarginMath.PriceForMargin(0m, 0.4m));
        }

        /// <summary>
        /// Proves that a zero margin returns cost unchanged, the boundary where no markup is applied.
        /// </summary>
        [Fact]
        public void PriceForMargin_ZeroMargin_ReturnsCost()
        {
            Assert.Equal(28m, MarginMath.PriceForMargin(28m, 0m));
        }
    }
}
