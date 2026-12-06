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
            Description = string.IsNullOrWhiteSpace(description) ? null : description!.Trim();
            Content = string.IsNullOrWhiteSpace(content) ? null : content!.Trim();
        }

        /// <summary>The link text.</summary>
        public string Name { get; }

        /// <summary>The absolute page URL.</summary>
        public string Url { get; }

        /// <summary>The one line description, when there is one.</summary>
        public string? Description { get; }

        /// <summary>The page text used by /llms-full.txt, when there is one.</summary>
        public string? Content { get; }
    }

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

        /// <summary>The section heading, rendered as an H2.</summary>
        public string Title { get; }

        /// <summary>The details, rendered as a paragraph under the heading, when there are any.</summary>
        public string? Details { get; }

        /// <summary>The links in insertion order.</summary>
        public IReadOnlyList<LlmsLink> Links { get { return _links; } }

        /// <summary>Adds one link.</summary>
        /// <param name="link">The link to add.</param>
        /// <returns>This section, so calls chain.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="link"/> is null.</exception>
        public LlmsSection Add(LlmsLink link)
        {
            if (link is null)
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
            Summary = string.IsNullOrWhiteSpace(summary) ? null : summary!.Trim();
            Details = string.IsNullOrWhiteSpace(details) ? null : details;
        }

        /// <summary>The site title, rendered as an H1.</summary>
        public string Title { get; }

        /// <summary>The summary, rendered as a blockquote, when there is one.</summary>
        public string? Summary { get; }

        /// <summary>The details, rendered as paragraphs after the summary, when there are any.</summary>
        public string? Details { get; }

        /// <summary>
        /// The absolute URL of /llms-full.txt. When set, /llms.txt links to it so a reader can fetch every page in
        /// full.
        /// </summary>
        public string? FullTextUrl { get; set; }

        /// <summary>The sections in insertion order.</summary>
        public IReadOnlyList<LlmsSection> Sections { get { return _sections; } }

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
