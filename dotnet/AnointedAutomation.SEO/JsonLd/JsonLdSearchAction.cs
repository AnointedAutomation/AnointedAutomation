// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>SearchAction</c> for the <c>WebSite</c> sitelinks search box. The target template is required
    /// and must contain <c>{search_term_string}</c>.
    /// </summary>
    public sealed class JsonLdSearchAction
    {
        /// <summary>Creates a search action.</summary>
        /// <param name="target">The search URL template, for example <c>https://example.com/search?q={search_term_string}</c>.</param>
        /// <exception cref="ArgumentException"><paramref name="target"/> is null or empty.</exception>
        public JsonLdSearchAction(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                throw new ArgumentException("A search action needs a target URL template.", nameof(target));
            }
            Target = target;
        }

        /// <summary>The search URL template.</summary>
        public string Target { get; }

        /// <summary>Validates the template.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (!Target.Contains("{search_term_string}", StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("jsonld.searchAction.template.invalid", SeoSeverity.Error, "The search target must contain the {search_term_string} placeholder.", Target));
            }
            if (!JsonLdRules.IsAbsoluteHttpUrl(Target.Replace("{search_term_string}", "test", StringComparison.Ordinal)))
            {
                report.Add(new SeoFinding("jsonld.searchAction.target.invalid", SeoSeverity.Warning, "The search target should be an absolute http(s) URL.", Target));
            }
            return report;
        }

        /// <summary>Writes the action's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "SearchAction";
            target["target"] = new JsonObject
            {
                ["@type"] = "EntryPoint",
                ["urlTemplate"] = Target
            };
            target["query-input"] = "required name=search_term_string";
        }
    }
}
