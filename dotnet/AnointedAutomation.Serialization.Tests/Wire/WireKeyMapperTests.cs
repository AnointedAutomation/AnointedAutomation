// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Serialization.Wire;
using Xunit;

namespace AnointedAutomation.Serialization.Tests.Wire
{
    /// <summary>The pure key rules of the wire boundary.</summary>
    public class WireKeyMapperTests
    {
        /// <summary>Data-valued keys are recognized; field names are not.</summary>
        [Fact]
        public void IsAutoOpaque_Cases()
        {
            Assert.True(WireKeyMapper.IsAutoOpaque(string.Empty));
            Assert.True(WireKeyMapper.IsAutoOpaque("123"));
            Assert.True(WireKeyMapper.IsAutoOpaque("black gray"));
            Assert.True(WireKeyMapper.IsAutoOpaque("gid://shopify/1"));
            Assert.True(WireKeyMapper.IsAutoOpaque("$ref"));
            Assert.True(WireKeyMapper.IsAutoOpaque("5f1d7c2e9a1b2c3d4e5f6a7b"));
            Assert.True(WireKeyMapper.IsAutoOpaque(Guid.NewGuid().ToString("D")));
            Assert.False(WireKeyMapper.IsAutoOpaque("line_items"));
            Assert.False(WireKeyMapper.IsAutoOpaque("item-description"));
        }

        /// <summary>Every style renders the same words its own way.</summary>
        [Fact]
        public void Render_EveryStyle()
        {
            IReadOnlyList<string> words = WireKeyMapper.Tokenize("OrderID");
            Assert.Equal("orderId", WireKeyMapper.Render(words, WireStyle.Camel));
            Assert.Equal("OrderId", WireKeyMapper.Render(words, WireStyle.Pascal));
            Assert.Equal("order_id", WireKeyMapper.Render(words, WireStyle.Snake));
            Assert.Equal("ORDER_ID", WireKeyMapper.Render(words, WireStyle.ScreamingSnake));
            Assert.Equal("order-id", WireKeyMapper.Render(words, WireStyle.Kebab));
            Assert.Equal("order.id", WireKeyMapper.Render(words, WireStyle.Dotted));
        }

        /// <summary>An acronym run ends where the next capitalized word starts.</summary>
        [Fact]
        public void Tokenize_AcronymThenWord_Splits()
        {
            Assert.Equal(new[] { "SKU", "List" }, Words("SKUList"));
            Assert.Equal(new[] { "Seller", "SKU" }, Words("SellerSKU"));
        }

        /// <summary>Digits attach to the current word and never start one.</summary>
        [Fact]
        public void Tokenize_DigitsAttach()
        {
            Assert.Equal(new[] { "address1" }, Words("address1"));
            Assert.Equal(new[] { "line2", "Text" }, Words("line2Text"));
        }

        /// <summary>Dots and underscores both split words.</summary>
        [Fact]
        public void Tokenize_Dotted_SplitsOnDot()
        {
            Assert.Equal(new[] { "a", "b", "c" }, Words("a.b_c"));
        }

        /// <summary>Dashes split words.</summary>
        [Fact]
        public void Tokenize_Kebab_SplitsOnDash()
        {
            Assert.Equal(new[] { "item", "description" }, Words("item-description"));
        }

        /// <summary>Underscores split words.</summary>
        [Fact]
        public void Tokenize_Snake_SplitsOnUnderscore()
        {
            Assert.Equal(new[] { "line", "items" }, Words("line_items"));
        }

        /// <summary>A reference key is PascalCase and an acronym renders as one word.</summary>
        [Fact]
        public void ToOurs_Reference_Pascal()
        {
            Assert.Equal("Sku", WireKeyMapper.ToOurs("sku", WireValueKind.Reference));
            Assert.Equal("Asin", WireKeyMapper.ToOurs("ASIN", WireValueKind.Reference));
        }

        /// <summary>A value key is camelCase.</summary>
        [Fact]
        public void ToOurs_Value_Camel()
        {
            Assert.Equal("totalPrice", WireKeyMapper.ToOurs("total_price", WireValueKind.Value));
        }

        /// <summary>A profile key exception beats the style rendering.</summary>
        [Fact]
        public void ToVendor_ProfileException_Wins()
        {
            WireProfile profile = Profile(WireStyle.Pascal, new Dictionary<string, string> { { "Asin", "ASIN" } });
            Assert.Equal("ASIN", WireKeyMapper.ToVendor("asin", profile));
            Assert.Equal("OrderId", WireKeyMapper.ToVendor("orderId", profile));
        }

        /// <summary>The profile rejects an empty name, a non-Pascal exception key and malformed opaque paths.</summary>
        [Fact]
        public void WireProfile_InvalidArguments_Throw()
        {
            Dictionary<string, string> none = new Dictionary<string, string>();
            List<string> noPaths = new List<string>();
            Assert.Throws<ArgumentException>(() => new WireProfile(string.Empty, WireStyle.Snake, none, noPaths));
            Assert.Throws<ArgumentException>(() => new WireProfile("P", WireStyle.Snake, new Dictionary<string, string> { { "asin", "ASIN" } }, noPaths));
            Assert.Throws<ArgumentException>(() => new WireProfile("P", WireStyle.Snake, none, new List<string> { "a//b" }));
            Assert.Throws<ArgumentException>(() => new WireProfile("P", WireStyle.Snake, none, new List<string> { "/a" }));
        }

        /// <summary>Opaque path syntax: root, any key, any array element, every object.</summary>
        [Fact]
        public void WireProfile_IsOpaqueObject_Syntax()
        {
            Dictionary<string, string> none = new Dictionary<string, string>();
            WireProfile profile = new WireProfile("P", WireStyle.Snake, none, new List<string> { string.Empty, "a/*", "list/[]/map" });
            Assert.True(profile.IsOpaqueObject(new List<string>()));
            Assert.True(profile.IsOpaqueObject(new List<string> { "a", "anything" }));
            Assert.False(profile.IsOpaqueObject(new List<string> { "a", "[]" }));
            Assert.True(profile.IsOpaqueObject(new List<string> { "list", "[]", "map" }));
            Assert.False(profile.IsOpaqueObject(new List<string> { "list" }));

            WireProfile all = new WireProfile("All", WireStyle.Camel, none, new List<string> { "**" });
            Assert.True(all.IsOpaqueObject(new List<string> { "x", "[]", "y" }));
        }

        private static WireProfile Profile(WireStyle style, Dictionary<string, string> exceptions) =>
            new WireProfile("MapperTest", style, exceptions, new List<string>());

        private static string[] Words(string key) => new List<string>(WireKeyMapper.Tokenize(key)).ToArray();
    }
}
