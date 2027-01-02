// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Llms
{

    /// <summary>
    /// One site model, rendered by <see cref="LlmsTxtBuilder"/>, <see cref="LlmsFullTxtBuilder"/> and
    /// <see cref="LlmsJsonBuilder"/> to /llms.txt, /llms-full.txt and /llms.json. The shape follows
    /// https://llmstxt.org/: one H1 title, an optional blockquote summary, optional details and H2 sections of links.
    /// </summary>
    public sealed class LlmsSiteModel
    {
        private readonly List<LlmsSection> _sections = new List<LlmsSection>();

        /// <summary>Creates a site model.</summary>
        /// <param name="title">The site title (rendered as an H1). Required: not null or empty.</param>
        /// <param name="summary">Optional summary, rendered as a blockquote.</param>
        /// <param name="details">Optional details, rendered as paragraphs after the summary.</param>
        /// <exception cref="ArgumentException"><paramref name="title"/> is null or whitespace.</exception>
        public LlmsSiteModel(string title, string? summary = null, string? details = null)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("An llms.txt model needs a title.", nameof(title));
            }
            Title = title.Trim();
            Summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim();
            Details = string.IsNullOrWhiteSpace(details) ? null : details;
        }

        /// <summary>The details, rendered as paragraphs after the summary, when there are any.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Details { get; }

        /// <summary>
        /// The absolute URL of /llms-full.txt. When set, /llms.txt links to it so a reader can fetch every page in
        /// full.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? FullTextUrl { get; set; }

        /// <summary>The sections in insertion order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<LlmsSection> Sections { get { return _sections; } }

        /// <summary>The summary, rendered as a blockquote, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Summary { get; }

        /// <summary>The site title, rendered as an H1.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Title { get; }

        /// <summary>Adds a section.</summary>
        /// <param name="title">The section heading (rendered as an H2). Not null or empty.</param>
        /// <param name="details">Optional details, rendered as a paragraph under the heading.</param>
        /// <returns>The new section, so links can be added to it.</returns>
        /// <exception cref="ArgumentException"><paramref name="title"/> is null or whitespace.</exception>
        public LlmsSection AddSection(string title, string? details = null)
        {
            LlmsSection section = new LlmsSection(title, details);
            _sections.Add(section);
            return section;
        }
    }
}
