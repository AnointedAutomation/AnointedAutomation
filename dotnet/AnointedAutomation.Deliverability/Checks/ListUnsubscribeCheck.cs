// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Checks the unsubscribe headers of one message against RFC 2369 and RFC 8058: a <c>List-Unsubscribe</c> header
    /// with an https URI, a <c>List-Unsubscribe-Post</c> header of <c>List-Unsubscribe=One-Click</c>, and a
    /// <c>DKIM-Signature</c> that covers both headers.
    /// </summary>
    public static class ListUnsubscribeCheck
    {
        /// <summary>Checks the headers of one message.</summary>
        /// <param name="headers">
        /// The message headers. Names are matched case-insensitively; a repeated <c>DKIM-Signature</c> may be one value
        /// with each signature on its own line.
        /// </param>
        /// <returns>The findings. Valid headers report <c>unsub.valid</c> with the info severity.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="headers"/> is null.</exception>
        public static DeliverabilityReport Check(IReadOnlyDictionary<string, string> headers)
        {
            if (headers == null)
            {
                throw new ArgumentNullException(nameof(headers));
            }

            DeliverabilityReport report = new DeliverabilityReport();
            string listUnsubscribe;
            if (!TryGetAll(headers, "list-unsubscribe", out listUnsubscribe))
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.header.missing",
                    DeliverabilitySeverity.Error,
                    "The message has no List-Unsubscribe header.",
                    "List-Unsubscribe",
                    Docs.ListUnsubscribe));
                return report;
            }

            if (!HasHttpsUri(listUnsubscribe))
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.https.missing",
                    DeliverabilitySeverity.Error,
                    "List-Unsubscribe has no https URI.",
                    listUnsubscribe,
                    Docs.OneClick));
            }

            string post;
            if (!TryGetAll(headers, "list-unsubscribe-post", out post))
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.one-click.missing",
                    DeliverabilitySeverity.Error,
                    "The message has no List-Unsubscribe-Post header.",
                    "List-Unsubscribe-Post",
                    Docs.OneClick));
            }
            else if (!string.Equals(post.Trim(), "List-Unsubscribe=One-Click", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.one-click.invalid",
                    DeliverabilitySeverity.Error,
                    "List-Unsubscribe-Post must be List-Unsubscribe=One-Click.",
                    post.Trim(),
                    Docs.OneClick));
            }

            string signature;
            if (!TryGetAll(headers, "dkim-signature", out signature) || !CoversBothHeaders(signature))
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.dkim.missing",
                    DeliverabilitySeverity.Error,
                    "No DKIM-Signature covers List-Unsubscribe and List-Unsubscribe-Post.",
                    "DKIM-Signature",
                    Docs.OneClick));
            }

            if (report.ErrorCount == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "unsub.valid",
                    DeliverabilitySeverity.Info,
                    "The unsubscribe headers are valid.",
                    listUnsubscribe,
                    Docs.OneClick));
            }

            return report;
        }

        /// <summary>Reads one header, ignoring the name's case.</summary>
        /// <param name="headers">The headers.</param>
        /// <param name="name">The lower-case header name.</param>
        /// <param name="value">The header value when present.</param>
        /// <returns>True when the header is present with a non-empty value.</returns>
        private static bool TryGetAll(IReadOnlyDictionary<string, string> headers, string name, out string value)
        {
            foreach (KeyValuePair<string, string> header in headers)
            {
                if (string.Equals(header.Key.Trim(), name, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(header.Value))
                {
                    value = header.Value;
                    return true;
                }
            }
            value = string.Empty;
            return false;
        }

        /// <summary>True when the header lists at least one https URI, which RFC 8058 requires for one-click.</summary>
        /// <param name="value">The List-Unsubscribe value.</param>
        /// <returns>True when an https URI appears in angle brackets.</returns>
        private static bool HasHttpsUri(string value)
        {
            int start = 0;
            while (start < value.Length)
            {
                int open = value.IndexOf('<', start);
                if (open < 0)
                {
                    return false;
                }
                int close = value.IndexOf('>', open + 1);
                if (close < 0)
                {
                    return false;
                }
                string uri = value.Substring(open + 1, close - open - 1).Trim();
                if (uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                start = close + 1;
            }
            return false;
        }

        /// <summary>
        /// True when one DKIM-Signature covers both unsubscribe headers. RFC 8058 section 3 requires both to be signed.
        /// </summary>
        /// <param name="signature">The DKIM-Signature value, possibly several signatures separated by newlines.</param>
        /// <returns>True when a signature's h tag names both headers.</returns>
        private static bool CoversBothHeaders(string signature)
        {
            string[] lines = signature.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                Dictionary<string, string> tags = DmarcCheck.ParseTags(lines[i]);
                string? signed;
                if (!tags.TryGetValue("h", out signed) || signed == null)
                {
                    continue;
                }

                // RFC 6376 section 3.5: the h tag is a colon-separated list of signed header field names.
                string[] names = signed.Split(':');
                bool coversList = false;
                bool coversPost = false;
                for (int h = 0; h < names.Length; h++)
                {
                    string name = names[h].Trim();
                    if (string.Equals(name, "list-unsubscribe", StringComparison.OrdinalIgnoreCase))
                    {
                        coversList = true;
                    }
                    if (string.Equals(name, "list-unsubscribe-post", StringComparison.OrdinalIgnoreCase))
                    {
                        coversPost = true;
                    }
                }
                if (coversList && coversPost)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
