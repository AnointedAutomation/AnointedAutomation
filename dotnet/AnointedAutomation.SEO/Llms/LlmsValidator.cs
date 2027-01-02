// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Llms
{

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
            ArgumentNullException.ThrowIfNull(model);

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

            int linkCount = 0;
            for (int i = 0; i < sections.Count; i++)
            {
                linkCount += ValidateSection(sections[i], report);
            }

            if (linkCount == 0 && sections.Count > 0)
            {
                report.Add(new SeoFinding("llms.links.empty", SeoSeverity.Warning, "The model lists no pages at all."));
            }
            return report;
        }

        private static int ValidateSection(LlmsSection section, SeoReport report)
        {
            if (section.Links.Count == 0)
            {
                report.Add(new SeoFinding("llms.section.empty", SeoSeverity.Warning, "Section \"" + section.Title + "\" lists no links.", section.Title));
            }
            IReadOnlyList<LlmsLink> links = section.Links;
            for (int j = 0; j < links.Count; j++)
            {
                LlmsLink link = links[j];
                if (!IsAbsoluteUrl(link.Url))
                {
                    report.Add(new SeoFinding("llms.link.url", SeoSeverity.Error, "Link \"" + link.Name + "\" points at \"" + link.Url + "\", which is not an absolute http(s) URL.", link.Url));
                }
                if (link.Description == null)
                {
                    report.Add(new SeoFinding("llms.link.description", SeoSeverity.Info, "Link \"" + link.Name + "\" has no description.", link.Url));
                }
            }
            return links.Count;
        }
    }
}
