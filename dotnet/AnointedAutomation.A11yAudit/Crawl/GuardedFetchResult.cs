// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.A11yAudit.Crawl
{

    /// <summary>One page the crawler tried to read, with what it found and where it came from.</summary>
    public sealed class GuardedFetchResult
    {
        /// <summary>Creates a fetch result; the fetcher calls this.</summary>
        /// <param name="url">The URL asked for.</param>
        /// <param name="finalUrl">The URL after the one hop, or null.</param>
        /// <param name="statusCode">The HTTP status, or null when no answer was read.</param>
        /// <param name="contentType">The content type, or null.</param>
        /// <param name="payload">Decoded text, byte count and truncation state.</param>
        /// <param name="failure">Why the page could not be read, or null.</param>
        internal GuardedFetchResult(
            string url,
            string? finalUrl,
            int? statusCode,
            string? contentType,
            (string Text, long Length, bool Truncated) payload,
            string? failure)
        {
            Url = url;
            FinalUrl = finalUrl;
            this.statusCode = statusCode;
            ContentType = contentType;
            Body = payload.Text;
            bytesRead = payload.Length;
            truncated = payload.Truncated;
            Failure = failure;
        }

        /// <summary>The body text, or an empty string when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Body { get; }

        /// <summary>The bytes read from the body.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long bytesRead { get; }

        /// <summary>The content type, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ContentType { get; }

        /// <summary>Why the page could not be read, or null when it was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? Failure { get; }

        /// <summary>The URL after the one hop, or null when no answer was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? FinalUrl { get; }

        /// <summary>The HTTP status, or null when no answer was read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int? statusCode { get; }

        /// <summary>True when the body was cut at the byte cap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool truncated { get; }

        /// <summary>The URL asked for, normalized.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }

        /// <summary>Tells whether the answer carries an HTML page a rule can read.</summary>
        /// <returns>True for a 2xx answer with an html or xhtml content type, an html body or no content type.</returns>
        public bool IsHtml()
        {
            if (Failure != null || statusCode == null || statusCode.Value < 200 || statusCode.Value > 299)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(ContentType))
            {
                string type = ContentType.ToLowerInvariant();
                return type.Contains("html", StringComparison.Ordinal) || type.Contains("xml", StringComparison.Ordinal);
            }

            string trimmed = Body.TrimStart();
            return trimmed.StartsWith("<", StringComparison.Ordinal);
        }
    }
}
