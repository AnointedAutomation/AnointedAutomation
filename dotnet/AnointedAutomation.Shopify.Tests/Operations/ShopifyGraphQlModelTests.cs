// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Shopify.GraphQL.Models;
using AnointedAutomation.Shopify.Operations;
using AnointedAutomation.Shopify.Tests.GraphQL;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.Operations
{

    public class ShopifyGraphQlModelTests
    {

        [Fact]
        public void Customer_Fixture_Deserializes()
        {
            ShopifyCustomer? c = ShopifyGraphQlJson.Read<ShopifyCustomer>(Data("customer.json", "customer"));
            Assert.NotNull(c);
            Assert.Equal("Sam", c.FirstName);
            Assert.Equal(12, c.NumberOfOrders);
            Assert.NotNull(c.AmountSpent);
            Assert.Equal(1234.56m, c.AmountSpent.Amount);
            Assert.Equal(new[] { "wholesale" }, c.Tags);
        }

        [Fact]
        public void Order_Fixture_Deserializes()
        {
            ShopifyOrder? o = ShopifyGraphQlJson.Read<ShopifyOrder>(Data("order.json", "order"));
            Assert.NotNull(o);
            Assert.Equal("#1001", o.Name);
            Assert.Null(o.CancelledAt);
            Assert.NotNull(o.TotalPriceSet);
            Assert.NotNull(o.TotalPriceSet.ShopMoney);
            Assert.Equal(45.50m, o.TotalPriceSet.ShopMoney.Amount);
            Assert.NotNull(o.TotalPriceSet.PresentmentMoney);
            Assert.Equal("CAD", o.TotalPriceSet.PresentmentMoney.CurrencyCode);
            Assert.NotNull(o.Customer);
            Assert.Equal(207119551, o.Customer.NumericId);
            Assert.NotNull(o.LineItems);
            Assert.NotNull(o.LineItems.Nodes);
            Assert.Equal(2, o.LineItems.Nodes.Count);
            Assert.Equal(2, o.LineItems.Nodes[0].Quantity);
            Assert.Null(o.LineItems.Nodes[1].Variant);
            Assert.Equal(new DateTimeOffset(2026, 3, 1, 15, 0, 0, TimeSpan.Zero), Assert.NotNull(o.CreatedAt).ToUniversalTime());
        }

        [Fact]
        public void Payloads_And_UserErrors_Deserialize()
        {
            using JsonDocument doc = JsonDocument.Parse("{\"metafields\":[{\"id\":\"gid://shopify/Metafield/9\"}],\"userErrors\":[{\"field\":[\"metafields\",\"0\",\"value\"],\"message\":\"Bad\",\"code\":\"INVALID\"}]}");
            ShopifyMetafieldsSetPayload? p = ShopifyGraphQlJson.Read<ShopifyMetafieldsSetPayload>(doc.RootElement);
            Assert.NotNull(p);
            Assert.NotNull(p.Metafields);
            Assert.Equal(9, p.Metafields[0].NumericId);
            Assert.NotNull(p.UserErrors);
            ShopifyUserError e = Assert.Single(p.UserErrors);
            Assert.Equal(new[] { "metafields", "0", "value" }, e.Field);
            Assert.Equal("INVALID", e.Code);
            using JsonDocument nul = JsonDocument.Parse("null");
            Assert.Null(ShopifyGraphQlJson.Read<ShopifyProduct>(nul.RootElement));
            Assert.Null(new ShopifyNode { Id = "not a gid" }.NumericId);
        }

        [Fact]
        public void Product_FixtureCost_ReadsThroughQueryCost()
        {
            ShopifyGraphQlResponse r = new ShopifyGraphQlResponse(200, ShopifyCatalogOperationsTests.Fixture("product.json"));
            Assert.NotNull(r.Cost);
            Assert.Equal(12, r.Cost.RequestedQueryCost);
            Assert.Equal(1995, r.Cost.CurrentlyAvailable);
        }

        [Fact]
        public void Product_Fixture_Deserializes()
        {
            ShopifyProduct? p = ShopifyGraphQlJson.Read<ShopifyProduct>(Data("product.json", "product"));
            Assert.NotNull(p);
            Assert.Equal(108828309, p.NumericId);
            Assert.Equal("ACTIVE", p.Status);
            Assert.Equal(new[] { "cotton", "summer" }, p.Tags);
            Assert.Equal(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), p.CreatedAt);
            Assert.NotNull(p.Variants);
            Assert.NotNull(p.Variants.Nodes);
            ShopifyProductVariant v = Assert.Single(p.Variants.Nodes);
            Assert.Equal(19.99m, v.Price);
            Assert.Null(v.CompareAtPrice);
            Assert.Equal(7, v.InventoryQuantity);
            Assert.NotNull(v.InventoryItem);
            Assert.True(v.InventoryItem.Tracked);
            Assert.False(p.Variants.PageInfo.HasNextPage);
            Assert.Equal("eyJsYXN0X2lkIjo0MzcyOTA3Nn0=", p.Variants.PageInfo.EndCursor);
        }
        private static JsonElement Data(string fixture, string field)
        {
            using JsonDocument doc = JsonDocument.Parse(ShopifyCatalogOperationsTests.Fixture(fixture));
            return doc.RootElement.GetProperty("data").GetProperty(field).Clone();
        }
    }
}
