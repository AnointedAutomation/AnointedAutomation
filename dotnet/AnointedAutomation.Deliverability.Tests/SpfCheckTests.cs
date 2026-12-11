// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #838: the SPF check reads the record, its mechanisms and its DNS lookup limits.</summary>
    public class SpfCheckTests
    {
        /// <summary>Proves a domain with no SPF record fails with the stable missing code.</summary>
        [Fact]
        public async Task Check_MissingRecord_ReportsMissing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.Equal("spf.record.missing", Assert.Single(report.Findings).Code);
            Assert.False(report.Passed);
        }

        /// <summary>Proves a valid record with an include is accepted and reports the info finding.</summary>
        [Fact]
        public async Task Check_ValidRecordWithInclude_IsValid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 include:_spf.example.net -all"));
            resolver.Set("TXT", "_spf.example.net", TestFixtures.Txt("v=spf1 ip4:192.0.2.10 -all"));

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "spf.valid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves two SPF records are rejected, because RFC 7208 gives a permerror for more than one.</summary>
        [Fact]
        public async Task Check_TwoRecords_ReportsMultiple()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 -all", "v=spf1 ~all"));

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.Equal("spf.record.multiple", Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves a record without all or redirect is reported, because it silences no sender.</summary>
        [Fact]
        public async Task Check_NoAll_ReportsWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 ip4:192.0.2.10"));

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.True(report.Passed);
            DeliverabilityFinding finding = Assert.Single(report.Findings, item => string.Equals(item.Code, "spf.all.missing", System.StringComparison.Ordinal));
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
        }

        /// <summary>Proves an include with no SPF record is reported where it is named.</summary>
        [Fact]
        public async Task Check_IncludeWithoutRecord_ReportsMissingInclude()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 include:missing.example.net -all"));

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "spf.include.missing", System.StringComparison.Ordinal));
            Assert.Equal("missing.example.net", report.Findings[0].Evidence);
        }

        /// <summary>Proves more than 10 DNS lookups is an error, the limit RFC 7208 section 4.6.4 sets.</summary>
        [Fact]
        public async Task Check_ElevenLookups_ReportsLimit()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt(
                "v=spf1 include:a.example.net include:b.example.net include:c.example.net include:d.example.net "
                + "include:e.example.net include:f.example.net include:g.example.net include:h.example.net "
                + "include:i.example.net include:j.example.net include:k.example.net -all"));
            for (int i = 0; i < 11; i++)
            {
                string letter = ((char)('a' + i)).ToString();
                resolver.Set("TXT", letter + ".example.net", TestFixtures.Txt("v=spf1 ip4:192.0.2.10 -all"));
            }

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "spf.lookup.limit", System.StringComparison.Ordinal));
        }

        /// <summary>Proves an unknown mechanism is an error and names the token that is wrong.</summary>
        [Fact]
        public async Task Check_UnknownMechanism_ReportsToken()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", TestFixtures.Txt("v=spf1 nope:example.net -all"));

            DeliverabilityReport report = await SpfCheck.CheckAsync("example.com", resolver);

            DeliverabilityFinding finding = Assert.Single(report.Findings);
            Assert.Equal("spf.mechanism.invalid", finding.Code);
            Assert.Equal("nope:example.net", finding.Evidence);
        }
    }
}
