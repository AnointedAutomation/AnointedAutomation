// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>
    /// The answer to one request that did not follow its own redirect, so a redirect stays visible to the caller instead
    /// of being silently followed. <see cref="Location"/> is the absolute target a <c>3xx</c> names, and
    /// <see cref="Body"/> is only read for a <c>200</c> answer.
    /// </summary>
    internal sealed class SingleHopAnswer
    {
        private SingleHopAnswer(int? statusCode, string? location, string? body,
            (string? ContentType, string? Vary, string? Robots) headers, string? failure, string? blockedReason)
        {
            StatusCode = statusCode;
            Location = location;
            ContentType = headers.ContentType;
            Body = body;
            Vary = headers.Vary;
            XRobotsTag = headers.Robots;
            Failure = failure;
            BlockedReason = blockedReason;
        }

        /// <summary>Why the host guard refused the target, or null when the target was allowed.</summary>
        internal string? BlockedReason { get; }

        /// <summary>The body, read only up to the byte cap and only for a <c>200</c> answer; null otherwise.</summary>
        internal string? Body { get; }

        /// <summary>The response content type, when there was one.</summary>
        internal string? ContentType { get; }

        /// <summary>Why the request failed (transport, timeout or read), or null when it was answered.</summary>
        internal string? Failure { get; }

        /// <summary>The absolute target of a <c>3xx</c> answer, or null when the answer was not a redirect.</summary>
        internal string? Location { get; }

        /// <summary>The HTTP status code, or null when the request failed or was refused.</summary>
        internal int? StatusCode { get; }

        /// <summary>The <c>Vary</c> header, when there was one.</summary>
        internal string? Vary { get; }

        /// <summary>The <c>X-Robots-Tag</c> header, when there was one.</summary>
        internal string? XRobotsTag { get; }

        /// <summary>Creates an answered single-hop answer.</summary>
        /// <param name="statusCode">The HTTP status code.</param>
        /// <param name="location">The absolute redirect target, when the answer is a redirect.</param>
        /// <param name="contentType">The response content type, when there is one.</param>
        /// <param name="body">The capped body, when the answer is a 200.</param>
        /// <param name="vary">The <c>Vary</c> header, when there was one.</param>
        /// <param name="xRobotsTag">The <c>X-Robots-Tag</c> header, when there was one.</param>
        /// <returns>The answer.</returns>
        internal static SingleHopAnswer Answered(int statusCode, string? location, string? contentType, string? body, string? vary, string? xRobotsTag)
        {
            return new SingleHopAnswer(statusCode, location, body, (contentType, vary, xRobotsTag), null, null);
        }

        /// <summary>Creates an answer for a target the host guard refused, so it was never requested.</summary>
        /// <param name="reason">The guard's reason.</param>
        /// <returns>The answer.</returns>
        internal static SingleHopAnswer Blocked(string reason)
        {
            return new SingleHopAnswer(null, null, null, default, null, reason);
        }

        /// <summary>Creates an answer for a request that failed.</summary>
        /// <param name="failure">The transport, timeout or read failure.</param>
        /// <returns>The answer.</returns>
        internal static SingleHopAnswer Failed(string failure)
        {
            return new SingleHopAnswer(null, null, null, default, failure, null);
        }
    }
}
