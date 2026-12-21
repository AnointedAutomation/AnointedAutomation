// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.Serialization.Wire;
using Xunit;

namespace AnointedAutomation.Serialization.Tests.Wire
{
    /// <summary>A typed vendor DTO (hybrid member casing: value types camelCase, references PascalCase).</summary>
    public class WireOrderDto
    {
        /// <summary>Creation time.</summary>
        [JsonPropertyOrder(2)]
        public DateTime createdAt { get; set; }

        /// <summary>Order id.</summary>
        [JsonPropertyOrder(0)]
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Quantity.</summary>
        [JsonPropertyOrder(1)]
        public int quantity { get; set; }
    }

    /// <summary>A DTO that wrongly pins a wire name.</summary>
    public class WirePinnedDto
    {
        /// <summary>Pinned member.</summary>
        [JsonPropertyName("pinned")]
        public string Foo { get; set; } = string.Empty;
    }

    /// <summary>A DTO whose two members render to one vendor key.</summary>
    public class WireCollidingDto
    {
        /// <summary>First member.</summary>
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Second member, same snake_case rendering.</summary>
        public string Order_id { get; set; } = string.Empty;
    }

    /// <summary>The raw JsonNode path and the typed path of the wire boundary.</summary>
    public class WireBoundaryTests
    {
        /// <summary>Every member binds from its vendor key.</summary>
        [Fact]
        public void Deserialize_TypedDto_SnakeProfile_BindsEveryMember()
        {
            WireProfile profile = Profile("TypedSnakeDeserialize", WireStyle.Snake);
            byte[] json = Encoding.UTF8.GetBytes("{\"order_id\":\"1\",\"quantity\":2,\"created_at\":\"2026-12-17T00:00:00Z\"}");
            WireOrderDto dto = WireBoundary.Deserialize<WireOrderDto>(profile, json);
            Assert.Equal("1", dto.OrderId);
            Assert.Equal(2, dto.quantity);
            Assert.Equal(new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc), dto.createdAt);
        }

        /// <summary>A key in the wrong case does not bind (no case-insensitive reads).</summary>
        [Fact]
        public void Deserialize_WrongCaseKey_DoesNotBind()
        {
            WireProfile profile = Profile("TypedSnakeCase", WireStyle.Snake);
            WireOrderDto dto = WireBoundary.Deserialize<WireOrderDto>(profile, Encoding.UTF8.GetBytes("{\"ORDER_ID\":\"1\"}"));
            Assert.Equal(string.Empty, dto.OrderId);
        }

