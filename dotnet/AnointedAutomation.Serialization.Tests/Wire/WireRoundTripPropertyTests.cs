// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AnointedAutomation.Serialization.Wire;
using Xunit;

namespace AnointedAutomation.Serialization.Tests.Wire
{
    /// <summary>One row of the shared key vector file.</summary>
    public sealed class WireKeyVector
    {
        /// <summary>Creates a row.</summary>
        public WireKeyVector(string vendorKey, WireValueKind kind, WireStyle style, string ours, string vendorBack)
        {
            VendorKey = vendorKey;
            Kind = kind;
            Style = style;
            Ours = ours;
            VendorBack = vendorBack;
        }

        /// <summary>The value kind.</summary>
        public WireValueKind Kind { get; }

        /// <summary>Expected Anointed key.</summary>
        public string Ours { get; }

        /// <summary>The style used to render back.</summary>
        public WireStyle Style { get; }

        /// <summary>Expected key rendered back in <see cref="Style"/>.</summary>
        public string VendorBack { get; }

        /// <summary>The vendor key.</summary>
        public string VendorKey { get; }
    }

    /// <summary>Seeded round-trip properties and the vector file shared with the API's Python migration.</summary>
    public class WireRoundTripPropertyTests
    {
        private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_.-";
        private const int Documents = 10000;
        private const int Seed = 20261217;

        private static readonly Regex DateString = new Regex(
            @"^[0-9]{4}-[0-9]{2}-[0-9]{2}(T[0-9]{2}:[0-9]{2}(:[0-9]{2}(\.[0-9]{1,9})?)?(Z|[+-][0-9]{2}:[0-9]{2})?)?\z",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private static readonly string[] Special = { "~x", "$x", "black gray", "123", "SKU", "ID", "URL", "ASIN", "item-description" };

        /// <summary>
        /// Inbound then Outbound returns the vendor document byte for byte, for every style, and every key Inbound
        /// produced is PascalCase (reference), camelCase (value), escaped or verbatim.
        /// </summary>
        [Fact]
        public void RoundTrip_RandomKeys_EveryStyle_ByteIdenticalKeys()
        {
            foreach (WireStyle style in Enum.GetValues<WireStyle>())
            {
                WireProfile profile = new WireProfile("RoundTrip" + style, style, new Dictionary<string, string>(), new List<string>());
                Random random = new Random(Seed);
                for (int i = 0; i < Documents; i++)
                {
                    string json = RandomObject(random, 0).ToJsonString();
                    WireResult result = WireBoundary.Inbound(profile, Encoding.UTF8.GetBytes(json));
                    JsonNode restored = WireBoundary.Outbound(profile, result.Data, result.Stamp);
                    Assert.True(string.Equals(json, restored.ToJsonString(), StringComparison.Ordinal), $"{style} document {i} did not round trip: {json}");
                    AssertOurCasing(result.Data, $"{style} document {i}: {json}");
                }
            }
        }

        /// <summary>The C# rules reproduce every row of the checked-in vector file (the API's Python migration asserts the same file).</summary>
        [Fact]
        public void RoundTrip_VectorsFile_MatchesPython()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Wire", "wire_key_vectors.json");
            IReadOnlyList<WireKeyVector> rows = ReadVectors(path);
            Assert.Equal(200, rows.Count);
            IReadOnlyList<WireKeyVector> generated = Generate(rows);
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.Equal(rows[i].Ours, generated[i].Ours);
                Assert.Equal(rows[i].VendorBack, generated[i].VendorBack);
            }
        }

        /// <summary>
        /// Computes the expected columns of the vector file from its inputs (vendorKey, kind, style) with the C# rules.
        /// Used to (re)generate the committed file.
        /// </summary>
        internal static IReadOnlyList<WireKeyVector> Generate(IReadOnlyList<WireKeyVector> inputs)
        {
            List<WireKeyVector> rows = new List<WireKeyVector>();
            foreach (WireKeyVector input in inputs)
            {
                string ours = WireKeyMapper.ToOurs(input.VendorKey, input.Kind);
                WireProfile profile = new WireProfile("Vector" + input.Style, input.Style, new Dictionary<string, string>(), new List<string>());
                rows.Add(new WireKeyVector(input.VendorKey, input.Kind, input.Style, ours, WireKeyMapper.ToVendor(ours, profile)));
            }

            return rows;
        }

