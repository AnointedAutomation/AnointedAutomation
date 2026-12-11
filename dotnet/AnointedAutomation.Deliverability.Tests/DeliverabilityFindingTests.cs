// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #836: the typed finding every check reports through.</summary>
    public class DeliverabilityFindingTests
    {
        /// <summary>Proves a finding keeps the code, severity, message, evidence and docUrl it was created with.</summary>
        [Fact]
        public void Constructor_Valid_KeepsFields()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                "no TXT record at example.com",
                "https://www.rfc-editor.org/rfc/rfc7208#section-3.4");

            Assert.Equal("spf.record.missing", finding.Code);
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("The domain has no SPF record.", finding.Message);
            Assert.Equal("no TXT record at example.com", finding.Evidence);
            Assert.Equal("https://www.rfc-editor.org/rfc/rfc7208#section-3.4", finding.DocUrl);
        }

        /// <summary>Proves an empty code is rejected, so a finding always carries a stable identifier.</summary>
        [Fact]
        public void Constructor_BlankCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DeliverabilityFinding(
                " ",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                "no TXT record at example.com",
                "https://www.rfc-editor.org/rfc/rfc7208#section-3.4"));
        }

        /// <summary>Proves the undetermined severity is rejected, so a check never reports nothing.</summary>
        [Fact]
        public void Constructor_SeverityNone_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.None,
                "The domain has no SPF record.",
                "no TXT record at example.com",
                "https://www.rfc-editor.org/rfc/rfc7208#section-3.4"));
        }

        /// <summary>Proves the evidence is required, so a finding always shows the record or header it is about.</summary>
        [Fact]
        public void Constructor_BlankEvidence_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                " ",
                "https://www.rfc-editor.org/rfc/rfc7208#section-3.4"));
        }

        /// <summary>Proves the documentation URL is required, so every finding can be explained from a source.</summary>
        [Fact]
        public void Constructor_BlankDocUrl_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                "no TXT record at example.com",
                string.Empty));
        }

        /// <summary>Proves a finding renders its severity, code, message, evidence and source for a person.</summary>
        [Fact]
        public void ToString_RendersEvidenceAndDocUrl()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "dmarc.policy.none",
                DeliverabilitySeverity.Warning,
                "The DMARC policy does not ask receivers to reject or quarantine.",
                "v=DMARC1; p=none",
                "https://www.rfc-editor.org/rfc/rfc7489#section-6.3");

            Assert.Equal(
                "[Warning] dmarc.policy.none: The DMARC policy does not ask receivers to reject or quarantine."
                + " (v=DMARC1; p=none) https://www.rfc-editor.org/rfc/rfc7489#section-6.3",
                finding.ToString());
        }
    }
}