        /// <summary>A bare null document has nothing to map.</summary>
        [Fact]
        public void Inbound_BareNull_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => In(Profile("T", WireStyle.Snake), "null"));
        }

        /// <summary>The second of two keys that map to one Anointed key is escaped with '~' and restored.</summary>
        [Fact]
        public void Inbound_Collision_EscapesSecond()
        {
            WireProfile profile = Profile("T", WireStyle.Snake);
            WireResult result = In(profile, "{\"sku\":\"a\",\"SKU\":\"b\"}");
            Assert.Equal(new List<string> { "Sku", "~SKU" }, Keys(result.Data));
            Assert.Equal("{\"sku\":\"a\",\"SKU\":\"b\"}", WireBoundary.Outbound(profile, result.Data, result.Stamp).ToJsonString());
        }

        /// <summary>An ISO-8601 date string is a value, so its key is camelCase.</summary>
        [Fact]
        public void Inbound_DateString_Camel()
        {
            WireResult result = In(Profile("T", WireStyle.Snake), "{\"created_at\":\"2026-12-17T10:00:00Z\"}");
            Assert.Equal(new List<string> { "createdAt" }, Keys(result.Data));
            Assert.Empty(result.Stamp.Exceptions);
        }

        /// <summary>The longest supported timestamp remains a value. An extra digit makes it ordinary text.</summary>
        /// <param name="timestamp">The vendor string.</param>
        /// <param name="key">The expected mapped key.</param>
        [Theory]
        [InlineData("2026-12-17", "createdAt")]
        [InlineData("2026-12-17T10:00:00.123456789+00:00", "createdAt")]
        [InlineData("2026-12-17T10:00:00.1234567890+00:00", "CreatedAt")]
        [InlineData("2026-12-1", "CreatedAt")]
        public void Inbound_DateString_LengthBoundaries(string timestamp, string key)
        {
            WireResult result = In(Profile("T", WireStyle.Snake), "{\"created_at\":\"" + timestamp + "\"}");
            Assert.Equal(new List<string> { key }, Keys(result.Data));
            Assert.Empty(result.Stamp.Exceptions);
        }

        /// <summary>A key the profile cannot reverse is recorded by pointer and restored.</summary>
        [Fact]
        public void Inbound_IrregularKey_RecordsPointer()
        {
            WireProfile profile = Profile("T", WireStyle.Snake);
            string json = "{\"items\":[{\"SKU\":\"a\"},{\"sku\":\"b\"}]}";
            WireResult result = In(profile, json);
            Assert.Single(result.Stamp.Exceptions);
            Assert.Equal("/Items/0/Sku", result.Stamp.Exceptions[0].Pointer);
            Assert.Equal("SKU", result.Stamp.Exceptions[0].VendorKey);
            Assert.Equal(json, WireBoundary.Outbound(profile, result.Data, result.Stamp).ToJsonString());
        }

        /// <summary>The input tree is not mutated by the node overload.</summary>
        [Fact]
        public void Inbound_Node_DoesNotMutateInput()
        {
            JsonNode input = JsonNode.Parse("{\"order_id\":1}")!;
            WireBoundary.Inbound(Profile("T", WireStyle.Snake), input);
            Assert.Equal("{\"order_id\":1}", input.ToJsonString());
        }

        /// <summary>A null value keeps the reference (Pascal) casing.</summary>
        [Fact]
        public void Inbound_Null_Pascal()
        {
            WireResult result = In(Profile("T", WireStyle.Snake), "{\"note\":null}");
            Assert.Equal(new List<string> { "Note" }, Keys(result.Data));
        }

        /// <summary>Raw number text survives the round trip.</summary>
        [Fact]
        public void Inbound_NumberText_Preserved()
        {
            WireProfile profile = Profile("T", WireStyle.Snake);
            string json = "{\"price\":10.50,\"big\":12345678901234567890}";
            WireResult result = In(profile, json);
            Assert.Equal(json, WireBoundary.Outbound(profile, result.Data, result.Stamp).ToJsonString());
        }

        /// <summary>An opaque root and opaque children keep every key verbatim.</summary>
        [Fact]
        public void Inbound_OpaquePath_KeysVerbatim()
        {
            WireProfile profile = Profile("T", WireStyle.Snake, string.Empty, "*");
            WireResult result = In(profile, "{\"amazon\":{\"asin\":\"X\"}}");
            Assert.Equal("{\"amazon\":{\"asin\":\"X\"}}", result.Data.ToJsonString());
        }

        /// <summary>Inside an opaque object the data keys stay, the values below are still mapped.</summary>
        [Fact]
        public void Inbound_OpaqueValuesStillMapped()
        {
            WireProfile profile = Profile("T", WireStyle.Snake, "map");
            WireResult result = In(profile, "{\"map\":{\"dark navy\":{\"hex_code\":\"#000\"}}}");
            Assert.Equal("{\"Map\":{\"dark navy\":{\"HexCode\":\"#000\"}}}", result.Data.ToJsonString());
        }

        /// <summary>Keys starting with '$' or '~' are escaped (JSON Pointer safety) and restored.</summary>
        [Fact]
        public void Inbound_TildeAndDollarKeys_Escaped()
        {
            WireProfile profile = Profile("T", WireStyle.Snake);
            string json = "{\"$ref\":\"#/x\",\"~a\":1}";
            WireResult result = In(profile, json);
            Assert.Equal(new List<string> { "~$ref", "~~a" }, Keys(result.Data));
            Assert.Equal(json, WireBoundary.Outbound(profile, result.Data, result.Stamp).ToJsonString());
        }

        /// <summary>A pinned member name is refused when the options first meet the type.</summary>
        [Fact]
        public void OptionsFor_JsonPropertyNamePresent_Throws()
        {
            WireProfile profile = Profile("TypedPinned", WireStyle.Snake);
            Assert.Throws<InvalidOperationException>(() => WireBoundary.Serialize(profile, new WirePinnedDto()));
        }

        /// <summary>One options instance per profile name.</summary>
        [Fact]
        public void OptionsFor_SameProfile_ReturnsCachedInstance()
        {
            WireProfile profile = Profile("TypedCached", WireStyle.Snake);
            Assert.Same(WireBoundary.OptionsFor(profile), WireBoundary.OptionsFor(profile));
        }

        /// <summary>Two members that render to one vendor key are refused.</summary>
        [Fact]
        public void OptionsFor_TwoMembersSameVendorKey_Throws()
        {
            WireProfile profile = Profile("TypedColliding", WireStyle.Snake);
            Assert.Throws<InvalidOperationException>(() => WireBoundary.Serialize(profile, new WireCollidingDto()));
        }

        /// <summary>A stamp from another profile is refused.</summary>
        [Fact]
        public void Outbound_WrongProfileStamp_Throws()
        {
            WireProfile snake = Profile("Snake", WireStyle.Snake);
            WireProfile camel = Profile("Camel", WireStyle.Camel);
            WireResult result = In(snake, "{\"a\":1}");
            Assert.Throws<InvalidOperationException>(() => WireBoundary.Outbound(camel, result.Data, result.Stamp));
        }

        /// <summary>A DTO is written with the vendor's keys.</summary>
        [Fact]
        public void Serialize_TypedDto_EmitsVendorKeys()
        {
            WireProfile profile = Profile("TypedSnakeSerialize", WireStyle.Snake);
            WireOrderDto dto = new WireOrderDto
            {
                OrderId = "1",
                quantity = 2,
                createdAt = new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc),
            };
            Assert.Equal("{\"order_id\":\"1\",\"quantity\":2,\"created_at\":\"2026-12-17T00:00:00Z\"}", WireBoundary.Serialize(profile, dto));
        }

        private static WireResult In(WireProfile profile, string json) =>
            WireBoundary.Inbound(profile, Encoding.UTF8.GetBytes(json));

        private static List<string> Keys(JsonNode node)
        {
            List<string> keys = new List<string>();
            foreach (KeyValuePair<string, JsonNode?> pair in node.AsObject())
            {
                keys.Add(pair.Key);
            }

            return keys;
        }

        private static WireProfile Profile(string name, WireStyle style, params string[] opaquePaths) =>
            new WireProfile(name, style, new Dictionary<string, string>(), new List<string>(opaquePaths));
    }
}
