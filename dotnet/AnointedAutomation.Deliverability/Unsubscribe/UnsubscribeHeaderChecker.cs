// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.Deliverability.Unsubscribe
{
    /// <summary>
    /// Checks the unsubscribe headers of one sample message offline: the <c>List-Unsubscribe</c> URIs (RFC 2369
    /// section 3.2), the exact <c>List-Unsubscribe-Post</c> token (RFC 8058 section 3.1) and whether a
    /// <c>DKIM-Signature</c> covers both headers in its <c>h=</c> tag (RFC 8058 section 4). It never sends a request to
    /// a URI and never verifies a signature; a normal outcome, including a missing or broken header, is a finding.
    /// </summary>
    public static class UnsubscribeHeaderChecker
    {
        private const string DkimName = "DKIM-Signature";
        private const string PostName = "List-Unsubscribe-Post";
        private const string PostToken = "List-Unsubscribe=One-Click";
        private const string Rfc2369 = "https://www.rfc-editor.org/rfc/rfc2369#section-3.2";
        private const string Rfc8058Post = "https://www.rfc-editor.org/rfc/rfc8058#section-3.1";
        private const string Rfc8058Signature = "https://www.rfc-editor.org/rfc/rfc8058#section-4";
        private const string UnsubscribeName = "List-Unsubscribe";

        /// <summary>Checks a raw header block, unfolded per RFC 5322 and read up to the first empty line.</summary>
        /// <param name="rawHeaders">The header block text.</param>
        /// <param name="kind">Marketing or transactional. <see cref="MessageKind.None"/> is rejected.</param>
        /// <returns>The URIs, whether one-click unsubscribe is ready, and the findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rawHeaders"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The kind is <see cref="MessageKind.None"/>, or a line is not a header.
        /// </exception>
        public static UnsubscribeResult Check(string rawHeaders, MessageKind kind)
        {
            if (rawHeaders == null)
            {
                throw new ArgumentNullException(nameof(rawHeaders));
            }
            return Check(HeaderParser.Parse(rawHeaders), kind);
        }

        /// <summary>Checks a list of header name and value pairs, as a parser would give them.</summary>
        /// <param name="headers">The headers in message order. Names are compared case-insensitively.</param>
        /// <param name="kind">Marketing or transactional. <see cref="MessageKind.None"/> is rejected.</param>
        /// <returns>The URIs, whether one-click unsubscribe is ready, and the findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="headers"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The kind is <see cref="MessageKind.None"/>, or a name or value is null.
        /// </exception>
        public static UnsubscribeResult Check(IReadOnlyList<KeyValuePair<string, string>> headers, MessageKind kind)
        {
            if (headers == null)
            {
                throw new ArgumentNullException(nameof(headers));
            }
            if (kind == MessageKind.None)
            {
                throw new ArgumentException("A message kind is required.", nameof(kind));
            }

            List<string> unsubscribeHeaders = new List<string>();
            List<string> postHeaders = new List<string>();
            List<string> dkimHeaders = new List<string>();
            CollectHeaders(headers, unsubscribeHeaders, postHeaders, dkimHeaders);

            DeliverabilityReport report = new DeliverabilityReport();
            List<string> uris = new List<string>();
            bool hasUnsubscribe = unsubscribeHeaders.Count > 0;
            bool hasPost = postHeaders.Count > 0;

            if (kind == MessageKind.Transactional && !hasUnsubscribe && !hasPost)
            {
                return new UnsubscribeResult(uris, false, report.Findings);
            }

            if (unsubscribeHeaders.Count > 1)
            {
                ReportDuplicateHeader(report, unsubscribeHeaders);
            }
            if (hasUnsubscribe)
            {
                AnalyzeUnsubscribeUris(unsubscribeHeaders, uris, report);
            }
            else
            {
                ReportMissingUnsubscribe(report, kind, hasPost);
            }
            ReportPostHeaders(report, kind, postHeaders, hasPost);
            ReportDkimStatus(report, kind, dkimHeaders);

            bool ready = kind == MessageKind.Marketing && report.ErrorCount == 0;
            return new UnsubscribeResult(uris, ready, report.Findings);
        }

        private static void AnalyzeUnsubscribeUris(List<string> unsubscribeHeaders, List<string> uris, DeliverabilityReport report)
        {
            for (int i = 0; i < unsubscribeHeaders.Count; i++)
            {
                ParseUris(unsubscribeHeaders[i], uris, report);
            }

            int httpsCount = 0;
            List<string> httpsUris = new List<string>();
            List<string> httpUris = new List<string>();
            for (int i = 0; i < uris.Count; i++)
            {
                string uri = uris[i];
                if (uri.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
                {
                    httpsCount++;
                    httpsUris.Add(uri);
                    continue;
                }
                if (uri.StartsWith("http:", StringComparison.OrdinalIgnoreCase))
                {
                    httpUris.Add(uri);
                }
            }

            if (httpsCount == 0)
            {
                report.Add(Finding(
                    "unsub.no-https",
                    DeliverabilitySeverity.Error,
                    "The List-Unsubscribe header has no https URI, so a mail client cannot offer one-click unsubscribe.",
                    EvidenceOf(uris, unsubscribeHeaders),
                    Rfc8058Post));
            }
            if (httpUris.Count > 0)
            {
                report.Add(Finding(
                    "unsub.http-uri",
                    DeliverabilitySeverity.Warning,
                    "The List-Unsubscribe header uses http, which is not secure; use https.",
                    string.Join(", ", httpUris),
                    Rfc8058Post));
            }
            if (httpsCount > 1)
            {
                report.Add(Finding(
                    "unsub.multiple-https",
                    DeliverabilitySeverity.Info,
                    "The List-Unsubscribe header offers " + httpsCount.ToString(CultureInfo.InvariantCulture)
                    + " https URIs; a mail client takes the first, so keep one.",
                    string.Join(", ", httpsUris),
                    Rfc8058Post));
            }
        }

        private static void CollectHeaders(IReadOnlyList<KeyValuePair<string, string>> headers, List<string> unsubscribeHeaders, List<string> postHeaders, List<string> dkimHeaders)
        {
            for (int i = 0; i < headers.Count; i++)
            {
                string name = headers[i].Key;
                string value = headers[i].Value;
                if (name == null)
                {
                    throw new ArgumentException("A header name must not be null.", nameof(headers));
                }
                if (value == null)
                {
                    throw new ArgumentException("A header value must not be null.", nameof(headers));
                }

                if (string.Equals(name, UnsubscribeName, StringComparison.OrdinalIgnoreCase))
                {
                    unsubscribeHeaders.Add(value);
                    continue;
                }
                if (string.Equals(name, PostName, StringComparison.OrdinalIgnoreCase))
                {
                    postHeaders.Add(value);
                    continue;
                }
                if (string.Equals(name, DkimName, StringComparison.OrdinalIgnoreCase))
                {
                    dkimHeaders.Add(value);
                }
            }
        }

        /// <summary>Tells whether one signature lists both unsubscribe headers in its <c>h=</c> tag.</summary>
        /// <param name="signature">The DKIM-Signature value.</param>
        /// <returns>True when the <c>h=</c> tag names both headers.</returns>
        private static bool CoversUnsubscribeHeaders(string signature)
        {
            string[] tags = signature.Split(';');
            for (int i = 0; i < tags.Length; i++)
            {
                string tag = tags[i].Trim();
                int equals = tag.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }
                // RFC 6376 section 3.2 allows folding whitespace around the '=', so "h =" names the same tag as "h=".
                string tagName = tag.Substring(0, equals).Trim();
                if (!string.Equals(tagName, "h", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (ListsBothHeaders(tag.Substring(equals + 1)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Gives the evidence for a finding about the URIs.</summary>
        /// <param name="uris">The URIs parsed so far.</param>
        /// <param name="headers">The raw List-Unsubscribe values.</param>
        /// <returns>The URIs, or the raw values when none parsed.</returns>
        private static string EvidenceOf(List<string> uris, List<string> headers)
        {
            if (uris.Count > 0)
            {
                return string.Join(", ", uris);
            }
            return string.Join(" | ", headers);
        }

        /// <summary>Builds a finding whose documentation is an RFC section.</summary>
        /// <param name="code">The stable dotted code.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="message">The explanation.</param>
        /// <param name="evidence">The header or value it is about.</param>
        /// <param name="docUrl">The absolute RFC URL.</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding Finding(string code, DeliverabilitySeverity severity, string message, string evidence, string docUrl)
        {
            return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
        }

        private static bool ListsBothHeaders(string value)
        {
            bool unsubscribe = false;
            bool post = false;
            string[] names = value.Split(':');
            for (int n = 0; n < names.Length; n++)
            {
                string name = names[n].Trim();
                if (string.Equals(name, "list-unsubscribe", StringComparison.OrdinalIgnoreCase))
                {
                    unsubscribe = true;
                }
                else if (string.Equals(name, "list-unsubscribe-post", StringComparison.OrdinalIgnoreCase))
                {
                    post = true;
                }
            }
            return unsubscribe && post;
        }

        /// <summary>Builds the finding for a signature that does not cover both unsubscribe headers.</summary>
        /// <param name="dkimHeaders">The DKIM-Signature headers present.</param>
        /// <param name="kind">Marketing (error) or transactional (warning).</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding NotSigned(List<string> dkimHeaders, MessageKind kind)
        {
            DeliverabilitySeverity severity = DeliverabilitySeverity.Warning;
            if (kind == MessageKind.Marketing)
            {
                severity = DeliverabilitySeverity.Error;
            }
            string evidence = "no DKIM-Signature header";
            if (dkimHeaders.Count > 0)
            {
                evidence = dkimHeaders[0];
            }
            return Finding(
                "unsub.not-signed",
                severity,
                "No DKIM-Signature header lists both List-Unsubscribe headers in its h= tag, so a mail client cannot trust that the unsubscribe link came from the sender.",
                evidence,
                Rfc8058Signature);
        }

        /// <summary>Parses the <c>&lt;URI&gt;</c> entries of one <c>List-Unsubscribe</c> value.</summary>
        /// <param name="value">The header value.</param>
        /// <param name="uris">The list the URIs are added to.</param>
        /// <param name="report">The report a syntax error is added to.</param>
        private static void ParseUris(string value, List<string> uris, DeliverabilityReport report)
        {
            int i = 0;
            while (i < value.Length)
            {
                char c = value[i];
                if (c == ' ' || c == '\t' || c == ',')
                {
                    i++;
                    continue;
                }
                if (c != '<')
                {
                    report.Add(Syntax(value));
                    return;
                }

                int close = value.IndexOf('>', i + 1);
                if (close < 0)
                {
                    report.Add(Syntax(value));
                    return;
                }
                string uri = value.Substring(i + 1, close - i - 1).Trim();
                if (uri.Length == 0)
                {
                    report.Add(Syntax(value));
                    return;
                }
                uris.Add(uri);
                i = close + 1;
            }
        }

        private static void ReportDkimStatus(DeliverabilityReport report, MessageKind kind, List<string> dkimHeaders)
        {
            bool covering = false;
            for (int i = 0; i < dkimHeaders.Count; i++)
            {
                if (CoversUnsubscribeHeaders(dkimHeaders[i]))
                {
                    covering = true;
                    break;
                }
            }

            if (covering)
            {
                report.Add(Finding(
                    "unsub.signature-not-verified",
                    DeliverabilitySeverity.Info,
                    "A DKIM-Signature header lists both List-Unsubscribe headers in its h= tag; the signature itself is not verified here.",
                    "h= lists list-unsubscribe and list-unsubscribe-post",
                    Rfc8058Signature));
            }
            else if (dkimHeaders.Count == 0)
            {
                if (kind == MessageKind.Marketing)
                {
                    report.Add(Finding(
                        "unsub.no-dkim-signature",
                        DeliverabilitySeverity.Error,
                        "The marketing message has no DKIM-Signature header, so neither unsubscribe header is signed.",
                        "no DKIM-Signature header",
                        Rfc8058Signature));
                }
                else
                {
                    report.Add(NotSigned(dkimHeaders, kind));
                }
            }
            else
            {
                report.Add(NotSigned(dkimHeaders, kind));
            }
        }

        private static void ReportDuplicateHeader(DeliverabilityReport report, List<string> unsubscribeHeaders)
        {
            report.Add(Finding(
                "unsub.duplicate-header",
                DeliverabilitySeverity.Error,
                "The message has " + unsubscribeHeaders.Count.ToString(CultureInfo.InvariantCulture)
                + " List-Unsubscribe headers, and RFC 2369 allows one, so a mail client cannot tell which to use.",
                string.Join(" | ", unsubscribeHeaders),
                Rfc2369));
        }

        private static void ReportMissingUnsubscribe(DeliverabilityReport report, MessageKind kind, bool hasPost)
        {
            if (kind == MessageKind.Marketing)
            {
                report.Add(Finding(
                    "unsub.missing",
                    DeliverabilitySeverity.Error,
                    "The marketing message has no List-Unsubscribe header, so a reader has no way to opt out.",
                    "no List-Unsubscribe header",
                    Rfc2369));
            }
            else if (hasPost)
            {
                report.Add(Finding(
                    "unsub.no-https",
                    DeliverabilitySeverity.Error,
                    "The message has a List-Unsubscribe-Post header but no List-Unsubscribe header with an https URI.",
                    "no List-Unsubscribe header",
                    Rfc8058Post));
            }
        }

        private static void ReportPostHeaders(DeliverabilityReport report, MessageKind kind, List<string> postHeaders, bool hasPost)
        {
            if (hasPost)
            {
                for (int i = 0; i < postHeaders.Count; i++)
                {
                    string value = postHeaders[i].Trim();
                    if (string.Equals(value, PostToken, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    string evidence = value;
                    if (evidence.Length == 0)
                    {
                        evidence = "(empty value)";
                    }
                    report.Add(Finding(
                        "unsub.post-value",
                        DeliverabilitySeverity.Error,
                        "The List-Unsubscribe-Post value is not the exact token RFC 8058 requires (" + PostToken + "); the token is case-sensitive.",
                        evidence,
                        Rfc8058Post));
                    break;
                }
            }
            else if (kind == MessageKind.Marketing)
            {
                report.Add(Finding(
                    "unsub.no-post-header",
                    DeliverabilitySeverity.Error,
                    "The marketing message has no List-Unsubscribe-Post header, so a mail client cannot unsubscribe in one click.",
                    "no List-Unsubscribe-Post header",
                    Rfc8058Post));
            }
        }

        /// <summary>Builds the syntax finding for text that is not an angle-bracketed URI.</summary>
        /// <param name="value">The header value.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding Syntax(string value)
        {
            return Finding(
                "unsub.syntax",
                DeliverabilitySeverity.Error,
                "The List-Unsubscribe header has text outside its angle brackets; RFC 2369 lists <URI> entries separated by commas.",
                value.Trim(),
                Rfc2369);
        }
    }
}
