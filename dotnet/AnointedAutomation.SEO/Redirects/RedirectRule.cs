// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Redirects
{
    /// <summary>
    /// One permanent redirect: a source path, a target and the status to answer with (<c>301</c> or <c>308</c>).
    /// A source ending in <c>/*</c> matches a prefix and may use <c>*</c> in the target to carry the remainder.
    /// </summary>
    public sealed class RedirectRule
    {
        /// <summary>Creates a rule.</summary>
        /// <param name="from">The source path, starting with <c>/</c>; <c>/*</c> matches a subtree.</param>
        /// <param name="to">The target path, absolute URL or relative path; <c>*</c> is replaced by the wildcard remainder.</param>
        /// <param name="statusCode">301 (moved permanently) or 308 (permanent redirect, method preserved).</param>
        /// <exception cref="ArgumentException">A value is empty, the source has no leading slash, source and target are equal, or the status is not 301 or 308.</exception>
        public RedirectRule(string from, string to, int statusCode = 301)
        {
            if (string.IsNullOrWhiteSpace(from) || from[0] != '/')
            {
                throw new ArgumentException("A source must be a path starting with '/'.", nameof(from));
            }
            if (string.IsNullOrWhiteSpace(to))
            {
                throw new ArgumentException("A target is required.", nameof(to));
            }
            if (to[0] == '\\' || HasDoubleSeparator(to))
            {
                throw new ArgumentException("A target must not start with a double slash or a backslash.", nameof(to));
            }
            if (statusCode != 301 && statusCode != 308)
            {
                throw new ArgumentException("Only 301 and 308 are permanent redirects.", nameof(statusCode));
            }
            if (string.Equals(from, to, StringComparison.Ordinal))
            {
                throw new ArgumentException("A redirect cannot point at itself.", nameof(to));
            }
            From = from;
            To = to;
            this.statusCode = statusCode;
        }

        /// <summary>The source path; a trailing <c>/*</c> makes it a subtree rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string From { get; }

        /// <summary>True when the source ends in <c>/*</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool IsWildcard
        {
            get { return From.EndsWith("/*", StringComparison.Ordinal); }
        }

        /// <summary>301 or 308.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int statusCode { get; }

        /// <summary>The target path, absolute URL or relative path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string To { get; }

        internal static bool HasDoubleSeparator(string location)
        {
            return location.Length >= 2 && (location[0] == '/' || location[0] == '\\')
                && (location[1] == '/' || location[1] == '\\');
        }
    }
}