        private static void AssertOurCasing(JsonNode? node, string context)
        {
            JsonObject? obj = node as JsonObject;
            if (obj != null)
            {
                foreach (KeyValuePair<string, JsonNode?> pair in obj)
                {
                    bool escaped = pair.Key.StartsWith('~');
                    if (!escaped && !WireKeyMapper.IsAutoOpaque(pair.Key))
                    {
                        bool expectUpper = KindOf(pair.Value) == WireValueKind.Reference;
                        Assert.True(char.IsUpper(pair.Key[0]) == expectUpper, $"key '{pair.Key}' has the wrong casing in {context}");
                    }

                    AssertOurCasing(pair.Value, context);
                }

                return;
            }

            JsonArray? array = node as JsonArray;
            if (array != null)
            {
                foreach (JsonNode? element in array)
                {
                    AssertOurCasing(element, context);
                }
            }
        }

        private static WireValueKind KindOf(JsonNode? node)
        {
            if (node == null)
            {
                return WireValueKind.Reference;
            }

            switch (node.GetValueKind())
            {
                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return WireValueKind.Value;
                case JsonValueKind.String:
                    if (DateString.IsMatch(node.GetValue<string>()))
                    {
                        return WireValueKind.Value;
                    }

                    return WireValueKind.Reference;
                default:
                    return WireValueKind.Reference;
            }
        }

        private static JsonArray RandomArray(Random random, int depth)
        {
            JsonArray array = new JsonArray();
            int length = random.Next(0, 4);
            for (int i = 0; i < length; i++)
            {
                array.Add(RandomValue(random, depth));
            }

            return array;
        }

        private static string RandomKey(Random random)
        {
            if (random.Next(100) < 5)
            {
                return Special[random.Next(Special.Length)];
            }

            int length = random.Next(1, 25);
            StringBuilder builder = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                builder.Append(Alphabet[random.Next(Alphabet.Length)]);
            }

            return builder.ToString();
        }

        private static JsonObject RandomObject(Random random, int depth)
        {
            JsonObject obj = new JsonObject();
            int count = random.Next(1, 6);
            for (int i = 0; i < count; i++)
            {
                obj[RandomKey(random)] = RandomValue(random, depth);
            }

            return obj;
        }

        private static JsonNode? RandomScalar(Random random, int choice)
        {
            switch (choice)
            {
                case 0:
                    return JsonValue.Create(random.Next());
                case 1:
                    return JsonValue.Create(random.NextDouble() * 1000);
                case 2:
                    return JsonValue.Create(random.Next(2) == 0);
                case 3:
                    return JsonValue.Create("text" + random.Next(100));
                case 4:
                    return JsonValue.Create("2026-12-17T10:00:00Z");
                case 5:
                    return null;
                default:
                    return JsonValue.Create("2026-12-17");
            }
        }

        private static JsonNode? RandomValue(Random random, int depth)
        {
            int choice = random.Next(depth < 4 ? 9 : 7);
            if (choice == 7)
            {
                return RandomObject(random, depth + 1);
            }

            if (choice == 8)
            {
                return RandomArray(random, depth + 1);
            }

            return RandomScalar(random, choice);
        }

        private static IReadOnlyList<WireKeyVector> ReadVectors(string path)
        {
            List<WireKeyVector> rows = new List<WireKeyVector>();
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (JsonElement row in document.RootElement.EnumerateArray())
                {
                    rows.Add(new WireKeyVector(
                        row.GetProperty("vendorKey").GetString()!,
                        Enum.Parse<WireValueKind>(row.GetProperty("kind").GetString()!),
                        Enum.Parse<WireStyle>(row.GetProperty("style").GetString()!),
                        row.GetProperty("ours").GetString()!,
                        row.GetProperty("vendorBack").GetString()!));
                }
            }

            return rows;
        }
    }
}
