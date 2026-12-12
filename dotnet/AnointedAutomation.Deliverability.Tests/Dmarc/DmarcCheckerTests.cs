// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests.Dmarc
{
    /// <summary>
    /// Covers #840: the DMARC record at <c>_dmarc.&lt;domain&gt;</c>, the fall back to the organizational domain, the tag
    /// checks of RFC 7489 section 6.3, the external reporting authorization of section 7.1 and the effective policy the
    /// readiness score reads. Every test answers from <see cref="FakeDnsResolver"/>, so none of them touches DNS.
    /// </summary>
    public class DmarcCheckerTests
    {
        /// <summary>
        /// Proves a complete <c>p=reject</c> record with an internal <c>rua</c> is accepted with no finding at all and
        /// reports reject as the effective policy.
        /// </summary>
        [Fact]
        public async Task ValidReject_NoErrors()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Reject, result.EffectivePolicy);
            Assert.Equal(DmarcRecordSource.Domain, result.Source);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves a domain with no DMARC record at all is a <c>dmarc.missing</c> error and an undetermined usable policy,
        /// not an exception.
        /// </summary>
        [Fact]
        public async Task Missing_Error()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Missing, result.EffectivePolicy);
            Assert.Equal(DmarcRecordSource.None, result.Source);
            DeliverabilityFinding finding = Single(result, "dmarc.missing");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
        }

        /// <summary>
        /// Proves two DMARC records at one name are a <c>dmarc.multiple-records</c> error, because RFC 7489 allows one.
        /// </summary>
        [Fact]
        public async Task Duplicate_MultipleRecordsError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject", "v=DMARC1; p=none"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Missing, result.EffectivePolicy);
            Assert.Equal(DmarcRecordSource.None, result.Source);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.multiple-records").Severity);
        }

        /// <summary>
        /// Proves <c>p=none</c> is reported as the monitoring policy with an info finding that names the Gmail and Yahoo
        /// minimum, not as an error.
        /// </summary>
        [Fact]
        public async Task PNone_InfoAndNoneMonitor()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=none; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.NoneMonitor, result.EffectivePolicy);
            Assert.Equal(DeliverabilitySeverity.Info, Single(result, "dmarc.policy-none").Severity);
            Assert.Equal(0, Count(result, DeliverabilitySeverity.Error));
        }

        /// <summary>
        /// Proves <c>pct</c> below 100 keeps the value on the result and raises the <c>dmarc.pct-partial</c> warning.
        /// </summary>
        [Fact]
        public async Task Pct50_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=quarantine; pct=50; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Quarantine, result.EffectivePolicy);
            Assert.Equal(50, result.Pct);
            Assert.Equal(DeliverabilitySeverity.Warning, Single(result, "dmarc.pct-partial").Severity);
        }

        /// <summary>
        /// Proves a record whose version tag is not first raises the <c>dmarc.syntax</c> error of the issue, and that the
        /// discarded record still gives no policy: receivers ignore it, so the domain is also reported as missing one
        /// (RFC 7489 section 6.6.3).
        /// </summary>
        [Fact]
        public async Task BadTag_VNotFirst_SyntaxError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("p=reject; v=DMARC1"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Missing, result.EffectivePolicy);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.syntax").Severity);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.missing").Severity);
        }

        /// <summary>
        /// Proves a part that is not <c>tag=value</c> is a <c>dmarc.syntax</c> error, as the RFC 7489 section 6.3 grammar
        /// requires, while the tags around it are still read.
        /// </summary>
        [Fact]
        public async Task BadPart_SyntaxError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; not-a-tag; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Reject, result.EffectivePolicy);
            DeliverabilityFinding finding = Single(result, "dmarc.syntax");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("not-a-tag", finding.Evidence);
        }

        /// <summary>
        /// Proves a record that does begin with the version tag but puts <c>p</c> later is the <c>dmarc.syntax</c> error of
        /// the RFC 7489 section 6.3 grammar, so a real DMARC record with a broken order is still reported as broken.
        /// </summary>
        [Fact]
        public async Task PNotSecond_SyntaxError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; sp=none; p=reject"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Missing, result.EffectivePolicy);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.syntax").Severity);
        }

        /// <summary>
        /// Proves a subdomain whose name holds only a record that does not begin with <c>v=DMARC1</c> still falls back to
        /// the organizational record, because the discarded record neither blocks the fallback nor counts as a record.
        /// </summary>
        [Fact]
        public async Task Subdomain_BadVersionRecord_FallsBackToOrganizational()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.mail.example.com", Txt("p=reject; v=DMARC1"));
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("mail.example.com", "example.com", resolver);

            Assert.Equal(DmarcRecordSource.Organizational, result.Source);
            Assert.Equal(DmarcPolicy.Quarantine, result.EffectivePolicy);
            Assert.Null(Finding(result, "dmarc.multiple-records"));
            Assert.Null(Finding(result, "dmarc.missing"));
        }

        /// <summary>
        /// Proves a stray record that carries the version tag outside the first position is not a second DMARC record, so
        /// it does not raise a false <c>dmarc.multiple-records</c> next to a valid record.
        /// </summary>
        [Fact]
        public async Task StrayVersionTagRecord_IsNotASecondRecord()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("p=reject; v=DMARC1", "v=DMARC1; p=reject; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcRecordSource.Domain, result.Source);
            Assert.Equal(DmarcPolicy.Reject, result.EffectivePolicy);
            Assert.Null(Finding(result, "dmarc.multiple-records"));
        }

        /// <summary>
        /// Proves an <c>adkim</c> value that is neither r nor s is a <c>dmarc.alignment-invalid</c> error and leaves the
        /// reported alignment unset.
        /// </summary>
        [Fact]
        public async Task AdkimX_AlignmentInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; adkim=x; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Null(result.Adkim);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.alignment-invalid").Severity);
        }

        /// <summary>
        /// Proves an external <c>mailto</c> destination that publishes the authorization record at
        /// <c>&lt;domain&gt;._report._dmarc.&lt;target&gt;</c> raises no finding (RFC 7489 section 7.1).
        /// </summary>
        [Fact]
        public async Task ExternalRua_WithAuthorization_NoFinding()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; rua=mailto:d@reports.example.net"));
            resolver.Set("TXT", "example.com._report._dmarc.reports.example.net", Txt("v=DMARC1"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Null(Finding(result, "dmarc.report-uri-unauthorized"));
            Assert.Equal(0, Count(result, DeliverabilitySeverity.Error));
        }

        /// <summary>
        /// Proves an external <c>mailto</c> destination with no authorization record is the
        /// <c>dmarc.report-uri-unauthorized</c> warning, so a missing authorization is visible without being an error.
        /// </summary>
        [Fact]
        public async Task ExternalRua_WithoutAuthorization_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; rua=mailto:d@reports.example.net"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Single(result, "dmarc.report-uri-unauthorized").Severity);
        }

        /// <summary>
        /// Proves a subdomain with no record of its own uses the organizational record, reports its source as
        /// Organizational and applies <c>sp</c> rather than <c>p</c> to the subdomain (RFC 7489 section 6.6.3).
        /// </summary>
        [Fact]
        public async Task Subdomain_UsesOrganizationalRecord_SpApplied()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("mail.example.com", "example.com", resolver);

            Assert.Equal(DmarcRecordSource.Organizational, result.Source);
            Assert.Equal(DmarcPolicy.Quarantine, result.EffectivePolicy);
            Assert.Equal(DmarcPolicy.Reject, PolicyOf(result.Record));
        }

        /// <summary>
        /// Proves an organizational domain that is not the domain or one of its dot-suffixes is rejected as an argument
        /// error before any DNS read happens.
        /// </summary>
        [Fact]
        public async Task OrganizationalNotSuffix_Throws()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();

            await Assert.ThrowsAsync<ArgumentException>(() => DmarcChecker.CheckAsync("mail.example.com", "example.net", resolver));
            Assert.Equal(0, resolver.QueryCount("TXT", "_dmarc.mail.example.com"));
        }

        /// <summary>
        /// Proves an external <c>mailto</c> destination inherited from the organizational record is authorized at the
        /// publishing domain, not at the subdomain, so an inherited record is not falsely reported as unauthorized
        /// (RFC 7489 section 7.1).
        /// </summary>
        [Fact]
        public async Task InheritedExternalRua_UsesPublishingDomain()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@reports.example.net"));
            resolver.Set("TXT", "example.com._report._dmarc.reports.example.net", Txt("v=DMARC1"));

            DmarcResult result = await DmarcChecker.CheckAsync("mail.example.com", "example.com", resolver);

            Assert.Null(Finding(result, "dmarc.report-uri-unauthorized"));
            Assert.Equal(1, resolver.QueryCount("TXT", "example.com._report._dmarc.reports.example.net"));
            Assert.Equal(0, resolver.QueryCount("TXT", "mail.example.com._report._dmarc.reports.example.net"));
        }

        /// <summary>
        /// Proves an unusable record reports no <c>dmarc.subdomain-weaker</c> comparison, because a record that names no
        /// usable policy has no strength to compare.
        /// </summary>
        [Fact]
        public async Task UnusableRecord_NoSubdomainWeaker()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; sp=none; p=reject"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Null(Finding(result, "dmarc.subdomain-weaker"));
        }

        /// <summary>
        /// Proves the findings of two runs over the same answers are identical in code, severity and evidence, so the
        /// output of an audit is stable.
        /// </summary>
        [Fact]
        public async Task SameInput_IdenticalFindingsTwice()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=none; pct=50; adkim=x; rua=mailto:d@reports.example.net"));

            DmarcResult first = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);
            DmarcResult second = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(first.Findings.Count, second.Findings.Count);
            for (int i = 0; i < first.Findings.Count; i++)
            {
                Assert.Equal(first.Findings[i].Code, second.Findings[i].Code);
                Assert.Equal(first.Findings[i].Severity, second.Findings[i].Severity);
                Assert.Equal(first.Findings[i].Evidence, second.Findings[i].Evidence);
            }
        }

        /// <summary>
        /// Proves a DNS timeout is the <c>dmarc.dns-error</c> warning with an undetermined policy, never an exception.
        /// </summary>
        [Fact]
        public async Task Timeout_DnsErrorAndNoPolicy()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", new DnsResult(DnsStatus.Timeout, Array.Empty<string>()));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.None, result.EffectivePolicy);
            Assert.Equal(DeliverabilitySeverity.Warning, Single(result, "dmarc.dns-error").Severity);
        }

        /// <summary>
        /// Proves a report URI whose scheme is neither mailto nor https is a <c>dmarc.report-uri-scheme</c> error.
        /// </summary>
        [Fact]
        public async Task RuafScheme_Error()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; rua=ftp://reports.example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.report-uri-scheme").Severity);
        }

        /// <summary>
        /// Proves a <c>pct</c> value outside 0 to 100 is a <c>dmarc.syntax</c> error and leaves the percentage unset.
        /// </summary>
        [Fact]
        public async Task PctAbove100_SyntaxError()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; pct=101; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Null(result.Pct);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.syntax").Severity);
        }

        /// <summary>
        /// Proves a record with no <c>p</c> tag is a <c>dmarc.policy-invalid</c> error, because the policy tag is
        /// required.
        /// </summary>
        [Fact]
        public async Task MissingPolicy_PolicyInvalid()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DmarcPolicy.Missing, result.EffectivePolicy);
            Assert.Equal(DeliverabilitySeverity.Error, Single(result, "dmarc.policy-invalid").Severity);
        }

        /// <summary>
        /// Proves a record with no <c>rua</c> tag is the <c>dmarc.no-rua</c> warning, because the domain owner then
        /// receives no aggregate reports.
        /// </summary>
        [Fact]
        public async Task NoRua_Warning()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Warning, Single(result, "dmarc.no-rua").Severity);
        }

        /// <summary>
        /// Proves an <c>sp</c> weaker than <c>p</c> is the <c>dmarc.subdomain-weaker</c> info finding, so a weaker
        /// subdomain policy is visible to the report reader.
        /// </summary>
        [Fact]
        public async Task SubdomainPolicyWeaker_Info()
        {
            FakeDnsResolver resolver = new FakeDnsResolver();
            resolver.Set("TXT", "_dmarc.example.com", Txt("v=DMARC1; p=reject; sp=none; rua=mailto:d@example.com"));

            DmarcResult result = await DmarcChecker.CheckAsync("example.com", "example.com", resolver);

            Assert.Equal(DeliverabilitySeverity.Info, Single(result, "dmarc.subdomain-weaker").Severity);
            Assert.Equal(0, Count(result, DeliverabilitySeverity.Error));
        }

        private static DnsResult Txt(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, records);
        }

        private static DeliverabilityFinding? Finding(DmarcResult result, string code)
        {
            for (int i = 0; i < result.Findings.Count; i++)
            {
                if (string.Equals(result.Findings[i].Code, code, StringComparison.Ordinal))
                {
                    return result.Findings[i];
                }
            }
            return null;
        }

        private static DeliverabilityFinding Single(DmarcResult result, string code)
        {
            DeliverabilityFinding? found = Finding(result, code);
            Assert.NotNull(found);
            return found;
        }

        private static int Count(DmarcResult result, DeliverabilitySeverity severity)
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

        private static DmarcPolicy PolicyOf(string? record)
        {
            if (record == null)
            {
                return DmarcPolicy.None;
            }
            if (record.Contains("p=reject", StringComparison.Ordinal))
            {
                return DmarcPolicy.Reject;
            }
            if (record.Contains("p=quarantine", StringComparison.Ordinal))
            {
                return DmarcPolicy.Quarantine;
            }
            if (record.Contains("p=none", StringComparison.Ordinal))
            {
                return DmarcPolicy.NoneMonitor;
            }
            return DmarcPolicy.None;
        }
    }
}
