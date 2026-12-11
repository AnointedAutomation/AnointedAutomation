// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #841: the unsubscribe headers carry an https URI, the one-click post value and a DKIM signature.</summary>
    public class ListUnsubscribeCheckTests
    {
        /// <summary>Proves a complete, signed set of headers is accepted and reports the info finding.</summary>
        [Fact]
        public void Check_ValidHeaders_IsValid()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(
                "<https://example.com/unsubscribe?id=1>",
                "List-Unsubscribe=One-Click",
                "v=1; a=rsa-sha256; d=example.com; s=selector1; h=from:to:list-unsubscribe:list-unsubscribe-post;"));

            Assert.True(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "unsub.valid", System.StringComparison.Ordinal));
        }

        /// <summary>Proves a message without List-Unsubscribe fails with the stable missing code.</summary>
        [Fact]
        public void Check_NoHeader_ReportsMissing()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(null, null, null));

            Assert.Equal("unsub.header.missing", Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves a mailto-only header is reported, because RFC 8058 one-click needs an https URI.</summary>
        [Fact]
        public void Check_MailtoOnly_ReportsHttpsMissing()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(
                "<mailto:unsubscribe@example.com>",
                "List-Unsubscribe=One-Click",
                "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;"));

            Assert.Equal("unsub.https.missing", Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves a missing List-Unsubscribe-Post header is an error, the RFC 8058 one-click signal.</summary>
        [Fact]
        public void Check_NoPostHeader_ReportsOneClickMissing()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(
                "<https://example.com/unsubscribe>",
                null,
                "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;"));

            Assert.Equal("unsub.one-click.missing", Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves a Post header with the wrong value is an error that names the value.</summary>
        [Fact]
        public void Check_WrongPostValue_ReportsInvalid()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(
                "<https://example.com/unsubscribe>",
                "List-Unsubscribe=Two-Click",
                "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;"));

            DeliverabilityFinding finding = Assert.Single(report.Findings);
            Assert.Equal("unsub.one-click.invalid", finding.Code);
            Assert.Equal("List-Unsubscribe=Two-Click", finding.Evidence);
        }

        /// <summary>Proves a DKIM signature that does not cover both headers is reported, as RFC 8058 requires.</summary>
        [Fact]
        public void Check_SignatureWithoutBothHeaders_ReportsDkim()
        {
            DeliverabilityReport report = ListUnsubscribeCheck.Check(Headers(
                "<https://example.com/unsubscribe>",
                "List-Unsubscribe=One-Click",
                "v=1; h=from:to:subject;"));

            Assert.Equal("unsub.dkim.missing", Assert.Single(report.Findings).Code);
        }

        private static IReadOnlyDictionary<string, string> Headers(string? listUnsubscribe, string? post, string? signature)
        {
            Dictionary<string, string> headers = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            if (listUnsubscribe != null)
            {
                headers["List-Unsubscribe"] = listUnsubscribe;
            }
            if (post != null)
            {
                headers["List-Unsubscribe-Post"] = post;
            }
            if (signature != null)
            {
                headers["DKIM-Signature"] = signature;
            }
            return headers;
        }
    }
}
