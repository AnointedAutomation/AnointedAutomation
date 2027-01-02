// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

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
            builder.Append("# ").Append(InlineText.Collapse(model.Title)).Append('\n');

            if (model.Summary != null)
            {
                builder.Append("\n> ").Append(InlineText.Collapse(model.Summary)).Append('\n');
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
                builder.Append("\n## ").Append(InlineText.Collapse(section.Title)).Append('\n');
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
}
