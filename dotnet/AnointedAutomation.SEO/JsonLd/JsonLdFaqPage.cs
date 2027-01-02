// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>FAQPage</c>. At least one question is required and has no default.
    /// </summary>
    public sealed class JsonLdFaqPage : JsonLdNode
    {
        /// <summary>Creates an FAQ page.</summary>
        /// <param name="questions">The questions and answers. Not null or empty.</param>
        /// <exception cref="ArgumentException">No question is supplied.</exception>
        public JsonLdFaqPage(IEnumerable<JsonLdQuestion> questions)
            : base("FAQPage")
        {
            if (questions == null)
            {
                throw new ArgumentException("An FAQ page needs questions.", nameof(questions));
            }
            List<JsonLdQuestion> list = new List<JsonLdQuestion>(questions);
            if (list.Count == 0)
            {
                throw new ArgumentException("An FAQ page needs at least one question.", nameof(questions));
            }
            Questions = list;
        }

        /// <summary>The questions and answers.</summary>
        public IReadOnlyList<JsonLdQuestion> Questions { get; }

        /// <summary>Warns about duplicate questions.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Questions.Count; i++)
            {
                if (!seen.Add(Questions[i].Name.Trim()))
                {
                    report.Add(new SeoFinding("jsonld.faq.duplicate", SeoSeverity.Warning, "The same question appears more than once.", Questions[i].Name));
                }
            }
        }

        /// <summary>Writes the questions, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            JsonArray array = new JsonArray();
            for (int i = 0; i < Questions.Count; i++)
            {
                JsonObject question = new JsonObject();
                Questions[i].WriteTo(question);
                array.Add(question);
            }
            properties["mainEntity"] = array;
        }
    }
}
