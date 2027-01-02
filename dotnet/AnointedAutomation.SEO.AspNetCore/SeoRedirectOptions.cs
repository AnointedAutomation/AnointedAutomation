// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>
    /// Options for <see cref="SeoRedirectMiddleware"/>: the redirect table, the site origin used to make targets
    /// absolute, and whether non-canonical paths are redirected.
    /// </summary>
    public sealed class SeoRedirectOptions
    {
        /// <summary>The canonical rules applied when <see cref="EnforceCanonical"/> is true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public CanonicalOptions Canonical { get; set; } = new CanonicalOptions();

        /// <summary>
        /// When true, a GET or HEAD for a non-canonical path (trailing slash, host or path case, tracking parameters)
        /// answers 301 with the canonical path. Default false: only <see cref="Table"/> rules redirect.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool EnforceCanonical { get; set; }

        /// <summary>
        /// The site origin, for example <c>https://example.com</c>. When null, the Location header stays relative and
        /// the browser resolves it against the request's own host.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public Uri? Origin { get; set; }

        /// <summary>The permanent redirects. Default empty.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public RedirectTable Table { get; set; } = new RedirectTable();
    }
}
