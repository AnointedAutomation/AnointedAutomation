// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.SEO.WellKnown
{
    /// <summary>
    /// The answer to a call on <c>/.well-known/change-password</c>: the status and the <c>Location</c> of the real
    /// change-password page. The W3C "A Well-Known URL for Changing Passwords" specification (provisional in the IANA
    /// registry, W3C, 2023-03-13) says in its "Server integration" section that a site "should redirect" the user to the
    /// real page with 302, 303 or 307.
    /// </summary>
    /// <remarks>
    /// This type is a description, not a redirect rule: <see cref="Redirects.RedirectRule"/> carries only the permanent
    /// 301 and 308, and the specification asks for a temporary answer here. Serve it from your own handler at
    /// <see cref="WellKnownPaths.ChangePassword"/>.
    /// </remarks>
    public sealed class ChangePasswordRedirect
    {
        /// <summary>The allowed statuses: the W3C specification's "Server integration" section says 302, 303 or 307.</summary>
        private static readonly int[] AllowedStatuses = new int[] { 302, 303, 307 };

        /// <summary>
        /// Creates the answer for the change-password call.
        /// </summary>
        /// <param name="target">The real change-password page: an absolute https URL or a site-relative path starting with one slash.</param>
        /// <param name="statusCode">302, 303 or 307. There is no default, because the specification asks the server to choose.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The target is empty, protocol relative, not https and not site relative, or is the well-known path itself; or the
        /// status is not 302, 303 or 307.
        /// </exception>
        public ChangePasswordRedirect(string target, int statusCode)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (string.IsNullOrWhiteSpace(target))
            {
                throw new ArgumentException("A change-password redirect needs a target.", nameof(target));
            }

            bool allowedStatus = false;
            for (int i = 0; i < AllowedStatuses.Length; i++)
            {
                if (AllowedStatuses[i] == statusCode)
                {
                    allowedStatus = true;
                }
            }

            if (!allowedStatus)
            {
                throw new ArgumentException(
                    "The W3C change-password specification allows 302, 303 or 307, not " + statusCode + ".",
                    nameof(statusCode));
            }

            // A protocol relative target, //host/path, would leave the site, and the page must be on the site that serves
            // this URL.
            if (target.StartsWith("//", StringComparison.Ordinal) || target.StartsWith("\\\\", StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "A target must be an https URL or a site path, not a protocol relative address: " + target,
                    nameof(target));
            }

            bool absolute = target.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            bool siteRelative = !absolute && target.StartsWith("/", StringComparison.Ordinal);
            if (!absolute && !siteRelative)
            {
                throw new ArgumentException(
                    "A target must be an absolute https URL or a site path starting with one slash: " + target,
                    nameof(target));
            }

            if (string.Equals(target, WellKnownPaths.ChangePassword, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "The well-known path cannot point at itself; point it at the real change-password page.",
                    nameof(target));
            }

            Location = target;
            this.statusCode = statusCode;
        }

        /// <summary>The path this answer serves: always <see cref="WellKnownPaths.ChangePassword"/>.</summary>
        public string Path { get { return WellKnownPaths.ChangePassword; } }

        /// <summary>The real change-password page: the value of the <c>Location</c> header.</summary>
        public string Location { get; }

        /// <summary>The status to answer with: 302, 303 or 307.</summary>
        public int statusCode { get; }
    }
}
