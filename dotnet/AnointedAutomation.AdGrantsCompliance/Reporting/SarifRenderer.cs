// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.AdGrantsCompliance.Reporting
{
    /// <summary>
    /// Writes a report as a SARIF 2.1.0 log, so the findings of a monthly check can be uploaded to code scanning. The
    /// log names the tool <c>adgrants-lint</c>, lists one rule entry per rule that ran and one result per finding with
    /// its level, its message and its fingerprint. The output uses LF line endings and ends with one newline.
    /// </summary>
    public static class SarifRenderer
    {

        /// <summary>The tool name the log reports.</summary>
        private const string DriverName = "adgrants-lint";

        /// <summary>The information address the log reports.</summary>
        private static readonly string InformationUri = new UriBuilder(
            Uri.UriSchemeHttps,
            "github.com") { Path = "/AnointedAutomation/AnointedAutomation" }.Uri.AbsoluteUri;

        /// <summary>The schema every SARIF 2.1.0 log names.</summary>
        private static readonly string SchemaUrl = new UriBuilder(
            Uri.UriSchemeHttps,
            "json.schemastore.org") { Path = "/sarif-2.1.0.json" }.Uri.AbsoluteUri;

        /// <summary>Renders the report as a SARIF 2.1.0 log.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <param name="rules">The rules that ran. Not null.</param>
        /// <returns>The SARIF log as indented JSON.</returns>
        /// <exception cref="ArgumentNullException">The report or the rule list is null.</exception>
        /// <exception cref="ArgumentException">A finding carries a severity the log cannot name.</exception>
        public static string Render(ComplianceReport report, IReadOnlyList<AdGrantsRule> rules)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            JsonWriterOptions options = new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                NewLine = "\n",
            };
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    writer.WriteStartObject();
                    writer.WriteString("version", "2.1.0");
                    writer.WriteString("$schema", SchemaUrl);
                    writer.WriteStartArray("runs");
                    writer.WriteStartObject();
                    writer.WriteStartObject("tool");
                    writer.WriteStartObject("driver");
                    writer.WriteString("name", DriverName);
                    writer.WriteString("informationUri", InformationUri);
                    writer.WriteStartArray("rules");
                    for (int i = 0; i < rules.Count; i++)
                    {
                        writer.WriteStartObject();
                        writer.WriteString("id", rules[i].Id);
                        writer.WriteString("name", rules[i].Title);
                        writer.WriteString("helpUri", rules[i].Source.Url);
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                    writer.WriteEndObject();
                    writer.WriteStartArray("results");
                    for (int i = 0; i < report.Findings.Count; i++)
                    {
                        WriteResult(writer, report.Findings[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        /// <summary>Names the kind of entity a rule reports on, for the logical location of the result.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>campaign, adGroup, keyword, month or account.</returns>
        private static string Kind(string ruleId)
        {
            if (string.Equals(ruleId, "ctr.monthly-below-5", StringComparison.Ordinal)
                || string.Equals(ruleId, "ctr.two-consecutive-months", StringComparison.Ordinal)
                || string.Equals(ruleId, "conversion.zero-month", StringComparison.Ordinal))
            {
                return "month";
            }
            if (string.Equals(ruleId, "quality-score", StringComparison.Ordinal)
                || string.Equals(ruleId, "single-word-keyword", StringComparison.Ordinal))
            {
                return "keyword";
            }
            if (string.Equals(ruleId, "geo-targeting", StringComparison.Ordinal)
                || string.Equals(ruleId, "structure.ad-groups-per-campaign", StringComparison.Ordinal))
            {
                return "campaign";
            }
            if (string.Equals(ruleId, "structure.ads-per-ad-group", StringComparison.Ordinal))
            {
                return "adGroup";
            }

            return "account";
        }

        /// <summary>Maps a severity to the SARIF level.</summary>
        /// <param name="severity">The severity.</param>
        /// <returns>error, warning or note.</returns>
        /// <exception cref="ArgumentException">The severity is not one a finding can carry.</exception>
        private static string Level(AdGrantSeverity severity)
        {
            if (severity == AdGrantSeverity.Error)
            {
                return "error";
            }
            if (severity == AdGrantSeverity.Warning)
            {
                return "warning";
            }
            if (severity == AdGrantSeverity.Info)
            {
                return "note";
            }

            throw new ArgumentException("A finding has a severity a SARIF log can name.", nameof(severity));
        }

        /// <summary>Writes one finding as a SARIF result.</summary>
        /// <param name="writer">The log being written.</param>
        /// <param name="finding">The finding.</param>
        /// <exception cref="ArgumentException">The finding carries a severity the log cannot name.</exception>
        private static void WriteResult(Utf8JsonWriter writer, AdGrantsFinding finding)
        {
            string subject = "account";
            if (finding.Subject != null)
            {
                subject = finding.Subject;
            }

            writer.WriteStartObject();
            writer.WriteString("ruleId", finding.RuleId);
            writer.WriteString("level", Level(finding.severity));
            writer.WriteStartObject("message");
            writer.WriteString("text", finding.Message);
            writer.WriteEndObject();
            writer.WriteStartObject("partialFingerprints");
            writer.WriteString("primary", Baseline.FingerprintOf(finding));
            writer.WriteEndObject();
            writer.WriteStartArray("locations");
            writer.WriteStartObject();
            writer.WriteStartArray("logicalLocations");
            writer.WriteStartObject();
            writer.WriteString("name", subject);
            writer.WriteString("kind", Kind(finding.RuleId));
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
    }
}
