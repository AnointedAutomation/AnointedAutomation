// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Proves NamingRules reproduces, byte for byte, the three private copies it replaced (Objects.API JsonCasingConvention,
// Repository.Mongo HybridElementNameConvention, Repository.Mongo SnakeCaseElementNameConvention).
// The legacy helpers retain the old casing formulas. Snake case expectations came from develop at 830357a6.

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Serialization.Naming;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{
    public class NamingRulesTests
    {

        private const string AaDuplicateLiteral1 = "address1";
        private const string AaDuplicateLiteral2 = "line_items";
        private const string AaDuplicateLiteral3 = "_Private";
        private const string AaDuplicateLiteral4 = "__Double";
        private const string AaDuplicateLiteral5 = "snake_case";
        private const string AaDuplicateLiteral6 = "Order.Name";
        private const string AaDuplicateLiteral7 = "url_value";
        public static readonly string?[] Names =
        {
            null, "", "a", "A", "_", "_id", "Id", "id", "ID", "URL", "URLValue", "UrlValue", "urlValue", "IOStream",
            "HTTPServerURL", "XMLHttpRequest", "ABC123Def", "Line2", "Address1", AaDuplicateLiteral1, "A1", "a1", "1st", "123",
            "LineItems", "lineItems", AaDuplicateLiteral2, "Line_Items", AaDuplicateLiteral3, AaDuplicateLiteral4, "Already_snake_Case", AaDuplicateLiteral5,
            "camelCase", "PascalCase", "SKU", "SkuId", "SKUId", "MyID", "MyIDs", "IDs", "iPhone", "IPhone", "eBay",
            AaDuplicateLiteral6, "a.B", "ÄpfelSaft", "élan", "X", "x", "XY", "xY", "Xy", "V2Api", "ApiV2", "GoogleTokenInfo",
            "IsPrivateEmail", "has Space", "Has-Dash", "Δelta", "ÉCOLE", "TaxID2023Value",
        };

        private static readonly Dictionary<string, string> SnakeCases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [""] = "",
            ["a"] = "a",
            ["A"] = "a",
            ["_"] = "_",
            ["_id"] = "_id",
            ["Id"] = "id",
            ["id"] = "id",
            ["ID"] = "id",
            ["URL"] = "url",
            ["URLValue"] = AaDuplicateLiteral7,
            ["UrlValue"] = AaDuplicateLiteral7,
            ["urlValue"] = AaDuplicateLiteral7,
            ["IOStream"] = "io_stream",
            ["HTTPServerURL"] = "http_server_url",
            ["XMLHttpRequest"] = "xml_http_request",
            ["ABC123Def"] = "abc123_def",
            ["Line2"] = "line2",
            ["Address1"] = AaDuplicateLiteral1,
            [AaDuplicateLiteral1] = AaDuplicateLiteral1,
            ["A1"] = "a1",
            ["a1"] = "a1",
            ["1st"] = "1st",
            ["123"] = "123",
            ["LineItems"] = AaDuplicateLiteral2,
            ["lineItems"] = AaDuplicateLiteral2,
            [AaDuplicateLiteral2] = AaDuplicateLiteral2,
            ["Line_Items"] = AaDuplicateLiteral2,
            [AaDuplicateLiteral3] = AaDuplicateLiteral3,
            [AaDuplicateLiteral4] = AaDuplicateLiteral4,
            ["Already_snake_Case"] = "already_snake_case",
            [AaDuplicateLiteral5] = AaDuplicateLiteral5,
            ["camelCase"] = "camel_case",
            ["PascalCase"] = "pascal_case",
            ["SKU"] = "sku",
            ["SkuId"] = "sku_id",
            ["SKUId"] = "sku_id",
            ["MyID"] = "my_id",
            ["MyIDs"] = "my_i_ds",
            ["IDs"] = "i_ds",
            ["iPhone"] = "i_phone",
            ["IPhone"] = "i_phone",
            ["eBay"] = "e_bay",
            [AaDuplicateLiteral6] = AaDuplicateLiteral6,
            ["a.B"] = "a.B",
            ["ÄpfelSaft"] = "äpfel_saft",
            ["élan"] = "élan",
            ["X"] = "x",
            ["x"] = "x",
            ["XY"] = "xy",
            ["xY"] = "x_y",
            ["Xy"] = "xy",
            ["V2Api"] = "v2_api",
            ["ApiV2"] = "api_v2",
            ["GoogleTokenInfo"] = "google_token_info",
            ["IsPrivateEmail"] = "is_private_email",
            ["has Space"] = "has _space",
            ["Has-Dash"] = "has-_dash",
            ["Δelta"] = "δelta",
            ["ÉCOLE"] = "école",
            ["TaxID2023Value"] = "tax_id2023_value",
        };

        [Theory]
        [InlineData("URLValue", "urlValue", "uRLValue")]
        [InlineData("IOStream", "ioStream", "iOStream")]
        [InlineData("ID", "id", "iD")]
        public void CamelStyles_DifferOnAcronyms(string name, string json, string firstChar)
        {
            Assert.Equal(json, NamingRules.ToCamelJson(name));
            Assert.Equal(firstChar, NamingRules.ToCamel(name));
        }

        [Fact]
        public void IsCamelMember_FollowsHybridRule()
        {
            Assert.True(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(int)));
            Assert.True(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(int?)));
            Assert.True(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(SampleStatus)));
            Assert.True(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(SampleStatus?)));
            Assert.True(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(DateTime)));
            Assert.True(NamingRules.IsCamelMember(typeof(SomeStruct), typeof(string)));
            Assert.False(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(string)));
            Assert.False(NamingRules.IsCamelMember(typeof(NamingRulesTests), typeof(List<int>)));
            // The nulls are deliberate: the test proves the non-nullable parameters reject them. A dynamic local
            // carries each one to the call without a null literal.
            dynamic? nullType = null;
            Assert.Throws<ArgumentNullException>(() => NamingRules.IsCamelMember(nullType, typeof(int)));
            Assert.Throws<ArgumentNullException>(() => NamingRules.IsCamelMember(typeof(int), nullType));
        }

        [Theory]
        [MemberData(nameof(NameData))]
        public void IsPureCasingVariant_MatchesLegacyGuard(string name)
        {
            if (name == null)
            {
                return;
            }

            foreach (string candidate in new[] { name, LegacyMongoCamel(name), LegacyPascal(name), SnakeCases[name], name + "x", "_id" })
            {
                bool legacy = string.Equals(candidate, name, StringComparison.Ordinal)
                    || string.Equals(candidate, LegacyMongoCamel(name), StringComparison.Ordinal)
                    || string.Equals(candidate, LegacyPascal(name), StringComparison.Ordinal);
                Assert.Equal(legacy, NamingRules.IsPureCasingVariant(candidate, name));
            }
        }

        public static IEnumerable<object?[]> NameData()
        {
            foreach (string? name in Names)
            {
                yield return new object?[] { name };
            }
        }

        [Theory]
        [MemberData(nameof(NameData))]
        public void ToCamelJson_MatchesLegacyJsonConvention(string name) =>
            Assert.Equal(LegacyJsonToCamel(name), NamingRules.ToCamelJson(name));

        [Theory]
        [MemberData(nameof(NameData))]
        public void ToCamel_MatchesLegacyMongoConventions(string name) =>
            Assert.Equal(LegacyMongoCamel(name), NamingRules.ToCamel(name));

        [Theory]
        [MemberData(nameof(NameData))]
        public void ToHybrid_MatchesLegacyFormulas(string name)
        {
            Type[] declaring = { typeof(NamingRulesTests), typeof(SomeStruct) };
            Type[] members = { typeof(string), typeof(int), typeof(long?), typeof(SampleStatus), typeof(NamingRulesTests), typeof(SomeStruct?) };
            foreach (Type d in declaring)
            {
                foreach (Type m in members)
                {
                    Type? nullableUnderlying = Nullable.GetUnderlyingType(m);
                    Type underlying = m;
                    if (nullableUnderlying != null)
                    {
                        underlying = nullableUnderlying;
                    }
                    bool camel = d.IsValueType || underlying.IsValueType;
                    Assert.Equal(camel ? LegacyJsonToCamel(name) : LegacyPascal(name), NamingRules.ToHybrid(name, d, m, CamelStyle.SystemTextJson));
                    Assert.Equal(camel ? LegacyMongoCamel(name) : LegacyPascal(name), NamingRules.ToHybrid(name, d, m, CamelStyle.FirstChar));
                }
            }
        }

        [Theory]
        [MemberData(nameof(NameData))]
        public void ToPascal_MatchesLegacy(string name) =>
            Assert.Equal(LegacyPascal(name), NamingRules.ToPascal(name));

        [Theory]
        [InlineData("LineItems", "line_items")]
        [InlineData("HTTPServer", "http_server")]
        [InlineData("Address1Line", "address1_line")]
        [InlineData("_id", "_id")]
        [InlineData("a.B", "a.B")]
        [InlineData("already", "already")]
        public void ToSnake_Examples(string name, string expected) => Assert.Equal(expected, NamingRules.ToSnake(name));

        [Theory]
        [MemberData(nameof(NameData))]
        public void ToSnake_MatchesLegacy(string name) =>
            Assert.Equal(LegacySnake(name), NamingRules.ToSnake(name));

        // Reference formulas and captured snake case values
        private static string LegacyJsonToCamel(string name) =>
            string.IsNullOrEmpty(name) ? name : JsonNamingPolicy.CamelCase.ConvertName(name);

        private static string LegacyMongoCamel(string n) =>
            string.IsNullOrEmpty(n) || char.IsLower(n[0]) ? n : char.ToLowerInvariant(n[0]) + n.Substring(1);

        private static string LegacyPascal(string name) =>
            string.IsNullOrEmpty(name) || char.IsUpper(name[0]) ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        private static string? LegacySnake(string? name) => name == null ? null : SnakeCases[name];

        private enum SampleStatus
        {
            A,
        }

        private struct SomeStruct
        {
        }
    }
}
