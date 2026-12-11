// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Deliverability.Unsubscribe;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #841: the List-Unsubscribe, List-Unsubscribe-Post and DKIM coverage checks per RFC 2369 and RFC 8058.
    /// Every test works on header text or a list, so no test touches the network.
    /// </summary>
    public class UnsubscribeHeaderCheckerTests
    {
        /// <summary>
        /// Proves a marketing message with an https URI, a mailto URI, the exact one-click token and a signature that
        /// covers both headers passes with no error, is one-click ready, and reports that the signature is not verified.
        /// </summary>
        [Fact]
        public void Correct_OneClickReady()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "From: sender@example.com\r\n"
                + "List-Unsubscribe: <https://example.com/unsubscribe?token=1>, <mailto:unsubscribe@example.com>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; a=rsa-sha256; d=example.com; s=sel; h=from:to:subject:list-unsubscribe:list-unsubscribe-post; bh=abc; b=def\r\n",
                MessageKind.Marketing);

            Assert.True(result.OneClickReady);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
            Assert.Equal(2, result.UnsubscribeUris.Count);
            Assert.Equal("https://example.com/unsubscribe?token=1", result.UnsubscribeUris[0]);
            Assert.Equal("mailto:unsubscribe@example.com", result.UnsubscribeUris[1]);
            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "unsub.signature-not-verified").Severity);
        }

        /// <summary>Proves a marketing message without the post header is an error and is not one-click ready.</summary>
        [Fact]
        public void MissingPost_Error()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.False(result.OneClickReady);
            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "unsub.no-post-header").Severity);
        }

        /// <summary>
        /// Proves an http only URI is an error for the missing https entry and a warning for the insecure scheme, so the
        /// sender sees both problems.
        /// </summary>
        [Fact]
        public void HttpOnly_NoHttpsErrorAndHttpWarning()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <http://example.com/unsubscribe>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "unsub.no-https").Severity);
            Assert.Equal(DeliverabilitySeverity.Warning, Required(result, "unsub.http-uri").Severity);
            Assert.False(result.OneClickReady);
        }

        /// <summary>Proves the post token is case-sensitive, so a lower-case copy is an error.</summary>
        [Fact]
        public void WrongPostValueCase_PostValueError()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
                + "List-Unsubscribe-Post: list-unsubscribe=one-click\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            DeliverabilityFinding finding = Required(result, "unsub.post-value");
            Assert.Equal(DeliverabilitySeverity.Error, finding.Severity);
            Assert.Equal("list-unsubscribe=one-click", finding.Evidence);
            Assert.False(result.OneClickReady);
        }

        /// <summary>
        /// Proves a signature whose h= tag omits both unsubscribe headers is an error for marketing mail, because a
        /// client cannot trust the unsubscribe link.
        /// </summary>
        [Fact]
        public void NotInH_NotSignedError()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h=from:to:subject; b=def\r\n",
                MessageKind.Marketing);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "unsub.not-signed").Severity);
            Assert.False(result.OneClickReady);
        }

        /// <summary>
        /// Proves an h= tag written with whitespace around the '=' (RFC 6376 section 3.2 allows it) still counts as
        /// coverage, so a correct message is not reported as unsigned.
        /// </summary>
        [Fact]
        public void SpacedTagEquals_Covered()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h = from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.True(result.OneClickReady);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "unsub.signature-not-verified").Severity);
        }

        /// <summary>Proves a folded URI is joined before parsing, so a link split over two lines is read whole.</summary>
        [Fact]
        public void FoldedHeader_Unfolded()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe/a,\r\n b>, <mailto:unsubscribe@example.com>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.Equal(2, result.UnsubscribeUris.Count);
            Assert.Equal("https://example.com/unsubscribe/a, b", result.UnsubscribeUris[0]);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
        }

        /// <summary>Proves a second https URI is information, because a mail client uses the first.</summary>
        [Fact]
        public void TwoHttps_Info()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/a>, <https://example.com/b>, <mailto:unsubscribe@example.com>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.Equal(DeliverabilitySeverity.Info, Required(result, "unsub.multiple-https").Severity);
            Assert.True(result.OneClickReady);
        }

        /// <summary>
        /// Proves header names are matched whatever their case, while the post value keeps its exact case, so a message
        /// with mixed-case names still passes.
        /// </summary>
        [Fact]
        public void MixedCaseNames_Matched()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "LIST-UNSUBSCRIBE: <https://example.com/unsubscribe>\r\n"
                + "list-unsubscribe-POST: List-Unsubscribe=One-Click\r\n"
                + "DKIM-SIGNATURE: v=1; h=From:LIST-UNSUBSCRIBE:List-Unsubscribe-Post; b=def\r\n",
                MessageKind.Marketing);

            Assert.True(result.OneClickReady);
            Assert.Equal(0, CountOf(result, DeliverabilitySeverity.Error));
        }

        /// <summary>
        /// Proves a transactional message with neither header produces no finding, because one-click unsubscribe is not
        /// required for it.
        /// </summary>
        [Fact]
        public void Transactional_NoHeaders_NoFindings()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "From: sender@example.com\r\nSubject: Your receipt\r\n\r\nBody text.\r\n",
                MessageKind.Transactional);

            Assert.Empty(result.Findings);
            Assert.False(result.OneClickReady);
        }

        /// <summary>Proves the undetermined kind is refused, so a caller must say what kind of mail it is.</summary>
        [Fact]
        public void KindNone_Throws()
        {
            Assert.Throws<ArgumentException>(() => UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>\r\n",
                MessageKind.None));
        }

        /// <summary>
        /// Proves a bare URI with no angle brackets is a syntax error, because RFC 2369 requires &lt;URI&gt; entries.
        /// </summary>
        [Fact]
        public void GarbageOutsideBrackets_SyntaxError()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: https://example.com/unsubscribe\r\n",
                MessageKind.Marketing);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "unsub.syntax").Severity);
            Assert.Empty(result.UnsubscribeUris);
        }

        /// <summary>
        /// Proves a marketing message with no unsubscribe headers at all reports the missing header, the missing post
        /// header and the missing signature, so the sender sees every gap at once.
        /// </summary>
        [Fact]
        public void MarketingNoHeaders_ThreeErrors()
        {
            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(
                "From: sender@example.com\r\n\r\nBody text.\r\n",
                MessageKind.Marketing);

            Assert.Equal(3, CountOf(result, DeliverabilitySeverity.Error));
            Assert.False(result.OneClickReady);
            Required(result, "unsub.missing");
            Required(result, "unsub.no-post-header");
            Required(result, "unsub.no-dkim-signature");
        }

        /// <summary>
        /// Proves two List-Unsubscribe headers are an error, because RFC 2369 allows one, and the URIs of both are still
        /// reported in order.
        /// </summary>
        [Fact]
        public void DuplicateHeaders_DuplicateError()
        {
            List<KeyValuePair<string, string>> headers = new List<KeyValuePair<string, string>>();
            headers.Add(new KeyValuePair<string, string>("List-Unsubscribe", "<https://example.com/a>"));
            headers.Add(new KeyValuePair<string, string>("List-Unsubscribe", "<https://example.com/b>"));
            headers.Add(new KeyValuePair<string, string>("List-Unsubscribe-Post", "List-Unsubscribe=One-Click"));
            headers.Add(new KeyValuePair<string, string>("DKIM-Signature", "v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def"));

            UnsubscribeResult result = UnsubscribeHeaderChecker.Check(headers, MessageKind.Marketing);

            Assert.Equal(DeliverabilitySeverity.Error, Required(result, "unsub.duplicate-header").Severity);
            Assert.Equal(2, result.UnsubscribeUris.Count);
            Assert.Equal("https://example.com/a", result.UnsubscribeUris[0]);
            Assert.Equal("https://example.com/b", result.UnsubscribeUris[1]);
            Assert.False(result.OneClickReady);
        }

        /// <summary>
        /// Proves the name and value overload gives the same verdict as the raw text for the same headers, so a caller
        /// that already parsed its message gets the same answer.
        /// </summary>
        [Fact]
        public void ListInput_SameVerdictAsRaw()
        {
            List<KeyValuePair<string, string>> headers = new List<KeyValuePair<string, string>>();
            headers.Add(new KeyValuePair<string, string>("List-Unsubscribe", "<https://example.com/unsubscribe>, <mailto:u@example.com>"));
            headers.Add(new KeyValuePair<string, string>("List-Unsubscribe-Post", "List-Unsubscribe=One-Click"));
            headers.Add(new KeyValuePair<string, string>("DKIM-Signature", "v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def"));

            UnsubscribeResult fromList = UnsubscribeHeaderChecker.Check(headers, MessageKind.Marketing);
            UnsubscribeResult fromRaw = UnsubscribeHeaderChecker.Check(
                "List-Unsubscribe: <https://example.com/unsubscribe>, <mailto:u@example.com>\r\n"
                + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
                + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
                MessageKind.Marketing);

            Assert.True(fromList.OneClickReady);
            Assert.Equal(fromList.OneClickReady, fromRaw.OneClickReady);
            Assert.Equal(fromList.UnsubscribeUris, fromRaw.UnsubscribeUris);
            Assert.Equal(fromList.Findings.Count, fromRaw.Findings.Count);
        }

        private static DeliverabilityFinding Required(UnsubscribeResult result, string code)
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

        private static int CountOf(UnsubscribeResult result, DeliverabilitySeverity severity)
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
    }
}
