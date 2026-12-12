// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json.Nodes;
using AnointedAutomation.DonationReceipts.Receipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: every shared vector produces the exact JSON it records, and the npm package reads the same file, so
    /// one fixture proves the two stacks agree on the receipt data and the bytes.
    /// </summary>
    public class VectorTests
    {
        /// <summary>Proves the file still carries every case and an expected result, so a deleted case cannot pass.</summary>
        [Fact]
        public void Vectors_HaveEveryCaseAndAnExpectedResult()
        {
            JsonArray cases = VectorFixture.Load()["cases"]!.AsArray();

            Assert.Equal(VectorFixture.CaseCount, cases.Count);
            for (int i = 0; i < cases.Count; i++)
            {
                JsonNode? expected = cases[i]!["expected"];
                Assert.NotNull(expected);
                Assert.False(string.IsNullOrWhiteSpace(expected!.GetValue<string>()));
            }
        }

        /// <summary>Proves each vector's receipt serializes to exactly the JSON the file records.</summary>
        [Fact]
        public void EachCase_ProducesItsExpectedJson()
        {
            JsonObject root = VectorFixture.Load();
            JsonArray cases = root["cases"]!.AsArray();

            for (int i = 0; i < cases.Count; i++)
            {
                JsonObject vectorCase = cases[i]!.AsObject();
                string name = vectorCase["name"]!.GetValue<string>();
                string expected = vectorCase["expected"]!.GetValue<string>();

                Receipt receipt = VectorFixture.Build(root, vectorCase);

                Assert.True(
                    string.Equals(expected, receipt.ToJson(), System.StringComparison.Ordinal),
                    "Vector " + name + " produced different JSON:\n" + receipt.ToJson());
            }
        }

        /// <summary>Proves the vector builder reads the same shared address for every case.</summary>
        [Fact]
        public void Vectors_UseTheSharedAddress()
        {
            JsonObject root = VectorFixture.Load();

            Assert.Equal("1 Example Way", root["address"]!["line1"]!.GetValue<string>());
            Assert.Equal("US", root["address"]!["countryCode"]!.GetValue<string>());
        }
    }
}
