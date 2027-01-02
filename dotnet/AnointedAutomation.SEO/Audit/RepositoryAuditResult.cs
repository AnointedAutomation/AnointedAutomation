// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.Audit
{

    /// <summary>The offline audit's answer: the routes found, the scored report and the files it looked for.</summary>
    public sealed class RepositoryAuditResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="root">The audited repository root.</param>
        /// <param name="endpoints">The public endpoints found.</param>
        /// <param name="report">The findings, scored.</param>
        /// <param name="resources">The agent-facing files the audit looked for.</param>
        public RepositoryAuditResult(string root, IReadOnlyList<PublicEndpoint> endpoints, SeoReport report, IReadOnlyList<RepositoryResource> resources)
        {
            Root = root;
            Endpoints = endpoints;
            Report = report;
            Resources = resources;
        }

        /// <summary>The public endpoints found.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<PublicEndpoint> Endpoints { get; }

        /// <summary>The findings, scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public SeoReport Report { get; }

        /// <summary>The agent-facing files the audit looked for.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<RepositoryResource> Resources { get; }

        /// <summary>The audited repository root.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Root { get; }

        /// <summary>Renders the audit as JSON: root, score, endpoints, findings and resources.</summary>
        /// <returns>The JSON document.</returns>
        public string ToJson()
        {
            List<object> endpoints = new List<object>();
            for (int i = 0; i < Endpoints.Count; i++)
            {
                PublicEndpoint endpoint = Endpoints[i];
                endpoints.Add(new { path = endpoint.Path, kind = endpoint.Kind, file = endpoint.File, framework = endpoint.Framework });
            }
            List<object> resources = new List<object>();
            for (int i = 0; i < Resources.Count; i++)
            {
                resources.Add(new { path = Resources[i].Path, file = Resources[i].File, found = Resources[i].Found });
            }
            List<object> findings = new List<object>();
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                SeoFinding finding = Report.Findings[i];
                findings.Add(new { code = finding.Code, severity = finding.Severity.ToString(), message = finding.Message, page = finding.Page });
            }
            return JsonSerializer.Serialize(new
            {
                root = Root,
                passed = Report.Passed,
                score = Report.Score,
                errors = Report.ErrorCount,
                warnings = Report.WarningCount,
                info = Report.InfoCount,
                endpoints,
                findings,
                resources,
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Renders the endpoints, findings and resources as readable text.</summary>
        /// <returns>The report.</returns>
        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("SEO code audit " + Root + ": " + Report.Score + "/100 (" + (Report.Passed ? "passed" : "failed") + ")");
            text.AppendLine("Endpoints:");
            for (int i = 0; i < Endpoints.Count; i++)
            {
                PublicEndpoint endpoint = Endpoints[i];
                text.AppendLine("  " + endpoint.Kind.PadRight(5) + " " + endpoint.Path + "  " + endpoint.File + " (" + endpoint.Framework + ")");
            }
            if (Endpoints.Count == 0)
            {
                text.AppendLine("  (none found)");
            }
            text.AppendLine("Findings:");
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                text.AppendLine("  " + Report.Findings[i].ToString());
            }
            text.AppendLine("Resources:");
            for (int i = 0; i < Resources.Count; i++)
            {
                RepositoryResource resource = Resources[i];
                text.AppendLine("  " + resource.Path + " -> " + (resource.Found ? resource.File : "(missing)"));
            }
            return text.ToString();
        }
    }
}
