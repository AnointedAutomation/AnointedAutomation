// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>
    /// One audited page: what was requested, where the request ended, and the findings for that page. Its score uses
    /// the existing scoring algorithm over <see cref="Findings"/>.
    /// </summary>
    public sealed class PageAuditEntry
    {
        /// <summary>Creates a page entry.</summary>
        /// <param name="url">The URL that was requested.</param>
        /// <param name="finalUrl">The URL that answered after any redirects.</param>
        /// <param name="statusCode">The final HTTP status code, or null when the page could not be fetched.</param>
        /// <param name="redirectCount">How many redirects were followed.</param>
        /// <param name="score">The 0-100 score over <paramref name="findings"/>.</param>
        /// <param name="findings">The findings for this page.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="url"/>, <paramref name="finalUrl"/> or <paramref name="findings"/> is null.
        /// </exception>
        public PageAuditEntry(string url, string finalUrl, int? statusCode, int redirectCount, int score, IReadOnlyList<SeoFinding> findings)
        {
            if (url == null)
            {
                throw new ArgumentNullException(nameof(url));
            }
            if (finalUrl == null)
            {
                throw new ArgumentNullException(nameof(finalUrl));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }
            Url = url;
            FinalUrl = finalUrl;
            StatusCode = statusCode;
            RedirectCount = redirectCount;
            Score = score;
            Findings = findings;
        }

        /// <summary>The URL that answered after any redirects.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FinalUrl { get; }

        /// <summary>The findings for this page, in check order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<SeoFinding> Findings { get; }

        /// <summary>How many redirects were followed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int RedirectCount { get; }

        /// <summary>The 0-100 score over this page's findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int Score { get; }

        /// <summary>The final HTTP status code, or null when the page could not be fetched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int? StatusCode { get; }

        /// <summary>The URL that was requested.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}
