// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>The wire-level details of one fetch answer, grouped to keep factory parameter counts small.</summary>
    internal sealed class FetchDetails
    {
        /// <summary>The capped body when one was read; null when the answer carried none.</summary>
        internal string? Body { get; init; }

        /// <summary>How many body bytes were read, never more than the cap.</summary>
        internal long BytesRead { get; init; }

        /// <summary>The response content type, when there was one.</summary>
        internal string? ContentType { get; init; }

        /// <summary>The absolute target a <c>3xx</c> names, when the answer is a redirect; null otherwise.</summary>
        internal string? Location { get; init; }

        /// <summary>The HTTP status code; null when the request was refused or failed, or when one hop carried none.</summary>
        internal int? StatusCode { get; init; }

        /// <summary>True when the body was cut at the byte cap.</summary>
        internal bool Truncated { get; init; }

        /// <summary>The <c>Vary</c> header, when there was one.</summary>
        internal string? Vary { get; init; }

        /// <summary>The <c>X-Robots-Tag</c> header, when there was one.</summary>
        internal string? XRobotsTag { get; init; }
    }

    /// <summary>
    /// What one guarded request answered: the status, the capped body and the headers the audit reads, or the reason
    /// the request failed or was refused. A refused or failed answer is a value, never an exception, because it is a
    /// normal audit outcome. <see cref="FinalUrl"/> is empty for a failed or refused answer.
    /// </summary>
    public sealed class FetchAnswer
    {
        private FetchAnswer(
            FetchDetails details,
            string requestedUrl,
            string finalUrl,
            int redirectCount,
            string? blockedUrl,
            string? failure)
        {
            statusCode = details.StatusCode;
            Location = details.Location;
            Body = details.Body;
            ContentType = details.ContentType;
            Vary = details.Vary;
            XRobotsTag = details.XRobotsTag;
            truncated = details.Truncated;
            bytesRead = details.BytesRead;
            RequestedUrl = requestedUrl;
            FinalUrl = finalUrl;
            this.redirectCount = redirectCount;
            BlockedUrl = blockedUrl;
            Failure = failure;
        }

        /// <summary>True when the host guard refused the target, so no request was made for it.</summary>
        public bool blocked
        {
            get
            {
                return BlockedUrl != null;
            }
        }

        /// <summary>The URL the host guard refused; null when nothing was refused.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? BlockedUrl { get; }

        /// <summary>The capped body when one was read; null when the answer carried none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Body { get; }

        /// <summary>How many body bytes were read, never more than the cap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public long bytesRead { get; }

        /// <summary>The response content type, when there was one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ContentType { get; }

        /// <summary>Why the request failed or was refused; null when it was answered.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public string? Failure { get; }

        /// <summary>
        /// The URL that answered, after any redirects; empty when the request failed or was refused.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public string FinalUrl { get; }

        /// <summary>
        /// The absolute target a <c>3xx</c> names, when the answer is a redirect; null otherwise. A single-hop request
        /// returns it so the caller sees the redirect instead of having it followed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Location { get; }

        /// <summary>How many redirects were followed before the answer arrived.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public int redirectCount { get; }

        /// <summary>The URL the caller asked for.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string RequestedUrl { get; }

        /// <summary>The HTTP status code; null when the request was refused or failed, or when one hop carried none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int? statusCode { get; }

        /// <summary>True when the body was cut at the byte cap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool truncated { get; }

        /// <summary>The <c>Vary</c> header, when there was one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Vary { get; }

        /// <summary>The <c>X-Robots-Tag</c> header, when there was one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? XRobotsTag { get; }

        /// <summary>An answer for a target the host guard refused, so it was never requested.</summary>
        /// <param name="url">The refused URL.</param>
        /// <param name="reason">The guard's reason.</param>
        /// <returns>The answer.</returns>
        internal static FetchAnswer Blocked(string url, string reason)
        {
            return new FetchAnswer(new FetchDetails(), url, string.Empty, 0, url, reason);
        }

        /// <summary>An answer for a request that failed.</summary>
        /// <param name="url">The URL the caller asked for.</param>
        /// <param name="failure">The transport, timeout or read failure.</param>
        /// <returns>The answer.</returns>
        internal static FetchAnswer Failed(string url, string failure)
        {
            return new FetchAnswer(new FetchDetails(), url, string.Empty, 0, null, failure);
        }

        /// <summary>An answer for a request whose redirects were followed to the final target.</summary>
        /// <param name="details">The answer details.</param>
        /// <param name="requestedUrl">The URL the caller asked for.</param>
        /// <param name="finalUrl">The URL that answered.</param>
        /// <param name="redirectCount">How many redirects were followed.</param>
        /// <returns>The answer.</returns>
        internal static FetchAnswer Followed(FetchDetails details, string requestedUrl, string finalUrl, int redirectCount)
        {
            return new FetchAnswer(details, requestedUrl, finalUrl, redirectCount, null, null);
        }

        /// <summary>An answer for one request that did not follow its own redirect.</summary>
        /// <param name="details">The answer details.</param>
        /// <param name="url">The URL that answered.</param>
        /// <param name="requestedUrl">The URL the caller asked for.</param>
        /// <returns>The answer.</returns>
        internal static FetchAnswer Once(FetchDetails details, string url, string requestedUrl)
        {
            return new FetchAnswer(details, requestedUrl, url, 0, null, null);
        }

        /// <summary>
        /// A copy of this answer that names the URL its caller asked for, so one cached hop can serve every caller of
        /// that hop instead of carrying the first caller's URL.
        /// </summary>
        /// <param name="requestedUrl">The URL the caller asked for.</param>
        /// <returns>This answer when it already names that URL; a copy that does otherwise.</returns>
        internal FetchAnswer WithRequestedUrl(string requestedUrl)
        {
            if (string.Equals(RequestedUrl, requestedUrl, StringComparison.Ordinal))
            {
                return this;
            }
            FetchDetails details = new FetchDetails
            {
                StatusCode = statusCode,
                Location = Location,
                Body = Body,
                ContentType = ContentType,
                Vary = Vary,
                XRobotsTag = XRobotsTag,
                Truncated = truncated,
                BytesRead = bytesRead,
            };
            return new FetchAnswer(details, requestedUrl, FinalUrl, redirectCount, BlockedUrl, Failure);
        }
    }
}
