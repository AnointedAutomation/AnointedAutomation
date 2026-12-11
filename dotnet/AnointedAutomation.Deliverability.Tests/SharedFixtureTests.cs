// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #846 and #835: both stacks read the same `fixtures/deliverability/*.json` files, and this test asserts the
    /// .NET audit writes the npm audit's JSON byte for byte, in any record order.
    /// </summary>
    public class SharedFixtureTests
    {
        /// <summary>Proves the clean fixture writes exactly the JSON the npm package recorded.</summary>
        /// <param name="name">The fixture name.</param>
        [Theory]
        [InlineData("clean")]
        [InlineData("missing")]
        [InlineData("campaign")]
        public async Task Fixture_WritesTheSharedExpectedJson(string name)
        {
            JsonElement fixture = ReadJson(FixturePath(name + ".json"));
            JsonElement expected = fixture.GetProperty("expected");

            DeliverabilityAuditResult result = await RunAudit(fixture, false);

            Assert.Equal(Text(expected.GetProperty("json")), result.ToJson());
            Assert.Equal(expected.GetProperty("score").GetInt32(), result.Score);
            Assert.Equal(CodesOf(expected), CodesOf(result));
        }

        /// <summary>Proves the record order in an answer table does not change a single byte, so findings are deterministic.</summary>
        /// <param name="name">The fixture name.</param>
        [Theory]
        [InlineData("clean")]
        [InlineData("campaign")]
        public async Task Fixture_ReversedRecords_WritesTheSameJson(string name)
        {
            JsonElement fixture = ReadJson(FixturePath(name + ".json"));
            JsonElement expected = fixture.GetProperty("expected");

            DeliverabilityAuditResult result = await RunAudit(fixture, true);

            Assert.Equal(Text(expected.GetProperty("json")), result.ToJson());
        }

        /// <summary>Proves the shared catalogue lists exactly the codes this package can report, with the same severities.</summary>
        [Fact]
        public void Catalogue_MatchesEveryCodeAndSeverity()
        {
            JsonElement codes = ReadJson(FixturePath("codes.json")).GetProperty("codes");

            List<string> shared = new List<string>();
            foreach (JsonProperty property in codes.EnumerateObject())
            {
                shared.Add(property.Name + ":" + Text(property.Value));
            }
            shared.Sort(StringComparer.Ordinal);

            List<string> local = new List<string>();
            foreach (KeyValuePair<string, DeliverabilitySeverity> pair in FindingCodes.All)
            {
                local.Add(pair.Key + ":" + pair.Value.ToString().ToLowerInvariant());
            }
            local.Sort(StringComparer.Ordinal);

            Assert.Equal(shared, local);
        }

        /// <summary>Proves every catalogued code can carry its severity into a report, so no code is left unchecked.</summary>
        [Fact]
        public void Catalogue_EveryCodeRoundTripsAtItsSeverity()
        {
            foreach (KeyValuePair<string, DeliverabilitySeverity> pair in FindingCodes.All)
            {
                DeliverabilityReport report = new DeliverabilityReport();
                report.Add(new DeliverabilityFinding(pair.Key, pair.Value, "A message.", "evidence", Docs.Spf));

                DeliverabilityFinding finding = Assert.Single(report.Findings);
                Assert.Equal(pair.Key, finding.Code);
                Assert.Equal(pair.Value, finding.Severity);
            }
        }

        /// <summary>Proves the two rules tables are the same file content, so a threshold changes in both stacks at once.</summary>
        [Fact]
        public void CampaignRules_AreIdenticalInBothStacks()
        {
            string root = RepositoryRoot();
            string dotnetRules = File.ReadAllText(Path.Combine(root, "dotnet", "AnointedAutomation.Deliverability", "rules", "campaign-rules.json"));
            string jsRules = File.ReadAllText(Path.Combine(root, "js", "anointed-deliverability", "src", "rules", "campaign-rules.json"));

            Assert.Equal(dotnetRules, jsRules);
        }

        private static async Task<DeliverabilityAuditResult> RunAudit(JsonElement root, bool reverseRecords)
        {
            FakeDnsResolver resolver = Resolver(root.GetProperty("records"), reverseRecords);

            List<string> selectors = new List<string>();
            foreach (JsonElement selector in root.GetProperty("selectors").EnumerateArray())
            {
                selectors.Add(Text(selector));
            }

            IReadOnlyDictionary<string, string>? headers = null;
            JsonElement headersElement = root.GetProperty("headers");
            if (headersElement.ValueKind == JsonValueKind.Object)
            {
                Dictionary<string, string> table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty header in headersElement.EnumerateObject())
                {
                    table[header.Name] = Text(header.Value);
                }
                headers = table;
            }

            BulkSenderProfile? profile = null;
            JsonElement profileElement = root.GetProperty("profile");
            if (profileElement.ValueKind == JsonValueKind.Object)
            {
                profile = new BulkSenderProfile(
                    profileElement.GetProperty("spamRatePercent").GetDouble(),
                    profileElement.GetProperty("tlsEnabled").GetBoolean(),
                    profileElement.GetProperty("reverseDnsValid").GetBoolean());
            }

            CampaignRegistration? campaign = null;
            JsonElement campaignElement = root.GetProperty("campaign");
            if (campaignElement.ValueKind == JsonValueKind.Object)
            {
                List<string> samples = new List<string>();
                foreach (JsonElement sample in campaignElement.GetProperty("sampleMessages").EnumerateArray())
                {
                    samples.Add(Text(sample));
                }
                campaign = new CampaignRegistration(
                    Text(campaignElement.GetProperty("brand")),
                    Text(campaignElement.GetProperty("useCase")),
                    Text(campaignElement.GetProperty("description")),
                    samples,
                    Text(campaignElement.GetProperty("optInDescription")),
                    OptionalText(campaignElement, "privacyPolicyUrl"),
                    OptionalText(campaignElement, "frequency"),
                    OptionalText(campaignElement, "dataSharingStatement"));
            }

            string domain = Text(root.GetProperty("domain"));
            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(selectors, headers, profile, campaign);
            return await DeliverabilityAudit.AuditAsync(domain, options, resolver);
        }

        private static FakeDnsResolver Resolver(JsonElement records, bool reverse)
        {
            List<JsonElement> ordered = new List<JsonElement>();
            foreach (JsonElement record in records.EnumerateArray())
            {
                ordered.Add(record);
            }
            if (reverse)
            {
                ordered.Reverse();
            }

            FakeDnsResolver resolver = new FakeDnsResolver();
            foreach (JsonElement record in ordered)
            {
                List<string> texts = new List<string>();
                foreach (JsonElement value in record.GetProperty("records").EnumerateArray())
                {
                    texts.Add(Text(value));
                }

                DnsStatus parsed = (DnsStatus)Enum.Parse(typeof(DnsStatus), Text(record.GetProperty("status")), ignoreCase: true);
                resolver.Set(Text(record.GetProperty("type")), Text(record.GetProperty("name")), new DnsResult(parsed, texts));
            }
            return resolver;
        }

        private static string? OptionalText(JsonElement element, string property)
        {
            JsonElement value;
            if (!element.TryGetProperty(property, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
            return Text(value);
        }

        private static string Text(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("A shared fixture field is not a string.");
            }
            string? value = element.GetString();
            if (value == null)
            {
                throw new InvalidOperationException("A shared fixture field is empty.");
            }
            return value;
        }

        private static List<string> CodesOf(JsonElement expected)
        {
            List<string> codes = new List<string>();
            foreach (JsonElement code in expected.GetProperty("codes").EnumerateArray())
            {
                codes.Add(Text(code));
            }
            return codes;
        }

        private static List<string> CodesOf(DeliverabilityAuditResult result)
        {
            List<string> codes = new List<string>();
            foreach (DeliverabilityFinding finding in result.Report.Findings)
            {
                codes.Add(finding.Code + ":" + finding.Severity.ToString().ToLowerInvariant());
            }
            return codes;
        }

        private static JsonElement ReadJson(string path)
        {
            Assert.True(File.Exists(path), "Missing shared fixture " + path + ".");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.Clone();
        }

        private static string FixturePath(string file)
        {
            return Path.Combine(RepositoryRoot(), "fixtures", "deliverability", file);
        }

        private static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")) && Directory.Exists(Path.Combine(directory.FullName, "fixtures")))
                {
                    return directory.FullName;
                }
                directory = directory.Parent;
            }
            throw new InvalidOperationException("The repository root was not found above " + AppContext.BaseDirectory + ".");
        }
    }
}
