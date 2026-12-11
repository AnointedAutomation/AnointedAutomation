// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Spf;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #838: the SPF check per RFC 7208, answered by the fake resolver so no test touches the network.</summary>
    public class SpfCheckerTests
    {
        /// <summary>
        /// Proves a valid record with one include and a hard fail reports no error, counts the include as one lookup and
        /// flattens the include to the range it authorizes.
        /// </summary>
        [Fact]
        public async Task Valid_IncludeAndHardFail_NoErrors()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:_spf.example.net -all"));
            resolver.Set("TXT", "_spf.example.net", Txt("v=spf1 ip4:192.0.2.0/24 -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
            Assert.Equal(1, result.LookupCount);
            Assert.Equal(new string[] { "192.0.2.0/24" }, result.AuthorizedRanges);
        }

        /// <summary>Proves two SPF records at one name are a permanent error, not a guess at which one wins.</summary>
        [Fact]
        public async Task TwoRecords_MultipleRecordsError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 -all", "v=spf1 include:_spf.example.net -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Null(result.Record);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.multiple-records").Severity);
        }

        /// <summary>Proves a domain with no SPF record is reported as missing, with no record to show.</summary>
        [Fact]
        public async Task NoRecord_MissingError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("hello world"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Null(result.Record);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.missing").Severity);
        }

        /// <summary>
        /// Proves eleven nested includes reach the real total of eleven lookups and trip the limit, instead of the walk
        /// stopping at the tenth.
        /// </summary>
        [Fact]
        public async Task ElevenNestedIncludes_TooManyLookups_Count11()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:i1.example.net -all"));
            for (int i = 1; i <= 10; i++)
            {
                resolver.Set("TXT", "i" + i + ".example.net", Txt("v=spf1 include:i" + (i + 1) + ".example.net -all"));
            }
            resolver.Set("TXT", "i11.example.net", Txt("v=spf1 -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(11, result.LookupCount);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.too-many-lookups").Severity);
        }

        /// <summary>Proves an include that leads back to a domain already on the path is reported as a loop.</summary>
        [Fact]
        public async Task IncludeLoop_Reported()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:b.example.net -all"));
            resolver.Set("TXT", "b.example.net", Txt("v=spf1 include:example.com -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.include-loop").Severity);
            Assert.Equal(2, result.LookupCount);
        }

        /// <summary>Proves three addresses that do not exist are three void lookups, over the limit of two.</summary>
        [Fact]
        public async Task ThreeVoidLookups_Reported()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 a:nx1.example.com a:nx2.example.com a:nx3.example.com -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(3, result.VoidLookupCount);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.too-many-void-lookups").Severity);
        }

        /// <summary>Proves a bare or plus all is an error, because it authorizes every sender.</summary>
        [Fact]
        public async Task PlusAll_AllPassError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 +all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.all-pass").Severity);
        }

        /// <summary>Proves a neutral all is a warning, because it gives receivers no verdict.</summary>
        [Fact]
        public async Task QuestionAll_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 ?all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "spf.all-neutral").Severity);
        }

        /// <summary>Proves a soft fail is information, not a problem.</summary>
        [Fact]
        public async Task TildeAll_Info()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 ~all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "spf.all-softfail").Severity);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
        }

        /// <summary>Proves a record with no all and no redirect warns, because receivers get no default verdict.</summary>
        [Fact]
        public async Task NoAllNoRedirect_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 ip4:192.0.2.1"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "spf.no-all").Severity);
        }

        /// <summary>Proves ptr warns and still counts as one lookup, without a PTR query the check cannot make.</summary>
        [Fact]
        public async Task Ptr_WarningAndCountsOne()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 ptr -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "spf.ptr-used").Severity);
            Assert.Equal(1, result.LookupCount);
        }

        /// <summary>Proves an unknown mechanism is a syntax error whose evidence is the token itself.</summary>
        [Fact]
        public async Task BadToken_SyntaxErrorWithEvidence()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 foo:bar -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            DeliverabilityFinding finding = Required(result, "spf.syntax");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("foo:bar", finding.Evidence);
        }

        /// <summary>Proves the terms RFC 7208 exempt from the limit, ip4, ip6, all and exp, add nothing to the count.</summary>
        [Fact]
        public async Task Ip4Ip6AllExp_DoNotCount()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 ip4:192.0.2.0/24 ip6:2001:db8::/32 all exp=explain.example.net"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(0, result.LookupCount);
        }

        /// <summary>Proves a redirect next to an all term is reported as ignored and never followed.</summary>
        [Fact]
        public async Task RedirectWithAll_Ignored()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 -all redirect=_spf.example.net"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "spf.redirect-ignored").Severity);
            Assert.Equal(0, result.LookupCount);
            Assert.Equal(0, resolver.QueryCount("TXT", "_spf.example.net"));
        }

        /// <summary>
        /// Proves the policy verdict comes from the redirect target, because a redirect replaces the root's record
        /// (RFC 7208 section 6.1): a target ending in +all is an error even though the root has no all term.
        /// </summary>
        [Fact]
        public async Task RedirectToPlusAll_AllPassError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 redirect=_spf.example.net"));
            resolver.Set("TXT", "_spf.example.net", Txt("v=spf1 +all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.all-pass").Severity);
            Assert.Equal(1, result.LookupCount);
        }

        /// <summary>
        /// Proves the no-all warning follows a redirect too, so a target that names no default verdict is reported.
        /// </summary>
        [Fact]
        public async Task RedirectWithoutAll_NoAllWarning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 redirect=_spf.example.net"));
            resolver.Set("TXT", "_spf.example.net", Txt("v=spf1 ip4:192.0.2.1"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "spf.no-all").Severity);
        }

        /// <summary>
        /// Proves the policy flag stops at an include: a redirect inside an include target must not be read as the
        /// root's verdict (RFC 7208 section 5.2), so its missing all term is not a warning and a +all there is not an
        /// error.
        /// </summary>
        [Fact]
        public async Task IncludeThenRedirect_NoPolicyFinding()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:_spf.vendor.net -all"));
            resolver.Set("TXT", "_spf.vendor.net", Txt("v=spf1 redirect=_spf2.vendor.net"));
            resolver.Set("TXT", "_spf2.vendor.net", Txt("v=spf1 ip4:192.0.2.1"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.DoesNotContain(result.Findings, finding => string.Equals(finding.Code, "spf.no-all", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Findings, finding => string.Equals(finding.Code, "spf.all-pass", StringComparison.Ordinal));
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
            Assert.Equal(2, result.LookupCount);
        }

        /// <summary>Proves a macro is counted as a lookup but never expanded and never queried.</summary>
        [Fact]
        public async Task Macro_NotEvaluatedInfo()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:%{d}._spf.example.net -all"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "spf.macros-not-evaluated").Severity);
            Assert.Equal(1, result.LookupCount);
            Assert.Equal(0, resolver.QueryCount("TXT", "%{d}._spf.example.net"));
        }

        /// <summary>Proves an include whose TXT record is not SPF is a permanent error for the domain.</summary>
        [Fact]
        public async Task IncludeTargetNoRecord_IncludeMissing()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 include:_spf.example.net -all"));
            resolver.Set("TXT", "_spf.example.net", Txt("hello"));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.include-missing").Severity);
        }

        /// <summary>Proves a TIMEOUT answer is a warning naming the name and the status, not an exception.</summary>
        [Fact]
        public async Task DnsTimeout_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", new DnsResult(DnsStatus.Timeout, Array.Empty<string>()));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Null(result.Record);
            DeliverabilityFinding finding = Required(result, "spf.dns-error");
            Assert.Equal(DeliverabilitySeverity.Warning, finding.Severity);
            Assert.Contains("Timeout", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an mx term with more than ten hosts is an error, the RFC 7208 per-mechanism limit.</summary>
        [Fact]
        public async Task MxOverTenHosts_TooManyMxHosts()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt("v=spf1 mx -all"));
            string[] hosts = new string[11];
            for (int i = 0; i < hosts.Length; i++)
            {
                hosts[i] = "10 mail" + (i + 1) + ".example.net";
            }
            resolver.Set("MX", "example.com", new DnsResult(DnsStatus.Ok, hosts));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "spf.too-many-mx-hosts").Severity);
            Assert.Equal(1, result.LookupCount);
        }

        /// <summary>Proves a record over 450 bytes is reported as information about the UDP answer size.</summary>
        [Fact]
        public async Task RecordOver450Bytes_Info()
        {
            StringBuilder builder = new StringBuilder("v=spf1");
            for (int i = 1; i <= 30; i++)
            {
                builder.Append(" ip4:192.0.2.").Append(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            builder.Append(" -all");

            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt(builder.ToString()));

            SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "spf.record-large").Severity);
        }

        /// <summary>
        /// Proves two runs over the same answers produce the same findings, the same counts and the same JSON, so a
        /// report can be diffed between runs.
        /// </summary>
        [Fact]
        public async Task SameInput_IdenticalJsonTwice()
        {
            SpfResult first = await SpfChecker.CheckAsync("example.com", SampleResolver());
            SpfResult second = await SpfChecker.CheckAsync("example.com", SampleResolver());

            Assert.Equal(JsonOf(first), JsonOf(second));
            Assert.Equal(first.LookupPath, second.LookupPath);
            Assert.Equal(first.LookupCount, second.LookupCount);
            Assert.Equal(first.AuthorizedRanges, second.AuthorizedRanges);
        }

        /// <summary>Proves a blank domain is refused before any DNS read, so a typo never becomes a lookup.</summary>
        [Fact]
        public async Task BlankDomain_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            await Assert.ThrowsAsync<ArgumentException>(() => SpfChecker.CheckAsync(" ", resolver));
        }

        private static FakeDnsResolver SampleResolver()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "example.com", Txt(
                "v=spf1 include:_spf.example.net a:mail.example.com mx exists:check.example.com ip4:192.0.2.0/24 ~all"));
            resolver.Set("TXT", "_spf.example.net", Txt("v=spf1 ip6:2001:db8::/32 -all"));
            resolver.Set("A", "mail.example.com", Dns("192.0.2.10"));
            resolver.Set("AAAA", "mail.example.com", Dns("2001:db8::10"));
            resolver.Set("MX", "example.com", Dns("10 mail.example.com"));
            resolver.Set("A", "check.example.com", Dns("192.0.2.11"));
            resolver.Set("A", "mail.example.com", Dns("192.0.2.10"));
            resolver.Set("AAAA", "mail.example.com", Dns("2001:db8::10"));
            return resolver;
        }

        private static DnsResult Txt(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }

        private static DnsResult Dns(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }

        private static DeliverabilityFinding Required(SpfResult result, string code)
        {
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (string.Equals(result.Findings[i].Code, code, StringComparison.Ordinal))
                {
                    return result.Findings[i];
                }
            }
            throw new InvalidOperationException("No finding has the code " + code + ".");
        }

        private static int CountOf(SpfResult result, DeliverabilitySeverity severity)
        {
            int count = 0;
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (result.Findings[i].Severity == severity)
                {
                    count++;
                }
            }
            return count;
        }

        private static string JsonOf(SpfResult result)
        {
            DeliverabilityReport report = new DeliverabilityReport();
            report.AddRange(result.Findings);
            return report.ToJson();
        }
    }
}
