// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #839: the DKIM check reads a selector record, its key state and its key length.</summary>
    public class DkimCheckTests
    {
        /// <summary>Proves a valid 2048-bit selector is accepted and reports the info finding.</summary>
        [Fact]
        public async Task Check_ValidSelector_IsValid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt(TestFixtures.DkimRecord(TestFixtures.Key2048)));

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dkim.valid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a missing selector record is an error that names the name that was queried.</summary>
        [Fact]
        public async Task Check_MissingSelector_ReportsMissing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            DeliverabilityFinding finding = Assert.Single(report.Findings);
            Assert.Equal("dkim.record.missing", finding.Code);
            Assert.Equal("selector1._domainkey.example.com", finding.Evidence);
        }

        /// <summary>Proves an empty p tag is reported as a revoked key, per RFC 6376 section 3.6.1.</summary>
        [Fact]
        public async Task Check_EmptyKey_ReportsRevoked()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt("v=DKIM1; k=rsa; p="));

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            Assert.Equal("dkim.key.revoked", Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves a 768-bit RSA key is an error, because Yahoo and Gmail require at least 1024 bits.</summary>
        [Fact]
        public async Task Check_ShortKey_ReportsTooShort()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt(TestFixtures.DkimRecord(TestFixtures.Key768)));

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            DeliverabilityFinding finding = Assert.Single(report.Findings);
            Assert.Equal("dkim.key.too-short", finding.Code);
            Assert.Equal("768 bits", finding.Evidence);
        }

        /// <summary>Proves a 1024-bit key gets the length warning but no error, which the sender guidelines allow.</summary>
        [Fact]
        public async Task Check_1024BitKey_WarnsButPasses()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt(TestFixtures.DkimRecord(TestFixtures.Key1024)));

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dkim.key.short", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a key marked t=y is reported, because a testing key is not trusted by receivers.</summary>
        [Fact]
        public async Task Check_TestingKey_ReportsTesting()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "selector1._domainkey.example.com", TestFixtures.Txt("v=DKIM1; t=y; k=rsa; p=" + TestFixtures.Key2048));

            DeliverabilityReport report = await DkimCheck.CheckAsync("example.com", Selectors("selector1"), resolver);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "dkim.key.testing", System.StringComparison.Ordinal));
        }

        /// <summary>Proves the check refuses to run without a selector, instead of guessing a default name.</summary>
        [Fact]
        public async Task Check_NoSelectors_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            await Assert.ThrowsAsync<System.ArgumentException>(
                () => DkimCheck.CheckAsync("example.com", new List<string>(), resolver));
        }

        private static IReadOnlyList<string> Selectors(params string[] selectors)
        {
            return new List<string>(selectors);
        }
    }
}
