// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Writes the findings as a SARIF 2.1.0 log, so a code-scanning reader shows them beside the code. The shape is
    /// the minimal one: version, schema, one run, the driver, its rules and one result per finding.
    /// </summary>
    internal static class SarifReport
    {
        /// <summary>
        /// The SARIF version this writer produces.
        /// </summary>
        public const string AnalyzersSarifVersion = "2.1.0";

        private const string DriverName = "AnointedAutomation.Analyzers.Cli";

        private static readonly Uri InformationUri = new UriBuilder(Uri.UriSchemeHttps, "github.com")
        {
            Path = "AnointedAutomation/AnointedAutomation"
        }.Uri;

        private static readonly Uri SchemaUrl = new UriBuilder(Uri.UriSchemeHttps, "json.schemastore.org")
        {
            Path = "sarif-" + AnalyzersSarifVersion + ".json"
        }.Uri;

        /// <summary>
        /// Writes the findings as an indented SARIF log.
        /// </summary>
        /// <param name="findings">The findings, in run order.</param>
        /// <param name="rules">The descriptors of the selected rules.</param>
        /// <param name="toolVersion">The tool version.</param>
        /// <returns>The document.</returns>
        public static string Write(IReadOnlyList<Finding> findings, IReadOnlyList<DiagnosticDescriptor> rules, string toolVersion)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartObject();
                    json.WriteString("$schema", SchemaUrl.AbsoluteUri);
                    json.WriteString("version", AnalyzersSarifVersion);
                    json.WriteStartArray("runs");
                    json.WriteStartObject();
                    WriteDriver(json, rules, toolVersion);
                    json.WriteStartArray("results");
                    foreach (Finding finding in findings)
                    {
                        WriteResult(json, finding);
                    }

                    json.WriteEndArray();
                    json.WriteEndObject();
                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                return System.Text.Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        /// <summary>
        /// Maps a severity to the SARIF level.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <returns>error, warning or note.</returns>
        private static string Level(DiagnosticSeverity severity)
        {
            if (severity == DiagnosticSeverity.Error)
            {
                return "error";
            }

            if (severity == DiagnosticSeverity.Warning)
            {
                return "warning";
            }

            return "note";
        }

        /// <summary>
        /// Writes the tool block: the driver with its rules.
        /// </summary>
        /// <param name="json">The writer.</param>
        /// <param name="rules">The descriptors.</param>
        /// <param name="toolVersion">The tool version.</param>
        private static void WriteDriver(Utf8JsonWriter json, IReadOnlyList<DiagnosticDescriptor> rules, string toolVersion)
        {
            json.WriteStartObject("tool");
            json.WriteStartObject("driver");
            json.WriteString("name", DriverName);
            json.WriteString("version", toolVersion);
            json.WriteString("informationUri", InformationUri.AbsoluteUri);
            json.WriteStartArray("rules");
            foreach (DiagnosticDescriptor rule in rules)
            {
                json.WriteStartObject();
                json.WriteString("id", rule.Id);
                json.WriteStartObject("shortDescription");
                json.WriteString("text", rule.Title.ToString(System.Globalization.CultureInfo.InvariantCulture));
                json.WriteEndObject();
                if (!string.IsNullOrEmpty(rule.HelpLinkUri))
                {
                    json.WriteString("helpUri", rule.HelpLinkUri);
                }

                json.WriteStartObject("defaultConfiguration");
                json.WriteString("level", Level(rule.DefaultSeverity));
                json.WriteEndObject();
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
            json.WriteEndObject();
        }

        /// <summary>
        /// Writes one result: the rule, its level, the message and the location.
        /// </summary>
        /// <param name="json">The writer.</param>
        /// <param name="finding">The finding.</param>
        private static void WriteResult(Utf8JsonWriter json, Finding finding)
        {
            json.WriteStartObject();
            json.WriteString("ruleId", finding.RuleId);
            json.WriteString("level", Level(finding.severity));
            json.WriteStartObject("message");
            json.WriteString("text", finding.Message);
            json.WriteEndObject();
            if (finding.Path.Length > 0)
            {
                json.WriteStartArray("locations");
                json.WriteStartObject();
                json.WriteStartObject("physicalLocation");
                json.WriteStartObject("artifactLocation");
                json.WriteString("uri", finding.Path);
                json.WriteEndObject();
                if (finding.line > 0)
                {
                    json.WriteStartObject("region");
                    json.WriteNumber("startLine", finding.line);
                    if (finding.column > 0)
                    {
                        json.WriteNumber("startColumn", finding.column);
                    }

                    json.WriteEndObject();
                }

                json.WriteEndObject();
                json.WriteEndObject();
                json.WriteEndArray();
            }

            json.WriteEndObject();
        }
    }
}
