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

        /// <summary>Creates a page result.</summary>
        /// <param name="url">The absolute URL that was asked for. Not null or blank.</param>
        /// <param name="finalUrl">The URL after redirects, or null when the fetch did not end on a page.</param>
        /// <param name="statusCode">The HTTP status, or null when no answer was read.</param>
        /// <param name="contentType">The response content type, or null when no answer was read.</param>
        /// <param name="bytesRead">The bytes read from the body. Not negative.</param>
        /// <param name="truncated">True when the body was cut at the byte cap.</param>
        /// <param name="details">
        /// The failure text, findings list and optional sort flag (default true).
        /// </param>
        /// <exception cref="ArgumentException">
        /// The URL is blank, the byte count is negative, the status is outside 100 to 599, or the findings are null.
        /// </exception>
        public A11yPageResult(
            string url,
            string? finalUrl,
            int? statusCode,
            string? contentType,
            long bytesRead,
            bool truncated,
            params object?[] details)
        {
            ValidateShape(url, bytesRead, statusCode);
            _findings = ReadFindings(details, out string? failure, out bool sortFindings);
            Url = url;
            FinalUrl = finalUrl;
            this.statusCode = statusCode;
            ContentType = contentType;
            this.bytesRead = bytesRead;
            this.truncated = truncated;
            Failure = failure;
            if (sortFindings)
            {
                A11yFindingOrder.Sort(_findings);
            }
        }

        /// <summary>The bytes read from the body.</summary>
        public long bytesRead { get; }

        /// <summary>The response content type, or null when no answer was read.</summary>
        public string? ContentType { get; }

        /// <summary>Why the page could not be read, or null when it was read.</summary>
        public string? Failure { get; }

        /// <summary>The URL after redirects, or null when the fetch did not end on a page.</summary>
        public string? FinalUrl { get; }

        /// <summary>The page findings, in document order then rule id.</summary>
        public IReadOnlyList<A11yFinding> Findings { get { return _findings.AsReadOnly(); } }

        /// <summary>The HTTP status, or null when no answer was read.</summary>
        public int? statusCode { get; }

        /// <summary>True when the body was cut at the byte cap, so the findings cover a partial page.</summary>
        public bool truncated { get; }

        /// <summary>The absolute URL that was asked for.</summary>
        public string Url { get; }

        private static List<A11yFinding> ReadFindings(object?[] details, out string? failure, out bool sortFindings)
        {
            if (details == null || details.Length < 2 || details.Length > 3)
            {
                throw new ArgumentException("A page result needs a failure and a findings list.", nameof(details));
            }
            failure = details[0] as string;
            IReadOnlyList<A11yFinding>? findings = details[1] as IReadOnlyList<A11yFinding>;
            if (findings == null)
            {
                throw new ArgumentException("A page result needs a findings list; use an empty one for none.", nameof(details));
            }
            sortFindings = true;
            if (details.Length == 3)
            {
                if (details[2] is not bool sort)
                {
                    throw new ArgumentException("A page result sort flag must be a boolean.", nameof(details));
                }
                sortFindings = sort;
            }
            return new List<A11yFinding>(findings);
        }

        private static void ValidateShape(string url, long bytesRead, int? statusCode)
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
        }
}
}
