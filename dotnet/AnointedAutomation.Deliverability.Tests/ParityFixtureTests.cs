// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Marks the parity tests as a collection that never runs next to another one, because they read the
    /// process-wide resolver construction counter.
    /// </summary>
    [CollectionDefinition(ParityCollectionDefinition.Name, DisableParallelization = true)]
    public sealed class ParityCollectionDefinition
    {
        /// <summary>The collection name.</summary>
        public const string Name = "Deliverability parity fixtures";

        private ParityCollectionDefinition()
        {
        }
    }

    /// <summary>
    /// Covers #846: one shared fixture set, read by both stacks, proves every checker prints the same report for the
    /// same DNS answers, headers and registration, and that no fixture needs a network. Fixtures live in
    /// <c>TestData/parity/</c>; each one is byte-for-byte compared with the report the check prints.
    /// </summary>
    [Collection(ParityCollectionDefinition.Name)]
    public class ParityFixtureTests
    {
        private static readonly string ParityRoot = Path.Combine(AppContext.BaseDirectory, "TestData", "parity");

        /// <summary>Lists the DNS fixture file names as theory data.</summary>
        /// <returns>One row per file.</returns>
        public static IEnumerable<object[]> DnsFixtureNames()
        {
            return Names("dns");
        }

        /// <summary>Proves the code table is sorted ordinal and holds no duplicate.</summary>
        [Fact]
        public void FindingCodesTable_IsSortedAndUnique()
        {
            for (int i = 1; i < FindingCodes.All.Count; i++)
            {
                Assert.True(
                    string.CompareOrdinal(FindingCodes.All[i - 1], FindingCodes.All[i]) < 0,
                    "The code table is not sorted and unique at: " + FindingCodes.All[i]);
            }
        }

        /// <summary>Proves the shared set holds at least the twenty scenarios the issue asks for.</summary>
        [Fact]
        public void Fixtures_AtLeastTwenty()
        {
            List<ParityFixture> fixtures = AllFixtures();

            Assert.True(fixtures.Count >= 20, "The parity set holds " + fixtures.Count + " fixtures.");
        }

        /// <summary>
        /// Proves every finding code a checker defines is the expectation of at least one fixture, and that no fixture
        /// expects a code the table does not know.
        /// </summary>
        [Fact]
        public void Fixtures_CoverEveryFindingCode()
        {
            SortedSet<string> covered = new SortedSet<string>(StringComparer.Ordinal);
            foreach (ParityFixture fixture in AllFixtures())
            {
                foreach (string code in fixture.ExpectedCodes())
                {
                    covered.Add(code);
                }
            }

            List<string> uncovered = new List<string>();
            foreach (string code in FindingCodes.All)
            {
                if (!covered.Contains(code))
                {
                    uncovered.Add(code);
                }
            }

            SortedSet<string> known = new SortedSet<string>(FindingCodes.All, StringComparer.Ordinal);
            List<string> unknown = new List<string>();
            foreach (string code in covered)
            {
                if (!known.Contains(code))
                {
                    unknown.Add(code);
                }
            }

            Assert.True(uncovered.Count == 0, "Fixtures do not cover: " + string.Join(", ", uncovered));
            Assert.True(unknown.Count == 0, "Fixtures expect unknown codes: " + string.Join(", ", unknown));
        }

        /// <summary>Proves each domain fixture prints its expected report JSON byte for byte, offline.</summary>
        /// <param name="fileName">The fixture file name.</param>
        [Theory]
        [MemberData(nameof(DnsFixtureNames))]
        public async Task Fixtures_EachDns_MatchesExpectedJson(string fileName)
        {
            ParityFixture fixture = ParityFixture.Load(Path.Combine(ParityRoot, "dns", fileName));
            FakeDnsResolver resolver = fixture.CreateResolver();

            string actual = await fixture.ReportJsonAsync(resolver);

            Assert.Equal(fixture.Expected.GetRawText(), actual);
        }

        /// <summary>Proves each header fixture prints its expected report JSON byte for byte.</summary>
        /// <param name="fileName">The fixture file name.</param>
        [Theory]
        [MemberData(nameof(HeaderFixtureNames))]
        public async Task Fixtures_EachHeaders_MatchesExpectedJson(string fileName)
        {
            ParityFixture fixture = ParityFixture.Load(Path.Combine(ParityRoot, "headers", fileName));

            string actual = await fixture.ReportJsonAsync(fixture.CreateResolver());

            Assert.Equal(fixture.Expected.GetRawText(), actual);
        }

        /// <summary>Proves each registration fixture prints its expected report JSON byte for byte.</summary>
        /// <param name="fileName">The fixture file name.</param>
        [Theory]
        [MemberData(nameof(SmsFixtureNames))]
        public async Task Fixtures_EachSms_MatchesExpectedJson(string fileName)
        {
            ParityFixture fixture = ParityFixture.Load(Path.Combine(ParityRoot, "sms", fileName));

            string actual = await fixture.ReportJsonAsync(fixture.CreateResolver());

            Assert.Equal(fixture.Expected.GetRawText(), actual);
        }

        /// <summary>
        /// Proves no fixture builds the production resolver: every DNS read goes through the fake, so the suite runs
        /// offline and a real socket can never open.
        /// </summary>
        [Fact]
        public async Task Fixtures_NeverCreateRealResolver()
        {
            int before = UdpTcpDnsResolver.InstanceCount;

            foreach (ParityFixture fixture in AllFixtures())
            {
                string json = await fixture.ReportJsonAsync(fixture.CreateResolver());
                Assert.False(string.IsNullOrEmpty(json), fixture.Path);
            }

            Assert.Equal(before, UdpTcpDnsResolver.InstanceCount);
        }

        /// <summary>
        /// Proves reversing every record list of a domain fixture never changes the report, so the output depends on
        /// the answers and not on the order a resolver returns them.
        /// </summary>
        /// <param name="fileName">The fixture file name.</param>
        [Theory]
        [MemberData(nameof(DnsFixtureNames))]
        public async Task Fixtures_ReversedRecordOrder_SameOutput(string fileName)
        {
            ParityFixture fixture = ParityFixture.Load(Path.Combine(ParityRoot, "dns", fileName));
            string forward = await fixture.ReportJsonAsync(FakeDnsResolver.FromFixture(fixture.Records));

            FakeDnsResolver reversed = FakeDnsResolver.FromFixture(FakeDnsResolver.Reversed(fixture.Records));
            string backward = await fixture.ReportJsonAsync(reversed);

            Assert.Equal(forward, backward);
        }

        /// <summary>Proves a fixture with an unknown key is refused, so a typo cannot pass as a default.</summary>
        [Fact]
        public void Fixture_UnknownKey_Throws()
        {
            string path = Path.Combine(Path.GetTempPath(), "parity-unknown-key.json");
            File.WriteAllText(
                path,
                "{\"check\":\"spf\",\"domain\":\"example.com\",\"profile\":{\"bulk\":true,\"marketing\":false,\"spamRatePercent\":null,\"senderIps\":[]},\"records\":{},\"expected\":{},\"extra\":1}");

            try
            {
                Assert.Throws<InvalidDataException>(() => ParityFixture.Load(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>Lists the header fixture file names as theory data.</summary>
        /// <returns>One row per file.</returns>
        public static IEnumerable<object[]> HeaderFixtureNames()
        {
            return Names("headers");
        }

        /// <summary>Lists the SMS fixture file names as theory data.</summary>
        /// <returns>One row per file.</returns>
        public static IEnumerable<object[]> SmsFixtureNames()
        {
            return Names("sms");
        }

        private static void AddFixtures(List<ParityFixture> fixtures, string folder)
        {
            string[] files = Directory.GetFiles(Path.Combine(ParityRoot, folder), "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                fixtures.Add(ParityFixture.Load(files[i]));
            }
        }

        private static List<ParityFixture> AllFixtures()
        {
            List<ParityFixture> fixtures = new List<ParityFixture>();
            AddFixtures(fixtures, "dns");
            AddFixtures(fixtures, "headers");
            AddFixtures(fixtures, "sms");
            return fixtures;
        }

        private static IEnumerable<object[]> Names(string folder)
        {
            string[] files = Directory.GetFiles(Path.Combine(ParityRoot, folder), "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            List<object[]> rows = new List<object[]>();
            for (int i = 0; i < files.Length; i++)
            {
                rows.Add(new object[] { Path.GetFileName(files[i]) });
            }
            return rows;
        }
    }
}
