// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Objects.Billing;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public class ProductTests
    {
        [Fact]
        public void Constructor_ValidCurrency_AssignsExactly()
        {
            Product p = new Product("Shirt", 4.25m, "EUR", 19.99m, "p1", 3);
            Assert.Equal("EUR", p.Currency);
            Assert.Equal(4.25m, p.cost);
            Assert.Equal(19.99m, p.price);
            Assert.Equal(3, p.quantitySold);
        }

        [Fact]
        public void Constructor_NullCurrency_Throws()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullCurrency = null;
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new Product("Shirt", 1m, nullCurrency, 2m, "p1", 1));
            Assert.Equal("currency", ex.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("US")]
        [InlineData("USDD")]
        [InlineData("usd")]
        [InlineData("U5D")]
        [InlineData(" US")]
        public void Constructor_InvalidCurrency_Throws(string currency)
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() => new Product("Shirt", 1m, currency, 2m, "p1", 1));
            Assert.Equal("currency", ex.ParamName);
        }

        [Fact]
        public void Constructor_NullName_StillThrows()
        {
            dynamic? nullName = null;
            Assert.Throws<ArgumentNullException>(() => new Product(nullName, 1m, "USD", 2m, "p1", 1));
        }

        [Fact]
        public void ParameterlessConstructor_LeavesCurrencyUnset()
        {
            Product p = new Product();
            Assert.Null(p.Currency);
            Assert.Equal(1, p.quantitySold);
        }

        [Fact]
        public void RequireCurrencyCode_Null_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => Product.RequireCurrencyCode(null, "currency"));
            Assert.Equal("currency", ex.ParamName);
        }

        [Fact]
        public void GetTotalQuantitySold_SumsSalesPerProductName_AndZeroesUnsold()
        {
            List<Product> products = new List<Product>
            {
                new Product { Name = "Shirt" },
                new Product { Name = "Hat" }
            };
            List<Sale> sales = new List<Sale>
            {
                new Sale { MenuItem = "Shirt", quantitySold = 2 },
                new Sale { MenuItem = "Shirt", quantitySold = 3 }
            };

            List<Product> result = Product.GetTotalQuantitySold(products, sales);

            Assert.Equal(5, result[0].quantitySold);
            Assert.Equal(0, result[1].quantitySold);
        }

        [Fact]
        public void GetTotalQuantitySold_SaleWithoutMenuItem_Throws()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                Product.GetTotalQuantitySold(new List<Product> { new Product { Name = "Shirt" } }, new List<Sale> { new Sale() }));
            Assert.Equal("sales", ex.ParamName);
        }

        [Fact]
        public void GetTotalQuantitySold_ProductWithoutName_Throws()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                Product.GetTotalQuantitySold(new List<Product> { new Product() }, new List<Sale>()));
            Assert.Equal("products", ex.ParamName);
        }

        [Fact]
        public void RequireCurrencyCode_ReturnsValidCode()
        {
            Assert.Equal("GBP", Product.RequireCurrencyCode("GBP", "c"));
        }
    }
}
