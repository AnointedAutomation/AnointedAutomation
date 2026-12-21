// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// What a rule knows about the page it is evaluating beyond the HTML itself: the page URL a finding reports and
    /// whether the fetched body was cut at the byte cap, so a rule can say a check is incomplete.
    /// </summary>
    public sealed class PageContext
    {
        /// <summary>Creates a page context.</summary>
        /// <param name="pageUrl">The absolute http or https URL of the page.</param>
        /// <param name="truncated">True when the fetched body was cut at the byte cap.</param>
        /// <exception cref="ArgumentException">The URL is blank, or is not an absolute http or https URL.</exception>
        public PageContext(string pageUrl, bool truncated)
        {
            if (string.IsNullOrWhiteSpace(pageUrl))
            {
                throw new ArgumentException("A page context needs a page URL.", nameof(pageUrl));
            }

            Uri? uri;
            if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out uri) || uri == null)
            {
                throw new ArgumentException("The page URL '" + pageUrl + "' is not an absolute URL.", nameof(pageUrl));
            }
            if (!string.Equals(uri.Scheme, "http", StringComparison.Ordinal)
                && !string.Equals(uri.Scheme, "https", StringComparison.Ordinal))
            {
                throw new ArgumentException("The page URL '" + pageUrl + "' is not http or https.", nameof(pageUrl));
            }

            PageUrl = pageUrl;
            this.truncated = truncated;
        }

        /// <summary>The absolute http or https URL of the page.</summary>
        public string PageUrl { get; }

        /// <summary>True when the fetched body was cut at the byte cap, so a rule may be reading a partial page.</summary>
        public bool truncated { get; }
    }
}
