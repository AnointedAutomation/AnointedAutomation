// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.Meta
{

    /// <summary>
    /// One <c>&lt;link rel="alternate" hreflang="..."/&gt;</c> alternate.
    /// </summary>
    public sealed class HreflangLink
    {
        /// <summary>Creates an alternate link.</summary>
        /// <param name="hreflang">The <c>hreflang</c> value, for example <c>en-US</c> or <c>x-default</c>.</param>
        /// <param name="href">The target URL.</param>
        /// <exception cref="ArgumentException">Either value is null or empty.</exception>
        public HreflangLink(string hreflang, string href)
        {
            if (string.IsNullOrWhiteSpace(hreflang))
            {
                throw new ArgumentException("An alternate needs an hreflang value.", nameof(hreflang));
            }
            if (string.IsNullOrWhiteSpace(href))
            {
                throw new ArgumentException("An alternate needs an href.", nameof(href));
            }
            Hreflang = hreflang;
            Href = href;
        }

        /// <summary>The target URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Href { get; }

        /// <summary>The <c>hreflang</c> value, for example <c>en-US</c> or <c>x-default</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Hreflang { get; }
    }
}
