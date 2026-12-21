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

    /// <summary>
    /// The answer to a child sitemap request: its body, or why it could not be read. A refusal names the guard's
    /// reason, and every other cause (transport failure, non-200 answer, body over the read cap) names itself, so the
    /// link integrity step never drops a child sitemap without a finding.
    /// </summary>
    internal sealed class ChildSitemapAnswer
    {
        private ChildSitemapAnswer(string? body, string? failure, string? blockedReason)
        {
            Body = body;
            Failure = failure;
            BlockedReason = blockedReason;
        }

        /// <summary>Why the host guard refused the child sitemap, or null when it was allowed.</summary>
        internal string? BlockedReason { get; }

        /// <summary>The child sitemap body, or null when it could not be read.</summary>
        internal string? Body { get; }

        /// <summary>Why the body could not be read, or null when it was.</summary>
        internal string? Failure { get; }

        /// <summary>Creates an answer for a child sitemap the host guard refused, so it was never requested.</summary>
        /// <param name="reason">The guard's reason.</param>
        /// <returns>The answer.</returns>
        internal static ChildSitemapAnswer Blocked(string reason)
        {
            return new ChildSitemapAnswer(null, null, reason);
        }

        /// <summary>Creates an answer for a child sitemap that was read.</summary>
        /// <param name="body">The child sitemap body.</param>
        /// <returns>The answer.</returns>
        internal static ChildSitemapAnswer Read(string body)
        {
            return new ChildSitemapAnswer(body, null, null);
        }

        /// <summary>Creates an answer for a child sitemap that could not be read.</summary>
        /// <param name="failure">Why it could not be read.</param>
        /// <returns>The answer.</returns>
        internal static ChildSitemapAnswer Unreadable(string failure)
        {
            return new ChildSitemapAnswer(null, failure, null);
        }
    }
}
