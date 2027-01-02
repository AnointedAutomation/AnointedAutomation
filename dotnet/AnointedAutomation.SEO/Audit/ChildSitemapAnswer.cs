// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.SEO.Audit
{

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
