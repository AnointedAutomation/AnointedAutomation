// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.A11yAudit.Report
{
    /// <summary>
    /// Writes a run as SARIF 2.1.0, so GitHub code scanning and any other SARIF reader shows the findings beside the
    /// code review. A critical or serious finding is an error, moderate a warning and minor a note, and findings that
    /// need review are notes so they never block a build.
    /// </summary>
    public static class A11ySarifExport
    {
        /// <summary>The SARIF version this writer produces.</summary>
        public const string SarifVersion = "2.1.0";

        /// <summary>Writes a run as SARIF JSON.</summary>
        /// <param name="site">The run to write. Not null.</param>
        /// <returns>The SARIF document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static string Write(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            IReadOnlyList<A11yFinding> findings = A11yFindings.All(site);
            SortedDictionary<string, A11yRule?> rules = new SortedDictionary<string, A11yRule?>(StringComparer.Ordinal);
            for (int i = 0; i < findings.Count; i++)
            {
                string ruleId = findings[i].RuleId;
                if (!rules.ContainsKey(ruleId))
                {
                    rules.Add(ruleId, TryFindRule(ruleId));
                }
            }

            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartObject();
                    json.WriteString("$schema", "https://json.schemastore.org/sarif-2.1.0.json");
                    json.WriteString("version", SarifVersion);
                    json.WriteStartArray("runs");
                    json.WriteStartObject();

                    json.WriteStartObject("tool");
                    json.WriteStartObject("driver");
                    json.WriteString("name", "AnointedAutomation.A11yAudit");
                    json.WriteString("informationUri", "https://github.com/AnointedAutomation/AnointedAutomation");
                    json.WriteString("semanticVersion", "1.0.0");
                    json.WriteStartArray("rules");
                    foreach (KeyValuePair<string, A11yRule?> entry in rules)
                    {
                        WriteRule(json, entry.Key, entry.Value);
                    }
                    json.WriteEndArray();
                    json.WriteEndObject();
                    json.WriteEndObject();

                    json.WriteStartArray("results");
                    for (int i = 0; i < findings.Count; i++)
                    {
                        WriteResult(json, findings[i]);
                    }
                    json.WriteEndArray();

                    json.WriteEndObject();
                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                return System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Writes one SARIF rule, with its criterion, level and help page when the kit knows it.</summary>
        /// <param name="json">The writer.</param>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="rule">The rule, or null for an imported axe rule.</param>
        private static void WriteRule(Utf8JsonWriter json, string ruleId, A11yRule? rule)
        {
            json.WriteStartObject();
            json.WriteString("id", ruleId);
            json.WriteStartObject("shortDescription");
            json.WriteString("text", rule == null ? "Imported axe-core rule " + ruleId : rule.Help);
            json.WriteEndObject();
            if (rule != null)
            {
                json.WriteStartObject("help");
                json.WriteString("text", rule.Help);
                json.WriteEndObject();
                json.WriteString("helpUri", rule.HelpUrl);
                json.WriteStartObject("properties");
                json.WriteString("wcagLevel", rule.level.ToString());
                json.WriteStartArray("wcagCriteria");
                for (int i = 0; i < rule.Criteria.Count; i++)
                {
                    json.WriteStringValue(rule.Criteria[i]);
                }
                json.WriteEndArray();
                json.WriteEndObject();
            }
            json.WriteEndObject();
        }

        /// <summary>Writes one SARIF result for a finding.</summary>
        /// <param name="json">The writer.</param>
        /// <param name="finding">The finding.</param>
        private static void WriteResult(Utf8JsonWriter json, A11yFinding finding)
        {
            json.WriteStartObject();
            json.WriteString("ruleId", finding.RuleId);
            json.WriteString("level", Level(finding));
            json.WriteStartObject("message");
            json.WriteString("text", finding.Message);
            json.WriteEndObject();

            json.WriteStartArray("locations");
            json.WriteStartObject();
            json.WriteStartObject("physicalLocation");
            json.WriteStartObject("artifactLocation");
            json.WriteString("uri", finding.PageUrl);
            json.WriteEndObject();
            json.WriteStartObject("region");
            json.WriteNumber("startLine", finding.line);
            json.WriteNumber("startColumn", finding.column);
            json.WriteEndObject();
            json.WriteEndObject();
            json.WriteEndObject();
            json.WriteEndArray();

            json.WriteStartObject("properties");
            json.WriteString("impact", finding.impact.ToString().ToLowerInvariant());
            json.WriteString("status", finding.status.ToString());
            json.WriteString("source", finding.source.ToString());
            json.WriteString("elementPath", finding.Path);
            json.WriteString("snippet", finding.Snippet);
            json.WriteEndObject();
            json.WriteEndObject();
        }

        /// <summary>Maps a finding to a SARIF level.</summary>
        /// <param name="finding">The finding.</param>
        /// <returns>error, warning or note.</returns>
        private static string Level(A11yFinding finding)
        {
            if (finding.status == A11yStatus.NeedsReview)
            {
                return "note";
            }

            switch (finding.impact)
            {
                case A11yImpact.Critical:
                case A11yImpact.Serious:
                    return "error";
                case A11yImpact.Moderate:
                    return "warning";
                default:
                    return "note";
            }
        }

        /// <summary>Finds a rule of the kit by id, or null for an imported axe rule.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The rule, or null.</returns>
        private static A11yRule? TryFindRule(string ruleId)
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Id, ruleId, StringComparison.Ordinal))
                {
                    return rules[i];
                }
            }

            return null;
        }
    }
}
