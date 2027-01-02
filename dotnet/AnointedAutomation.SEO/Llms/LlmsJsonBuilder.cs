// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Llms
{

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
            ArgumentNullException.ThrowIfNull(model);

            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\"title\":\"").Append(LlmsText.Json(InlineText.Collapse(model.Title))).Append('"');
            if (model.Summary != null)
            {
                builder.Append(",\"summary\":\"").Append(LlmsText.Json(InlineText.Collapse(model.Summary))).Append('"');
            }
            if (model.Details != null)
            {
                builder.Append(",\"details\":\"").Append(LlmsText.Json(LlmsText.Block(model.Details))).Append('"');
            }
            if (model.FullTextUrl != null)
            {
                builder.Append(",\"fullTextUrl\":\"").Append(LlmsText.Json(model.FullTextUrl)).Append('"');
            }

            builder.Append(",\"sections\":[");
            IReadOnlyList<LlmsSection> sections = model.Sections;
            for (int i = 0; i < sections.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }
                AppendSection(builder, sections[i]);
            }
            builder.Append("]}");
            return builder.ToString();
        }

        private static void AppendSection(StringBuilder builder, LlmsSection section)
        {
            builder.Append("{\"title\":\"").Append(LlmsText.Json(InlineText.Collapse(section.Title))).Append('"');
            if (section.Details != null)
            {
                builder.Append(",\"details\":\"").Append(LlmsText.Json(LlmsText.Block(section.Details))).Append('"');
            }
            builder.Append(",\"links\":[");
            IReadOnlyList<LlmsLink> links = section.Links;
            for (int j = 0; j < links.Count; j++)
            {
                if (j > 0)
                {
                    builder.Append(',');
                }
                LlmsLink link = links[j];
                builder.Append("{\"name\":\"").Append(LlmsText.Json(InlineText.Collapse(link.Name))).Append('"');
                builder.Append(",\"url\":\"").Append(LlmsText.Json(link.Url)).Append('"');
                if (link.Description != null)
                {
                    builder.Append(",\"description\":\"").Append(LlmsText.Json(InlineText.Collapse(link.Description))).Append('"');
                }
                builder.Append('}');
            }
            builder.Append("]}");
        }
    }
}
