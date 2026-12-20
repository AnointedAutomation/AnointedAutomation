// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.Meta
{
    /// <summary>
    /// One <c>&lt;meta&gt;</c> tag: the identifying attribute it uses (<c>name</c> or <c>property</c>) and its content.
    /// </summary>
    public sealed class MetaTag
    {
        /// <summary>Creates a meta tag.</summary>
        /// <param name="name">The <c>name</c> attribute, when present.</param>
        /// <param name="property">The <c>property</c> attribute (Open Graph), when present.</param>
        /// <param name="content">The <c>content</c> attribute. Null becomes an empty string.</param>
        public MetaTag(string? name, string? property, string content)
        {
            Name = name;
            Property = property;
            Content = content == null ? string.Empty : content;
        }

        /// <summary>The <c>content</c> attribute.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Content { get; }

        /// <summary>The <c>name</c> attribute, when present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Name { get; }

        /// <summary>The <c>property</c> attribute (Open Graph), when present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Property { get; }
    }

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

    /// <summary>
    /// The parts of a document head that search engines and agents read: title, description, canonical, robots, language,
    /// every meta tag and every hreflang alternate. Parsing uses regular expressions and no HTML dependency, which is
    /// enough for head markup (a full DOM is not needed and would be a runtime dependency).
    /// </summary>
    public sealed class MetaHead
    {
        private static readonly Regex AttributePattern = new Regex("(?<name>[A-Za-z_:][-A-Za-z0-9_:.]*)\\s*=\\s*(?:\"(?<value>[^\"]*)\"|'(?<value>[^']*)'|(?<value>[^\\s\"'>]+))", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
        private static readonly Regex HtmlLangPattern = new Regex("<html\\b[^>]*\\blang\\s*=\\s*(?:\"(?<lang>[^\"]*)\"|'(?<lang>[^']*)')", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
        private static readonly Regex TagPattern = new Regex("<\\s*(?<tag>meta|link)\\b(?<attrs>[^>]*)>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
        private static readonly Regex TitlePattern = new Regex("<title\\b[^>]*>(?<text>.*?)</title\\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        private readonly List<HreflangLink> _alternates;
        private readonly List<string> _canonicals;
        private readonly List<MetaTag> _tags;
        private readonly List<string> _titles;

        private MetaHead(
            List<string> titles,
            string? description,
            string? robots,
            string? lang,
            List<string> canonicals,
            List<MetaTag> tags,
            List<HreflangLink> alternates)
        {
            Title = titles.Count == 0 ? null : titles[0];
            _titles = titles;
            Description = description;
            Robots = robots;
            Lang = lang;
            _canonicals = canonicals;
            _tags = tags;
            _alternates = alternates;
        }

        /// <summary>Every hreflang alternate in document order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public IReadOnlyList<HreflangLink> Alternates { get { return _alternates; } }

        /// <summary>The first canonical URL, or null when the head declares none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? Canonical
        {
            get { return _canonicals.Count == 0 ? null : _canonicals[0]; }
        }

        /// <summary>Every canonical URL the head declares, in document order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<string> Canonicals { get { return _canonicals; } }

        /// <summary>The <c>meta name="description"</c> content, trimmed, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Description { get; }

        /// <summary>The <c>lang</c> attribute of the <c>&lt;html&gt;</c> element, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Lang { get; }

        /// <summary>True when the robots meta asks search engines not to index the page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool NoIndex
        {
            get { return Robots != null && Robots.IndexOf("noindex", StringComparison.OrdinalIgnoreCase) >= 0; }
        }

        /// <summary>The <c>meta name="robots"</c> content, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Robots { get; }

        /// <summary>Every meta tag in document order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<MetaTag> Tags { get { return _tags; } }

        /// <summary>The document title, trimmed, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Title { get; }

        /// <summary>Every non-empty document title, trimmed, in document order. More than one means the head declares the title twice.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Titles { get { return _titles; } }

        /// <summary>
        /// Returns the content of the first tag with this <c>property</c> attribute, for example <c>og:title</c>.
        /// </summary>
        /// <param name="property">The property name, compared case-insensitively.</param>
        /// <returns>The content, or null when no tag declares the property.</returns>
        public string? OpenGraph(string property)
        {
            if (property == null)
            {
                throw new ArgumentNullException(nameof(property));
            }
            for (int i = 0; i < _tags.Count; i++)
            {
                MetaTag tag = _tags[i];
                if (tag.Property != null && string.Equals(tag.Property, property, StringComparison.OrdinalIgnoreCase))
                {
                    return tag.Content;
                }
            }
            return null;
        }

        /// <summary>
        /// Parses the head of an HTML document. A null or empty document yields an empty head (every check then reports
        /// what is missing).
        /// </summary>
        /// <param name="html">The document markup.</param>
        /// <returns>The parsed head.</returns>
        public static MetaHead Parse(string? html)
        {
            List<string> canonicals = new List<string>();
            List<string> titles = new List<string>();
            List<MetaTag> tags = new List<MetaTag>();
            List<HreflangLink> alternates = new List<HreflangLink>();
            string? description = null;
            string? robots = null;
            string? lang = null;

            if (string.IsNullOrEmpty(html))
            {
                return new MetaHead(titles, null, null, null, canonicals, tags, alternates);
            }

            foreach (Match titleMatch in TitlePattern.Matches(html))
            {
                string text = CollapseWhitespace(Decode(titleMatch.Groups["text"].Value));
                if (text.Length > 0)
                {
                    titles.Add(text);
                }
            }

            Match langMatch = HtmlLangPattern.Match(html);
            if (langMatch.Success)
            {
                string value = langMatch.Groups["lang"].Value.Trim();
                lang = value.Length == 0 ? null : value;
            }

            foreach (GroupCollection groups in TagPattern.Matches(html).Select(match => match.Groups))
            {
                Dictionary<string, string> attributes = ParseAttributes(groups["attrs"].Value);
                string tagName = groups["tag"].Value;

                if (string.Equals(tagName, "meta", StringComparison.OrdinalIgnoreCase))
                {
                    AddMetaTag(attributes, tags, ref description, ref robots);
                }
                else
                {
                    AddLink(attributes, canonicals, alternates);
                }
            }

            if (description != null && description.Length == 0)
            {
                description = null;
            }

            return new MetaHead(titles, description, robots, lang, canonicals, tags, alternates);
        }

        /// <summary>
        /// Returns the content of the first tag with <c>name="twitter:..."</c>.
        /// </summary>
        /// <param name="name">The Twitter card name without the prefix, for example <c>card</c> or <c>title</c>.</param>
        /// <returns>The content, or null when no tag declares it.</returns>
        public string? Twitter(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            string wanted = "twitter:" + name;
            for (int i = 0; i < _tags.Count; i++)
            {
                MetaTag tag = _tags[i];
                if (tag.Name != null && string.Equals(tag.Name, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return tag.Content;
                }
            }
            return null;
        }

        private static void AddLink(Dictionary<string, string> attributes, List<string> canonicals, List<HreflangLink> alternates)
        {
            string? rel = Get(attributes, "rel");
            string? href = Get(attributes, "href");
            if (rel == null || href == null)
            {
                return;
            }
            if (HasToken(rel, "canonical"))
            {
                canonicals.Add(Decode(href).Trim());
            }
            else if (HasToken(rel, "alternate"))
            {
                string? hreflang = Get(attributes, "hreflang");
                if (hreflang != null && hreflang.Trim().Length > 0)
                {
                    alternates.Add(new HreflangLink(hreflang.Trim(), Decode(href).Trim()));
                }
            }
        }

        private static void AddMetaTag(Dictionary<string, string> attributes, List<MetaTag> tags, ref string? description, ref string? robots)
        {
            string? name = Get(attributes, "name");
            string? property = Get(attributes, "property");
            string? rawContent = Get(attributes, "content");
            string content = rawContent == null ? string.Empty : rawContent;
            string decoded = Decode(content);
            tags.Add(new MetaTag(name, property, decoded));

            if (name != null && string.Equals(name, "description", StringComparison.OrdinalIgnoreCase) && description == null)
            {
                description = CollapseWhitespace(decoded);
            }
            else if (name != null && string.Equals(name, "robots", StringComparison.OrdinalIgnoreCase) && robots == null)
            {
                robots = decoded.Trim();
            }
        }

        private static string CollapseWhitespace(string value)
        {
            return Regex.Replace(value, "\\s+", " ", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(2)).Trim();
        }

        private static string Decode(string value)
        {
            return value
                .Replace("&amp;", "&", StringComparison.Ordinal)
                .Replace("&lt;", "<", StringComparison.Ordinal)
                .Replace("&gt;", ">", StringComparison.Ordinal)
                .Replace("&quot;", "\"", StringComparison.Ordinal)
                .Replace("&#39;", "'", StringComparison.Ordinal)
                .Replace("&apos;", "'", StringComparison.Ordinal);
        }

        private static string? Get(Dictionary<string, string> attributes, string key)
        {
            return attributes.TryGetValue(key, out string? value) ? value : null;
        }

        private static bool HasToken(string value, string token)
        {
            string[] parts = value.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.Equals(parts[i], token, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static Dictionary<string, string> ParseAttributes(string text)
        {
            Dictionary<string, string> attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (GroupCollection groups in AttributePattern.Matches(text).Select(match => match.Groups))
            {
                string name = groups["name"].Value;
                if (!attributes.ContainsKey(name))
                {
                    attributes.Add(name, groups["value"].Value);
                }
            }
            return attributes;
        }
    }
}
