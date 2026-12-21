// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One audited page: where it was fetched from, how the fetch ended, and the findings of every rule that ran on it.
    /// A failed fetch is a typed result with <see cref="Failure"/> set, not an exception.
    /// </summary>
    public sealed class A11yPageResult
    {
        private readonly List<A11yFinding> _findings;

        /// <summary>Creates a page result from HTTP response metadata and the body read state.</summary>
        public A11yPageResult(string url, string? finalUrl, (int? StatusCode, string? ContentType) response,
            (long BytesRead, bool Truncated) body, string? failure, IReadOnlyList<A11yFinding> findings)
            : this(url, finalUrl, response.StatusCode, response.ContentType, body.BytesRead, body.Truncated, failure, findings)
        {
        }

        /// <summary>Creates a page result.</summary>
        /// <param name="url">The absolute URL that was asked for. Not null or blank.</param>
        /// <param name="finalUrl">The URL after redirects, or null when the fetch did not end on a page.</param>
        /// <param name="statusCode">The HTTP status, or null when no answer was read.</param>
        /// <param name="contentType">The response content type, or null when no answer was read.</param>
        /// <param name="bytesRead">The bytes read from the body. Not negative.</param>
        /// <param name="truncated">True when the body was cut at the byte cap.</param>
        /// <param name="failure">Why the page could not be read, or null when it was read.</param>
        /// <param name="findings">
        /// The page findings, in any order: they are sorted here into document order, then rule id. Not null.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The URL is blank, the byte count is negative, the status is outside 100 to 599, or the findings are null.
        /// </exception>
        [System.Text.Json.Serialization.JsonConstructor]
        public A11yPageResult(
            string url,
            string? finalUrl,
            int? statusCode,
            string? contentType,
            long bytesRead,
            bool truncated,
            string? failure,
            IReadOnlyList<A11yFinding> findings)
            : this(url, finalUrl, statusCode, contentType, bytesRead, truncated, failure, findings, true)
        {
        }

        /// <summary>
        /// Creates a page result and keeps the findings in the order given, which the axe import uses so the native
        /// findings come first and the imported ones after them.
        /// </summary>
        /// <param name="url">The absolute URL that was asked for. Not null or blank.</param>
        /// <param name="finalUrl">The URL after redirects, or null when the fetch did not end on a page.</param>
        /// <param name="statusCode">The HTTP status, or null when no answer was read.</param>
        /// <param name="contentType">The response content type, or null when no answer was read.</param>
        /// <param name="bytesRead">The bytes read from the body. Not negative.</param>
        /// <param name="truncated">True when the body was cut at the byte cap.</param>
        /// <param name="failure">Why the page could not be read, or null when it was read.</param>
        /// <param name="findings">The page findings, in the order to keep. Not null.</param>
        /// <param name="sortFindings">True to sort by document order, then rule id; false to keep the given order.</param>
        /// <exception cref="ArgumentException">
        /// The URL is blank, the byte count is negative, the status is outside 100 to 599, or the findings are null.
        /// </exception>
        internal A11yPageResult(
            string url,
            string? finalUrl,
            int? statusCode,
            string? contentType,
            long bytesRead,
            bool truncated,
            string? failure,
            IReadOnlyList<A11yFinding> findings,
            bool sortFindings)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A page result needs a URL.", nameof(url));
            }
            if (bytesRead < 0)
            {
                throw new ArgumentException("A page result cannot read a negative number of bytes.", nameof(bytesRead));
            }
            if (statusCode != null && (statusCode.Value < 100 || statusCode.Value > 599))
            {
                throw new ArgumentException("A page result status must be 100 to 599.", nameof(statusCode));
            }
            if (findings == null)
            {
                throw new ArgumentException("A page result needs a findings list; use an empty one for none.", nameof(findings));
            }

            Url = url;
            FinalUrl = finalUrl;
            this.statusCode = statusCode;
            ContentType = contentType;
            this.bytesRead = bytesRead;
            this.truncated = truncated;
            Failure = failure;
            _findings = new List<A11yFinding>(findings);
            if (sortFindings)
            {
                A11yFindingOrder.Sort(_findings);
            }
        }

        /// <summary>The bytes read from the body.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long bytesRead { get; }

        /// <summary>The response content type, or null when no answer was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ContentType { get; }

        /// <summary>Why the page could not be read, or null when it was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? Failure { get; }

        /// <summary>The URL after redirects, or null when the fetch did not end on a page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? FinalUrl { get; }

        /// <summary>The page findings, in document order then rule id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<A11yFinding> Findings { get { return _findings.AsReadOnly(); } }

        /// <summary>The HTTP status, or null when no answer was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int? statusCode { get; }

        /// <summary>True when the body was cut at the byte cap, so the findings cover a partial page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool truncated { get; }

        /// <summary>The absolute URL that was asked for.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}
