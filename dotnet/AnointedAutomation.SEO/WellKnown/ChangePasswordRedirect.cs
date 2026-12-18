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

            if (!IsAllowedStatus(statusCode))
            {
                throw new ArgumentException(
                    "The W3C change-password specification allows 302, 303 or 307, not " + statusCode + ".",
                    nameof(statusCode));
            }

            ValidateTarget(target);
            if (IsSelfTarget(target))
            {
                throw new ArgumentException(
                    "The well-known path cannot point at itself, in any of its forms; point it at the real change-password page.",
                    nameof(target));
            }

            Location = target;
            Path = WellKnownPaths.ChangePassword;
            this.statusCode = statusCode;
        }

        /// <summary>The real change-password page: the value of the <c>Location</c> header.</summary>
        public string Location { get; }

        /// <summary>The path this answer serves: always <see cref="WellKnownPaths.ChangePassword"/>.</summary>
        public string Path { get; }

        /// <summary>The status to answer with: 302, 303 or 307.</summary>
        public int statusCode { get; }

        /// <summary>Checks that the status is one the W3C specification allows.</summary>
        /// <param name="statusCode">The status to check.</param>
        /// <returns>True for 302, 303 and 307.</returns>
        private static bool IsAllowedStatus(int statusCode)
        {
            return Array.IndexOf(AllowedStatuses, statusCode) >= 0;
        }

        /// <summary>
        /// Tells whether a target names this well-known URL itself. The W3C specification says the well-known URL must
        /// not host the page, so the exact path, the same path with a trailing slash or a query, and an absolute https URL
        /// whose path is that path are all refused.
        /// </summary>
        /// <param name="target">The target, already checked as an https URL or a site path.</param>
        /// <returns>True when the target resolves to the well-known path.</returns>
        /// <exception cref="ArgumentException">The target starts with https:// but is not an absolute URI.</exception>
        private static bool IsSelfTarget(string target)
        {
            string path;
            if (target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Uri? uri;
                if (!Uri.TryCreate(target, UriKind.Absolute, out uri) || uri == null)
                {
                    throw new ArgumentException(
                        "A target must be an absolute https URL or a site path starting with one slash: " + target,
                        nameof(target));
                }

                path = uri.AbsolutePath;
            }
            else
            {
                path = target;
            }

            int cut = path.IndexOfAny(new char[] { '?', '#' });
            if (cut >= 0)
            {
                path = path.Substring(0, cut);
            }

            path = path.TrimEnd('/');
            return string.Equals(path, WellKnownPaths.ChangePassword, StringComparison.Ordinal);
        }

        /// <summary>Checks that the target is an absolute https URL or a site path, never a protocol-relative address.</summary>
        /// <param name="target">The target to check.</param>
        /// <exception cref="ArgumentException">The target is protocol relative or is neither https nor site relative.</exception>
        private static void ValidateTarget(string target)
        {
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
        }
    }
}
