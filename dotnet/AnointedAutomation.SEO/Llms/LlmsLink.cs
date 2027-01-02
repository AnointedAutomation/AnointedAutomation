// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Llms
{
    /// <summary>
    /// One page or document linked from an llms.txt file: the link text, the absolute URL, an optional one line
    /// description and, for /llms-full.txt, the page content.
    /// </summary>
    public sealed class LlmsLink
    {
        /// <summary>Creates a link.</summary>
        /// <param name="name">The link text. Not null or empty.</param>
        /// <param name="url">The absolute page URL. Not null or empty; <see cref="LlmsValidator"/> reports when it is not absolute.</param>
        /// <param name="description">An optional one line description, rendered after a colon.</param>
        /// <param name="content">Optional page text, used only by /llms-full.txt.</param>
        /// <exception cref="ArgumentException">The name or URL is null or whitespace.</exception>
        public LlmsLink(string name, string url, string? description = null, string? content = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A link needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A link needs a URL.", nameof(url));
            }
            Name = name.Trim();
            Url = url.Trim();
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            Content = string.IsNullOrWhiteSpace(content) ? null : content.Trim();
        }

        /// <summary>The page text used by /llms-full.txt, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Content { get; }

        /// <summary>The one line description, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Description { get; }

        /// <summary>The link text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>The absolute page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Url { get; }
    }
}
