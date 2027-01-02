// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Text.Json;
using AnointedAutomation.Shopify;
using Xunit;

namespace AnointedAutomation.Shopify.Tests
{

    public class ShopifyMoneyTests
    {

        [Fact]
        public void DoubleAndCurrencyReaders()
        {
            JsonElement full = P("{\"s\":{\"shopMoney\":{\"amount\":\"9.5\",\"currencyCode\":\"EUR\"}},\"amount\":\"1\"}");
            JsonElement flatOnly = P("{\"s\":{\"shopMoney\":{}},\"amount\":2.25}");
            JsonElement broken = P("{\"s\":\"x\",\"amount\":\"no\"}");
            Assert.Equal(9.5, ShopifyMoney.ReadAmountDoubleOrZero(full, "s"));
            Assert.Equal(9.5, ShopifyMoney.ReadAmountDoubleOrFlatOrZero(full, "s"));
            Assert.Equal(0, ShopifyMoney.ReadAmountDoubleOrZero(flatOnly, "s"));
            Assert.Equal(2.25, ShopifyMoney.ReadAmountDoubleOrFlatOrZero(flatOnly, "s"));
            Assert.Equal(0, ShopifyMoney.ReadAmountDoubleOrFlatOrZero(broken, "s"));
            Assert.Equal("EUR", ShopifyMoney.ReadCurrencyOrNull(full, "s"));
            Assert.Null(ShopifyMoney.ReadCurrencyOrNull(flatOnly, "s"));
            Assert.Null(ShopifyMoney.ReadCurrencyOrNull(broken, "s"));
        }

        [Fact]
        public void Read_DefaultElement_Throws()
        {
            Assert.Throws<FormatException>(() => ShopifyMoney.Read(default, "totalSet"));
            Assert.False(ShopifyMoney.TryRead(default, "totalSet", out decimal _, out string? _));
        }

        [Theory]
        [InlineData("{\"totalSet\":{\"shopMoney\":{\"amount\":\"1,234.5\"}}}", "totalSet.shopMoney.currencyCode")]
        [InlineData("{\"totalSet\":{\"shopMoney\":{\"amount\":\"1\",\"currencyCode\":\"\"}}}", "totalSet.shopMoney.currencyCode")]
        [InlineData("{\"totalSet\":{\"shopMoney\":{\"amount\":\"x\",\"currencyCode\":\"USD\"}}}", "totalSet.shopMoney.amount")]
        [InlineData("{\"totalSet\":{\"shopMoney\":{\"amount\":null,\"currencyCode\":\"USD\"}}}", "totalSet.shopMoney.amount")]
        [InlineData("{\"totalSet\":{\"shopMoney\":{\"currencyCode\":\"USD\"}}}", "totalSet.shopMoney.amount")]
        [InlineData("{\"totalSet\":{\"shopMoney\":5}}", "totalSet.shopMoney")]
        [InlineData("{}", "totalSet.shopMoney")]
        [InlineData("[1]", "totalSet.shopMoney")]
        public void Read_MissingOrInvalid_ThrowsNamingField(string json, string field)
        {
            FormatException ex = Assert.Throws<FormatException>(() => ShopifyMoney.Read(P(json), "totalSet"));
            Assert.Contains("'" + field + "'", ex.Message);
            Assert.False(ShopifyMoney.TryRead(P(json), "totalSet", out decimal amount, out string? currency));
            Assert.Equal(0m, amount);
            Assert.Null(currency);
        }

        [Fact]
        public void Read_ParsesStringOrNumber()
        {
            Assert.Equal((12.50m, "USD"), ShopifyMoney.Read(P("{\"totalSet\":{\"shopMoney\":{\"amount\":\"12.50\",\"currencyCode\":\"USD\"}}}"), "totalSet"));
            Assert.Equal((3m, "CAD"), ShopifyMoney.Read(P("{\"totalSet\":{\"shopMoney\":{\"amount\":3,\"currencyCode\":\"CAD\"}}}"), "totalSet"));
            Assert.Equal((1234.5m, "USD"), ShopifyMoney.Read(P("{\"totalSet\":{\"shopMoney\":{\"amount\":\"1,234.5\",\"currencyCode\":\"USD\"}}}"), "totalSet"));
            Assert.Equal((0m, "USD"), ShopifyMoney.Read(P("{\"totalSet\":{\"shopMoney\":{\"amount\":\"0.00\",\"currencyCode\":\"USD\"}}}"), "totalSet"));
        }

        [Fact]
        public void TryReadAmount_SuccessAndFailure()
        {
            Assert.True(ShopifyMoney.TryReadAmount(P("{\"s\":{\"shopMoney\":{\"amount\":\"4.10\"}}}"), "s", out decimal amount));
            Assert.Equal(4.10m, amount);
            Assert.False(ShopifyMoney.TryReadAmount(P("{\"s\":{\"shopMoney\":{\"amount\":\"abc\"}}}"), "s", out decimal bad));
            Assert.Equal(0m, bad);
            Assert.False(ShopifyMoney.TryReadAmount(P("{\"s\":{}}"), "s", out decimal _));
            Assert.False(ShopifyMoney.TryReadAmount(default, "s", out decimal _));
        }

        [Fact]
        public void TryRead_Success()
        {
            Assert.True(ShopifyMoney.TryRead(P("{\"s\":{\"shopMoney\":{\"amount\":\"7.25\",\"currencyCode\":\"EUR\"}}}"), "s", out decimal amount, out string? currency));
            Assert.Equal(7.25m, amount);
            Assert.Equal("EUR", currency);
        }
        private static JsonElement P(string json) => JsonDocument.Parse(json).RootElement.Clone();
    }
}
