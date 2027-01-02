// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Meta
{

    /// <summary>
    /// One page handed to <see cref="MetaChecker.CheckPages"/>, so duplicates and hreflang reciprocity can be checked
    /// across a set.
    /// </summary>
    public sealed class MetaPage
    {
        /// <summary>Creates a page.</summary>
        /// <param name="url">The page URL. Not null or empty.</param>
        /// <param name="html">The page markup.</param>
        /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
        public MetaPage(string url, string? html)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A page needs a URL.", nameof(url));
            }
            Url = url;
            Html = html == null ? string.Empty : html;
        }

        /// <summary>The page markup.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Html { get; }

        /// <summary>The page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}
