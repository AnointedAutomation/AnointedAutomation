// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #840: the DMARC check reads the policy, alignment, reporting and subdomain tags.</summary>
    public class DmarcCheckTests
    {
        /// <summary>Proves a missing record fails with a code that names the name that was queried.</summary>
        [Fact]
        public async Task Check_MissingRecord_ReportsMissing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            DeliverabilityFinding finding = Assert.Single(report.Findings);
            Assert.Equal("dmarc.record.missing", finding.Code);
            Assert.Equal("_dmarc.example.com", finding.Evidence);
        }

        /// <summary>Proves a reject policy with an aggregate report address is valid.</summary>
        [Fact]
        public async Task Check_RejectPolicy_IsValid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.valid", System.StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves p=none is a warning with the exact JSON both stacks must write, the cross-stack fixture for #846.
        /// </summary>
        [Fact]
        public async Task Check_NonePolicy_WritesSharedJson()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=none; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Equal(
                "{\"passed\":true,\"errorCount\":0,\"warningCount\":1,\"infoCount\":1,\"findings\":["
                + "{\"code\":\"dmarc.policy.none\",\"severity\":\"warning\",\"message\":\"The DMARC policy is none, so failing mail is only reported.\",\"evidence\":\"p=none\",\"docUrl\":\"https://support.google.com/a/answer/81126\"},"
                + "{\"code\":\"dmarc.valid\",\"severity\":\"info\",\"message\":\"The DMARC record is valid.\",\"evidence\":\"v=DMARC1; p=none; rua=mailto:dmarc@example.com\",\"docUrl\":\"https://www.rfc-editor.org/rfc/rfc7489\"}"
                + "]}",
                report.ToJson());
        }

        /// <summary>Proves a p tag with an unknown value is an error rather than being read as a pass.</summary>
        [Fact]
        public async Task Check_UnknownPolicy_ReportsInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=drop; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.policy.invalid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a partial percentage is reported, because most receivers then only apply the policy to some mail.</summary>
        [Fact]
        public async Task Check_PartialPercent_ReportsWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; pct=50; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.pct.partial", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a record without rua is reported, because no aggregate report then reaches the domain.</summary>
        [Fact]
        public async Task Check_NoRua_ReportsWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.rua.missing", System.StringComparison.Ordinal));
        }

        /// <summary>Proves an rua value that is not a mailto URI is an error and names the bad value.</summary>
        [Fact]
        public async Task Check_BadRua_ReportsInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; rua=https://example.com/dmarc"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "dmarc.rua.invalid", System.StringComparison.Ordinal));
            Assert.Equal("https://example.com/dmarc", finding.Evidence);
        }

        /// <summary>Proves an alignment tag other than r or s is an error.</summary>
        [Fact]
        public async Task Check_BadAlignment_ReportsInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; adkim=x; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.alignment.invalid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a subdomain policy with an unknown value is an error.</summary>
        [Fact]
        public async Task Check_BadSubdomainPolicy_ReportsInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", TestFixtures.Txt("v=DMARC1; p=reject; sp=drop; rua=mailto:dmarc@example.com"));

            DeliverabilityReport report = await DmarcCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dmarc.subdomain.policy.invalid", System.StringComparison.Ordinal));
        }
    }
}
