// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #836: the typed finding every check reports through.</summary>
    public class DeliverabilityFindingTests
    {
        /// <summary>Proves a finding keeps the code, severity, message and subject it was created with.</summary>
        [Fact]
        public void Finding_Valid_KeepsFields()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                "example.com");

            Assert.Equal("spf.record.missing", finding.Code);
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("The domain has no SPF record.", finding.Message);
            Assert.Equal("example.com", finding.Subject);
        }

        /// <summary>Proves a finding with no subject is allowed, because a check may concern the whole message.</summary>
        [Fact]
        public void Finding_WithoutSubject_AllowsNull()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "headers.unsubscribe.missing",
                DeliverabilitySeverity.Warning,
                "The message has no List-Unsubscribe header.");

            Assert.Null(finding.Subject);
        }

        /// <summary>Proves an empty code is rejected with the exact message consumers match on.</summary>
        [Fact]
        public void Finding_EmptyCode_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DeliverabilityFinding(" ", DeliverabilitySeverity.Info, "A message."));

            Assert.Equal("A finding needs a code. (Parameter 'code')", error.Message);
        }

        /// <summary>Proves the undetermined severity is rejected, so a check never reports nothing.</summary>
        [Fact]
        public void Finding_NoneSeverity_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DeliverabilityFinding("spf.record.missing", DeliverabilitySeverity.None, "A message."));

            Assert.Equal("A finding needs a severity. (Parameter 'severity')", error.Message);
        }

        /// <summary>Proves an empty message is rejected, so every finding can be shown to a non-expert.</summary>
        [Fact]
        public void Finding_EmptyMessage_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new DeliverabilityFinding("spf.record.missing", DeliverabilitySeverity.Error, string.Empty));

            Assert.Equal("A finding needs a message. (Parameter 'message')", error.Message);
        }

        /// <summary>Proves a finding without a subject renders without a trailing empty parentheses pair.</summary>
        [Fact]
        public void Finding_ToString_WithoutSubject()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "dmarc.record.missing",
                DeliverabilitySeverity.Warning,
                "The domain has no DMARC record.");

            Assert.Equal("[Warning] dmarc.record.missing: The domain has no DMARC record.", finding.ToString());
        }

        /// <summary>Proves a finding with a subject renders it after the message, for staff or CI output.</summary>
        [Fact]
        public void Finding_ToString_WithSubject()
        {
            DeliverabilityFinding finding = new DeliverabilityFinding(
                "dkim.key.revoked",
                DeliverabilitySeverity.Error,
                "The selector key is revoked.",
                "selector1._domainkey.example.com");

            Assert.Equal(
                "[Error] dkim.key.revoked: The selector key is revoked. (selector1._domainkey.example.com)",
                finding.ToString());
        }
    }
}
