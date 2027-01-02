// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Llms
{

    /// <summary>One H2 section of an llms.txt file: a title, optional details and the links it lists.</summary>
    public sealed class LlmsSection
    {
        private readonly List<LlmsLink> _links = new List<LlmsLink>();

        /// <summary>Creates a section.</summary>
        /// <param name="title">The section heading (rendered as an H2). Not null or empty.</param>
        /// <param name="details">Optional details, rendered as a paragraph under the heading.</param>
        /// <exception cref="ArgumentException"><paramref name="title"/> is null or whitespace.</exception>
        public LlmsSection(string title, string? details = null)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A section needs a title.", nameof(title));
            }
            Title = title.Trim();
            Details = string.IsNullOrWhiteSpace(details) ? null : details;
        }

        /// <summary>The details, rendered as a paragraph under the heading, when there are any.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Details { get; }

        /// <summary>The links in insertion order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<LlmsLink> Links { get { return _links; } }

        /// <summary>The section heading, rendered as an H2.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Title { get; }

        /// <summary>Adds one link.</summary>
        /// <param name="link">The link to add.</param>
        /// <returns>This section, so calls chain.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="link"/> is null.</exception>
        public LlmsSection Add(LlmsLink link)
        {
            if (link == null)
            {
                throw new ArgumentNullException(nameof(link));
            }
            _links.Add(link);
            return this;
        }

        /// <summary>Adds one link from its parts.</summary>
        /// <param name="name">The link text. Not null or empty.</param>
        /// <param name="url">The absolute page URL. Not null or empty.</param>
        /// <param name="description">An optional one line description.</param>
        /// <returns>This section, so calls chain.</returns>
        public LlmsSection Add(string name, string url, string? description = null)
        {
            return Add(new LlmsLink(name, url, description));
        }
    }
}
