// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.SEO.Redirects
{

    /// <summary>
    /// Rules for the one canonical spelling of a URL: host case, path case, trailing slash, tracking parameters and
    /// query ordering. Every default is safe for search: lowercase host, no tracking parameters, fragment removed.
    /// </summary>
    public sealed class CanonicalOptions
    {
        /// <summary>
        /// Parameters to keep even when <see cref="removeTrackingParameters"/> is true, for example <c>utm_source</c>
        /// when it is meaningful on a landing page.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public ISet<string>? keepQueryParameters { get; set; }

        /// <summary>Lowercase the host. Default true; hosts are case-insensitive.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool lowercaseHost { get; set; } = true;

        /// <summary>Lowercase the path. Default false; paths can be case-sensitive on the server.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool lowercasePath { get; set; }

        /// <summary>Remove tracking parameters (see <see cref="CanonicalUrl.IsTrackingParameter"/>). Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool removeTrackingParameters { get; set; } = true;

        /// <summary>Sort the remaining query parameters by name, then value. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool sortQueryParameters { get; set; } = true;

        /// <summary>Remove the fragment. Default true; fragments are never sent to the server.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool stripFragment { get; set; } = true;

        /// <summary>What to do with a trailing slash. Default <see cref="TrailingSlashMode.Remove"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TrailingSlashMode trailingSlash { get; set; } = TrailingSlashMode.Remove;
    }
}
