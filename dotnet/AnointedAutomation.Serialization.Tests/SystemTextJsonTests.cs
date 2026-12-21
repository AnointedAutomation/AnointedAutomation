// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnointedAutomation.Serialization.SystemTextJson;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{
    public enum Color
    {
        DarkRed,
        Blue,
    }

    public class Widget
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Count { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public DateTime CreatedAt { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonPropertyName("custom_name")]
        public string? Custom { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public int IDNumber { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Name { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? OrderId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public Point Origin { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public Color Shade { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public List<string>? Tags { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string? URLValue { get; set; }
    }

    public struct Point
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Label { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int X { get; set; }
    }

    public class SnakeDto
    {
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? FirstName { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Missing { get; set; }

        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long? OrderId { get; set; }
    }

    public class SystemTextJsonTests
    {

        [Fact]
        public void ConfigureApi_MatchesConventionAndReadsNumbersFromStrings()
        {
            JsonSerializerOptions a = new JsonSerializerOptions();
            AnointedJson.ConfigureApi(a);
            JsonSerializerOptions b = new JsonSerializerOptions();
            AnointedJson.ConfigureApi(b);

            Assert.Null(a.PropertyNamingPolicy);
            Assert.Null(a.DictionaryKeyPolicy);
            Assert.Equal(JsonNumberHandling.AllowReadingFromString, a.NumberHandling);
            Assert.NotSame(a.TypeInfoResolver, b.TypeInfoResolver);
            Assert.Equal(JsonSerializer.Serialize(Sample(), JsonCasingConvention.Options), JsonSerializer.Serialize(Sample(), a));

            Widget? read = JsonSerializer.Deserialize<Widget>("{\"count\":\"12\",\"orderId\":\"99\"}", a);
            Assert.NotNull(read);
            Assert.Equal(12, read.Count);
            Assert.Equal(99L, read.OrderId);
        }

        [Fact]
        public void ConfigureApi_WorksAfterDefaultResolverWasUsed()
        {
            JsonSerializer.Serialize(Sample());
            JsonSerializerOptions o = new JsonSerializerOptions();
            AnointedJson.ConfigureApi(o);
            Assert.Contains("\"count\":2", JsonSerializer.Serialize(Sample(), o));
            // The null is deliberate: the test proves the non-nullable parameter rejects it.
            dynamic? nullOptions = null;
            Assert.Throws<ArgumentNullException>(() => { AnointedJson.ConfigureApi(nullOptions); });
        }

        [Fact]
        public void Convention_AppliesHybridRule()
        {
            string json = JsonSerializer.Serialize(Sample(), JsonCasingConvention.Options);
            Assert.Equal(
                "{\"Name\":\"n\",\"count\":2,\"orderId\":5,\"shade\":\"darkRed\",\"createdAt\":\"2026-01-02T03:04:05Z\",\"Tags\":[\"t\"],\"origin\":{\"x\":1,\"label\":\"l\"},\"custom_name\":\"c\",\"URLValue\":\"u\",\"idNumber\":7}",
                json);
        }

        [Fact]
        public void Convention_SkipsAnonymousTypes()
        {
            string json = JsonSerializer.Serialize(new { snake_key = 1, Pascal = "p" }, JsonCasingConvention.Options);
            Assert.Equal("{\"snake_key\":1,\"Pascal\":\"p\"}", json);
        }

        [Fact]
        public void Presets_AreReadOnly_ButCopyable()
        {
            Assert.True(JsonPresets.CamelCase.IsReadOnly);
            Assert.Throws<InvalidOperationException>(() => JsonPresets.CamelCase.WriteIndented = true);
            JsonSerializerOptions copy = new JsonSerializerOptions(JsonPresets.CamelCase) { WriteIndented = true };
            Assert.True(copy.WriteIndented);
        }

        [Fact]
        public void Presets_HaveExactSettings()
        {
            Assert.Same(JsonNamingPolicy.SnakeCaseLower, JsonPresets.SnakeCase.PropertyNamingPolicy);
            Assert.True(JsonPresets.SnakeCase.PropertyNameCaseInsensitive);
            Assert.Equal(JsonNumberHandling.Strict, JsonPresets.SnakeCase.NumberHandling);

            Assert.Same(JsonNamingPolicy.SnakeCaseLower, JsonPresets.SnakeCaseLenient.PropertyNamingPolicy);
            Assert.True(JsonPresets.SnakeCaseLenient.PropertyNameCaseInsensitive);
            Assert.Equal(JsonNumberHandling.AllowReadingFromString, JsonPresets.SnakeCaseLenient.NumberHandling);

            Assert.Same(JsonNamingPolicy.SnakeCaseLower, JsonPresets.SnakeCaseWriteNulls.PropertyNamingPolicy);
            Assert.False(JsonPresets.SnakeCaseWriteNulls.PropertyNameCaseInsensitive);
            Assert.Equal(JsonIgnoreCondition.Never, JsonPresets.SnakeCaseWriteNulls.DefaultIgnoreCondition);

            Assert.Same(JsonNamingPolicy.CamelCase, JsonPresets.CamelCase.PropertyNamingPolicy);
            Assert.False(JsonPresets.CamelCase.PropertyNameCaseInsensitive);

            Assert.Same(JsonNamingPolicy.CamelCase, JsonPresets.CamelCaseInsensitive.PropertyNamingPolicy);
            Assert.True(JsonPresets.CamelCaseInsensitive.PropertyNameCaseInsensitive);

            Assert.Null(JsonPresets.CaseInsensitive.PropertyNamingPolicy);
            Assert.True(JsonPresets.CaseInsensitive.PropertyNameCaseInsensitive);

            Assert.True(JsonPresets.CaseInsensitiveLenient.PropertyNameCaseInsensitive);
            Assert.Equal(JsonNumberHandling.AllowReadingFromString, JsonPresets.CaseInsensitiveLenient.NumberHandling);

            Assert.Equal(JsonIgnoreCondition.WhenWritingNull, JsonPresets.IgnoreNulls.DefaultIgnoreCondition);
            Assert.Null(JsonPresets.IgnoreNulls.ReferenceHandler);

            Assert.Equal(JsonIgnoreCondition.WhenWritingNull, JsonPresets.IgnoreNullsAndCycles.DefaultIgnoreCondition);
            Assert.Same(ReferenceHandler.IgnoreCycles, JsonPresets.IgnoreNullsAndCycles.ReferenceHandler);

            Assert.Same(JsonCasingConvention.Options, JsonPresets.Api);
        }

        [Fact]
        public void Presets_SnakeCase_RoundTrips()
        {
            SnakeDto? dto = JsonSerializer.Deserialize<SnakeDto>("{\"FIRST_NAME\":\"a\",\"order_id\":5}", JsonPresets.SnakeCase);
            Assert.NotNull(dto);
            Assert.Equal("a", dto.FirstName);
            Assert.Equal(5L, dto.OrderId);
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SnakeDto>("{\"order_id\":\"5\"}", JsonPresets.SnakeCase));
            SnakeDto? lenient = JsonSerializer.Deserialize<SnakeDto>("{\"order_id\":\"5\"}", JsonPresets.SnakeCaseLenient);
            Assert.NotNull(lenient);
            Assert.Equal(5L, lenient.OrderId);
            Assert.Equal("{\"first_name\":\"a\",\"order_id\":null,\"missing\":null}",
                JsonSerializer.Serialize(new SnakeDto { FirstName = "a" }, JsonPresets.SnakeCaseWriteNulls));
            Assert.Equal("{\"FirstName\":\"a\"}", JsonSerializer.Serialize(new SnakeDto { FirstName = "a" }, JsonPresets.IgnoreNulls));
        }

        [Fact]
        public void UtcConverter_ConvertsLocal()
        {
            DateTime local = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Local);
            Assert.Equal(local.ToUniversalTime(), UtcDateTimeJsonConverter.ToUtc(local));
        }

        [Theory]
        [InlineData(DateTimeKind.Utc)]
        [InlineData(DateTimeKind.Unspecified)]
        public void UtcConverter_WritesZ(DateTimeKind kind)
        {
            DateTime value = new DateTime(2026, 3, 4, 5, 6, 7, 120, kind);
            string json = JsonSerializer.Serialize(value, JsonCasingConvention.Options);
            Assert.Equal("\"2026-03-04T05:06:07.12Z\"", json);
            Assert.Equal(DateTimeKind.Utc, UtcDateTimeJsonConverter.ToUtc(value).Kind);
        }
        private static Widget Sample() => new Widget
        {
            Name = "n",
            Count = 2,
            OrderId = 5,
            Shade = Color.DarkRed,
            CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified),
            Tags = new List<string> { "t" },
            Origin = new Point { X = 1, Label = "l" },
            Custom = "c",
            URLValue = "u",
            IDNumber = 7,
        };
    }
}
