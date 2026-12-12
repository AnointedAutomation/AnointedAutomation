// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers the parity fixture loader of #846: a fixture name that is absent is NXDOMAIN, a listed name without the
    /// asked type is NODATA, a status word answers as that status, and a type or status the resolver cannot answer is
    /// refused instead of guessed. It sits in the non-parallel parity collection, because one test asserts on the
    /// process-wide creation counter that checker tests elsewhere increment at the same time.
    /// </summary>
    [Collection(ParityCollectionDefinition.Name)]
    public class FakeDnsResolverFromFixtureTests
    {
        /// <summary>Proves a name the fixture does not list answers NXDOMAIN.</summary>
        [Fact]
        public async Task FromFixture_AbsentName_IsNxDomain()
        {
            FakeDnsResolver resolver = FromFixture("{\"example.com\":{\"TXT\":[\"v=spf1 -all\"]}}");

            DnsResult result = await resolver.QueryTxtAsync("other.example.com");

            Assert.Equal(DnsStatus.NxDomain, result.Status);
        }

        /// <summary>Proves a listed name with no record of the asked type answers NODATA, not NXDOMAIN.</summary>
        [Fact]
        public async Task FromFixture_KnownNameWithoutType_IsNoData()
        {
            FakeDnsResolver resolver = FromFixture("{\"example.com\":{\"TXT\":[\"v=spf1 -all\"]}}");

            DnsResult result = await resolver.QueryAAsync("example.com");

            Assert.Equal(DnsStatus.NoData, result.Status);
        }

        /// <summary>Proves a status word in the fixture answers that status, so a fixture states a DNS failure.</summary>
        [Fact]
        public async Task FromFixture_StatusWord_AnswersThatStatus()
        {
            FakeDnsResolver resolver = FromFixture("{\"slow.example.com\":{\"TXT\":\"timeout\"}}");

            DnsResult result = await resolver.QueryTxtAsync("slow.example.com");

            Assert.Equal(DnsStatus.Timeout, result.Status);
            Assert.Empty(result.Records);
        }

        /// <summary>Proves a record type the resolver does not answer is refused, so a fixture typo fails loudly.</summary>
        [Fact]
        public void FromFixture_UnknownType_Throws()
        {
            JsonElement records = Parse("{\"example.com\":{\"SPF\":[\"v=spf1 -all\"]}}");

            Assert.Throws<ArgumentException>(() => FakeDnsResolver.FromFixture(records));
        }

        /// <summary>Proves a status word the resolver does not know is refused instead of read as an answer.</summary>
        [Fact]
        public void FromFixture_UnknownStatus_Throws()
        {
            JsonElement records = Parse("{\"example.com\":{\"TXT\":\"refused\"}}");

            Assert.Throws<ArgumentException>(() => FakeDnsResolver.FromFixture(records));
        }

        /// <summary>Proves reversing a fixture turns every record list around, which is what the determinism test feeds
        /// a check.</summary>
        [Fact]
        public async Task Reversed_TurnsEveryListAround()
        {
            JsonElement records = Parse("{\"example.com\":{\"TXT\":[\"one\",\"two\",\"three\"]}}");

            FakeDnsResolver resolver = FakeDnsResolver.FromFixture(FakeDnsResolver.Reversed(records));
            DnsResult result = await resolver.QueryTxtAsync("example.com");

            Assert.Equal(DnsStatus.Ok, result.Status);
            Assert.Equal("three", result.Records[0]);
            Assert.Equal("two", result.Records[1]);
            Assert.Equal("one", result.Records[2]);
        }

        /// <summary>
        /// Proves every fixture resolver is counted, so a test can tell a fake from a real one. Safe to assert the
        /// exact delta because no other collection runs during the parity collection.
        /// </summary>
        [Fact]
        public void FromFixture_CountsCreation()
        {
            int before = FakeDnsResolver.Created;

            FakeDnsResolver.FromFixture(Parse("{}"));

            Assert.Equal(before + 1, FakeDnsResolver.Created);
        }

        private static FakeDnsResolver FromFixture(string json)
        {
            return FakeDnsResolver.FromFixture(Parse(json));
        }

        private static JsonElement Parse(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return document.RootElement.Clone();
            }
        }
    }
}
