// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.Llms
{
    /// <summary>
    /// Renders a <see cref="LlmsSiteModel"/> to /llms.txt in the llmstxt.org shape: one H1 title, a blockquote
    /// summary, optional details, H2 sections and <c>- [name](url): description</c> lines. When
    /// <see cref="LlmsSiteModel.FullTextUrl"/> is set, the file links to /llms-full.txt.
    /// </summary>
    public static class LlmsTxtBuilder
    {
        /// <summary>Renders the concise /llms.txt.</summary>
        /// <param name="model">The site model to render.</param>
        /// <returns>The file contents, ending with a newline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public static string Build(LlmsSiteModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            StringBuilder builder = new StringBuilder(256);
            builder.Append("# ").Append(LlmsText.Inline(model.Title)).Append('\n');

            if (model.Summary != null)
            {
                builder.Append("\n> ").Append(LlmsText.Inline(model.Summary)).Append('\n');
            }
            if (model.Details != null)
            {
                builder.Append('\n').Append(LlmsText.Block(model.Details)).Append('\n');
            }
            if (model.FullTextUrl != null)
            {
                builder.Append("\nFull text: [llms-full.txt](").Append(LlmsText.Url(model.FullTextUrl)).Append(")\n");
            }

            IReadOnlyList<LlmsSection> sections = model.Sections;
            for (int i = 0; i < sections.Count; i++)
            {
                LlmsSection section = sections[i];
                builder.Append("\n## ").Append(LlmsText.Inline(section.Title)).Append('\n');
                if (section.Details != null)
                {
                    builder.Append('\n').Append(LlmsText.Block(section.Details)).Append('\n');
                }
                IReadOnlyList<LlmsLink> links = section.Links;
                for (int j = 0; j < links.Count; j++)
                {
                    builder.Append(LlmsText.Line(links[j]));
                }
            }

            return builder.ToString();
        }
    }

    /// <summary>
    /// Renders a <see cref="LlmsSiteModel"/> to /llms-full.txt: the same header and sections as /llms.txt, but every
    /// link and, when a link has <see cref="LlmsLink.Content"/>, that page text too, so an agent can read the whole
    /// site from one file.
    /// </summary>
    public static class LlmsFullTxtBuilder
    {
        /// <summary>Renders the full /llms-full.txt.</summary>
        /// <param name="model">The site model to render.</param>
        /// <returns>The file contents, ending with a newline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public static string Build(LlmsSiteModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            StringBuilder builder = new StringBuilder(1024);
            builder.Append("# ").Append(LlmsText.Inline(model.Title)).Append('\n');

            if (model.Summary != null)
            {
                builder.Append("\n> ").Append(LlmsText.Inline(model.Summary)).Append('\n');
            }
            if (model.Details != null)
            {
                builder.Append('\n').Append(LlmsText.Block(model.Details)).Append('\n');
            }

            IReadOnlyList<LlmsSection> sections = model.Sections;
            for (int i = 0; i < sections.Count; i++)
            {
                LlmsSection section = sections[i];
                builder.Append("\n## ").Append(LlmsText.Inline(section.Title)).Append('\n');
                if (section.Details != null)
                {
                    builder.Append('\n').Append(LlmsText.Block(section.Details)).Append('\n');
                }
                IReadOnlyList<LlmsLink> links = section.Links;
                for (int j = 0; j < links.Count; j++)
                {
                    LlmsLink link = links[j];
                    builder.Append(LlmsText.Line(link));
                    if (link.Content != null)
                    {
                        builder.Append('\n').Append(LlmsText.Indent(link.Content)).Append('\n');
                    }
                }
            }

            return builder.ToString();
        }
    }

    /// <summary>
    /// Renders a <see cref="LlmsSiteModel"/> to /llms.json, the machine-readable form of the same model: title,
    /// summary, details and sections of links.
    /// </summary>
    public static class LlmsJsonBuilder
    {

        /// <summary>Renders /llms.json.</summary>
        /// <param name="model">The site model to render.</param>
        /// <returns>The JSON document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public static string Build(LlmsSiteModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            StringBuilder builder = new StringBuilder(256);
            AppendHeader(builder, model);
            builder.Append(",\"sections\":[");
            AppendSections(builder, model.Sections);
            builder.Append("]}");
            return builder.ToString();
        }

        private static void AppendHeader(StringBuilder builder, LlmsSiteModel model)
        {
            builder.Append("{\"title\":\"").Append(LlmsText.Json(LlmsText.Inline(model.Title))).Append('"');
            if (model.Summary != null)
            {
                builder.Append(",\"summary\":\"").Append(LlmsText.Json(LlmsText.Inline(model.Summary))).Append('"');
            }
            if (model.Details != null)
            {
                builder.Append(",\"details\":\"").Append(LlmsText.Json(LlmsText.Block(model.Details))).Append('"');
            }
            if (model.FullTextUrl != null)
            {
                builder.Append(",\"fullTextUrl\":\"").Append(LlmsText.Json(model.FullTextUrl)).Append('"');
            }
        }

        private static void AppendLinks(StringBuilder builder, IReadOnlyList<LlmsLink> links)
        {
            for (int j = 0; j < links.Count; j++)
            {
                if (j > 0)
                {
                    builder.Append(',');
                }
                LlmsLink link = links[j];
                builder.Append("{\"name\":\"").Append(LlmsText.Json(LlmsText.Inline(link.Name))).Append('"');
                builder.Append(",\"url\":\"").Append(LlmsText.Json(link.Url)).Append('"');
                if (link.Description != null)
                {
                    builder.Append(",\"description\":\"").Append(LlmsText.Json(LlmsText.Inline(link.Description))).Append('"');
                }
                builder.Append('}');
            }
        }

        private static void AppendSections(StringBuilder builder, IReadOnlyList<LlmsSection> sections)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }
                LlmsSection section = sections[i];
                builder.Append("{\"title\":\"").Append(LlmsText.Json(LlmsText.Inline(section.Title))).Append('"');
                if (section.Details != null)
                {
                    builder.Append(",\"details\":\"").Append(LlmsText.Json(LlmsText.Block(section.Details))).Append('"');
                }
                builder.Append(",\"links\":[");
                AppendLinks(builder, section.Links);
                builder.Append("]}");
            }
        }

    }

    /// <summary>
    /// Validates a <see cref="LlmsSiteModel"/>: every link and the full text URL must be absolute, sections need a
    /// title and a model with no links has nothing for an agent to read. The title itself is required by the
    /// <see cref="LlmsSiteModel"/> constructor.
    /// </summary>
    public static class LlmsValidator
    {

        /// <summary>Validates a site model.</summary>
        /// <param name="model">The site model to validate.</param>
        /// <returns>The findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public static SeoReport Validate(LlmsSiteModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            SeoReport report = new SeoReport();
            if (model.FullTextUrl != null && !IsAbsoluteUrl(model.FullTextUrl))
            {
                report.Add(new SeoFinding("llms.full-text.url", SeoSeverity.Error, "The full text URL \"" + model.FullTextUrl + "\" is not an absolute http(s) URL."));
            }
            if (model.Summary == null)
            {
                report.Add(new SeoFinding("llms.summary.missing", SeoSeverity.Info, "The model has no summary blockquote; llmstxt.org recommends one."));
            }

            IReadOnlyList<LlmsSection> sections = model.Sections;
            if (sections.Count == 0)
            {
                report.Add(new SeoFinding("llms.sections.empty", SeoSeverity.Warning, "The model has no sections, so llms.txt would list no pages."));
            }

            int linkCount = ValidateSections(report, sections);
            if (linkCount == 0 && sections.Count > 0)
            {
                report.Add(new SeoFinding("llms.links.empty", SeoSeverity.Warning, "The model lists no pages at all."));
            }
            return report;
        }

        private static bool IsAbsoluteUrl(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static void ValidateLink(SeoReport report, LlmsLink link)
        {
            if (!IsAbsoluteUrl(link.Url))
            {
                report.Add(new SeoFinding("llms.link.url", SeoSeverity.Error, "Link \"" + link.Name + "\" points at \"" + link.Url + "\", which is not an absolute http(s) URL.", link.Url));
            }
            if (link.Description == null)
            {
                report.Add(new SeoFinding("llms.link.description", SeoSeverity.Info, "Link \"" + link.Name + "\" has no description.", link.Url));
            }
        }

        private static int ValidateSections(SeoReport report, IReadOnlyList<LlmsSection> sections)
        {
            int linkCount = 0;
            for (int i = 0; i < sections.Count; i++)
            {
                LlmsSection section = sections[i];
                if (section.Links.Count == 0)
                {
                    report.Add(new SeoFinding("llms.section.empty", SeoSeverity.Warning, "Section \"" + section.Title + "\" lists no links.", section.Title));
                }
                IReadOnlyList<LlmsLink> links = section.Links;
                for (int j = 0; j < links.Count; j++)
                {
                    linkCount++;
                    ValidateLink(report, links[j]);
                }
            }
            return linkCount;
        }

    }

    /// <summary>Formatting helpers shared by the llms builders.</summary>
    internal static class LlmsText
    {
        private static readonly Regex Whitespace = new Regex("\\s+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        internal static string Block(string value)
        {
            string[] lines = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(lines[i].TrimEnd());
            }
            return builder.ToString().Trim();
        }

        internal static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");
        }

        internal static string Indent(string value)
        {
            string[] lines = Block(value).Split('\n');
            StringBuilder builder = new StringBuilder(value.Length + (lines.Length * 4));
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(lines[i].Length == 0 ? string.Empty : "    " + lines[i]);
            }
            return builder.ToString();
        }

        internal static string Inline(string value)
        {
            return Whitespace.Replace(value, " ").Trim();
        }

        internal static string Json(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        internal static string Line(LlmsLink link)
        {
            StringBuilder builder = new StringBuilder(64);
            builder.Append("- [").Append(Escape(Inline(link.Name))).Append("](").Append(Url(link.Url)).Append(')');
            if (link.Description != null)
            {
                builder.Append(": ").Append(Inline(link.Description));
            }
            builder.Append('\n');
            return builder.ToString();
        }

        internal static string Url(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsWhiteSpace(c) || c == '(' || c == ')')
                {
                    return "<" + value + ">";
                }
            }
            return value;
        }
    }
}
