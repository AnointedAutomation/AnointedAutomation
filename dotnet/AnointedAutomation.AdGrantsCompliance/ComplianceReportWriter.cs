// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Writes a report as plain text for a person or as JSON for another program. Every finding line carries its policy
    /// source URL and the date that page was checked, and an unconfirmed rule says so. The output uses LF line endings
    /// and ends with one newline, so the same report gives the same bytes on every machine.
    /// </summary>
    public static class ComplianceReportWriter
    {
        /// <summary>Writes the report as plain text.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <returns>The text, with a header, the counts, the findings and the policy sources.</returns>
        /// <exception cref="ArgumentNullException">The report is null.</exception>
        public static string ToText(ComplianceReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            StringBuilder builder = new StringBuilder();
            builder.Append("Google Ad Grants compliance report").Append('\n');
            builder.Append(new string('=', 34)).Append('\n').Append('\n');
            builder.Append("Result: ").Append(report.Passed ? "PASS" : "FAIL").Append('\n');
            builder.Append("Errors: ").Append(Number(report.errorCount)).Append('\n');
            builder.Append("Warnings: ").Append(Number(report.warningCount)).Append('\n');
            builder.Append("Info: ").Append(Number(report.infoCount)).Append('\n');

            builder.Append('\n').Append("Findings").Append('\n');
            builder.Append(new string('-', 8)).Append('\n');
            if (report.Findings.Count == 0)
            {
                builder.Append("None. The export follows every rule this kit checks.").Append('\n');
            }
            else
            {
                for (int i = 0; i < report.Findings.Count; i++)
                {
                    AdGrantsFinding finding = report.Findings[i];
                    builder.Append(finding.ToString());
                    if (finding.confidence == FindingConfidence.Unconfirmed)
                    {
                        builder.Append(" [unconfirmed wording]");
                    }
                    builder.Append('\n');
                    builder.Append("    Source: ").Append(finding.Source.ToString()).Append('\n');
                }
            }

            builder.Append('\n').Append("Policy sources").Append('\n');
            builder.Append(new string('-', 14)).Append('\n');
            for (int i = 0; i < PolicySources.All.Count; i++)
            {
                PolicySource source = PolicySources.All[i];
                builder.Append(source.Id).Append(": ").Append(source.ToString()).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>Writes the report as JSON in a fixed order.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <returns>The JSON text.</returns>
        /// <exception cref="ArgumentNullException">The report is null.</exception>
        public static string ToJson(ComplianceReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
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
                    writer.WriteBoolean("passed", report.Passed);
                    writer.WriteStartObject("counts");
                    writer.WriteNumber("error", report.errorCount);
                    writer.WriteNumber("warning", report.warningCount);
                    writer.WriteNumber("info", report.infoCount);
                    writer.WriteEndObject();
                    writer.WriteStartArray("findings");
                    for (int i = 0; i < report.Findings.Count; i++)
                    {
                        WriteFinding(writer, report.Findings[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteStartArray("policySources");
                    for (int i = 0; i < PolicySources.All.Count; i++)
                    {
                        PolicySource source = PolicySources.All[i];
                        writer.WriteStartObject();
                        writer.WriteString("id", source.Id);
                        writer.WriteString("title", source.Title);
                        writer.WriteString("url", source.Url);
                        writer.WriteString("verifiedOn", source.verifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        private static void WriteFinding(Utf8JsonWriter writer, AdGrantsFinding finding)
        {
            writer.WriteStartObject();
            writer.WriteString("ruleId", finding.RuleId);
            writer.WriteString("severity", finding.severity.ToString());
            writer.WriteString("confidence", finding.confidence.ToString());
            writer.WriteString("message", finding.Message);
            if (finding.Subject == null)
            {
                writer.WriteNull("subject");
            }
            else
            {
                writer.WriteString("subject", finding.Subject);
            }
            writer.WriteString("sourceUrl", finding.SourceUrl);
            writer.WriteString("verifiedOn", finding.verifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            writer.WriteEndObject();
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
