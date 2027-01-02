// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Llms
{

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
            builder.Append("# ").Append(InlineText.Collapse(model.Title)).Append('\n');

            if (model.Summary != null)
            {
                builder.Append("\n> ").Append(InlineText.Collapse(model.Summary)).Append('\n');
            }
            if (model.Details != null)
            {
                builder.Append('\n').Append(LlmsText.Block(model.Details)).Append('\n');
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
}
