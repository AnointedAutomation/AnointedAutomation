// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #846: one audit runs every check over the same fake resolver and merges the findings.</summary>
    public class DeliverabilityAuditTests
    {
        /// <summary>Proves a domain with every record and header ready passes with a score of 100.</summary>
        [Fact]
        public async Task Audit_CompleteFixture_Passes()
        {
            FakeDnsResolver resolver = CompleteResolver();
            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
                new List<string> { "selector1" },
                Headers(),
                new BulkSenderProfile(0.02, true, true),
                new CampaignRegistration(
                    "Grace Chapel",
                    "Marketing",
                    "Weekly prayer reminders and event notices for our congregation.",
                    new List<string>
                    {
                        "Grace Chapel: service at 10am. Reply HELP, STOP to opt out.",
                        "Grace Chapel: event tonight. Reply HELP, STOP to opt out.",
                    },
                    "Members text JOIN to 55555 and agree to receive weekly reminders.",
                    "https://example.com/privacy",
                    "Up to 4 messages per month.",
                    "We do not share mobile information with third parties."));

            DeliverabilityAuditResult result = await DeliverabilityAudit.AuditAsync("example.com", options, resolver);

            Assert.True(result.Passed, result.ToText());
            Assert.Equal(100, result.Score);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "campaign.valid", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "spf.valid", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "dkim.valid", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "dmarc.valid", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "unsub.valid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a domain with no records reports the three missing codes and fails.</summary>
        [Fact]
        public async Task Audit_NoRecords_ReportsEveryMissingArea()
        {
            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
                new List<string> { "selector1" },
                Headers(),
                new BulkSenderProfile(0.02, true, true),
                null);

            DeliverabilityAuditResult result = await DeliverabilityAudit.AuditAsync("missing.example.com", options, new FakeDnsResolver());

            Assert.False(result.Passed);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "spf.record.missing", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "dkim.record.missing", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "dmarc.record.missing", System.StringComparison.Ordinal));
            Assert.Equal(40, result.Score);
        }

        /// <summary>Proves an audit without message headers reads no unsubscribe header and reports no unsubscribe finding.</summary>
        [Fact]
        public async Task Audit_NoHeaders_SkipsUnsubscribe()
        {
            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
                new List<string> { "selector1" },
                null,
                new BulkSenderProfile(0.02, true, true),
                null);

            DeliverabilityAuditResult result = await DeliverabilityAudit.AuditAsync("example.com", options, CompleteResolver());

            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code.StartsWith("unsub.", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.profile.skipped", System.StringComparison.Ordinal) == false);
        }

        /// <summary>Proves the audit refuses to run without a selector, because DKIM needs one explicitly.</summary>
        [Fact]
        public void Options_NoSelectors_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new DeliverabilityAuditOptions(new List<string>(), null, null, null));
        }

        /// <summary>Proves the report is deterministic: two runs over the same answers write the same JSON.</summary>
        [Fact]
        public async Task Audit_TwoRuns_WritesIdenticalJson()
        {
            DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
                new List<string> { "selector1" },
                Headers(),
                new BulkSenderProfile(0.02, true, true),
                null);

            DeliverabilityAuditResult first = await DeliverabilityAudit.AuditAsync("example.com", options, CompleteResolver());
            DeliverabilityAuditResult second = await DeliverabilityAudit.AuditAsync("example.com", options, CompleteResolver());

            Assert.Equal(first.ToJson(), second.ToJson());
        }

        private static IReadOnlyDictionary<string, string> Headers()
        {
            Dictionary<string, string> headers = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            headers["List-Unsubscribe"] = "<https://example.com/unsubscribe?id=1>";
            headers["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click";
            headers["DKIM-Signature"] = "v=1; a=rsa-sha256; d=example.com; s=selector1; h=from:to:list-unsubscribe:list-unsubscribe-post;";
            return headers;
        }

        private static FakeDnsResolver CompleteResolver()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 include:_spf.example.net -all"));
            resolver.Set("TXT", "_spf.example.net", TestFixtures.Txt("v=spf1 ip4:192.0.2.10 -all"));
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt(TestFixtures.DkimRecord(TestFixtures.Key2048)));
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; rua=mailto:dmarc@example.com"));
            return resolver;
        }
    }
}
