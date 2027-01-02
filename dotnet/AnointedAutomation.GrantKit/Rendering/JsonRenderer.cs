// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// Renders a report as JSON in a fixed order, for another program to read: the template, every section and field,
    /// then the summary counts, the answers used and the findings. A missing field has <c>"text": null</c>. The output
    /// uses LF line endings and ends with one newline, so it is byte identical on every run.
    /// </summary>
    public sealed class JsonRenderer : IReportRenderer
    {

        private const string AaDuplicateLiteral1 = "answerId";
        private const string AaDuplicateLiteral2 = "fieldId";
        /// <summary>Creates a JSON renderer.</summary>
        public JsonRenderer()
        {
        }

        /// <summary>Renders the report as JSON.</summary>
        /// <param name="template">The template the report was made from. Not null.</param>
        /// <param name="report">The mapped report. Not null, and its template id must match the template.</param>
        /// <returns>The JSON text.</returns>
        /// <exception cref="System.ArgumentNullException">The template or the report is null.</exception>
        /// <exception cref="System.ArgumentException">The report names another template, or a field the template does not have.</exception>
        public string Render(ReportTemplate template, MappedReport report)
        {
            ReportSummary summary = ReportSummary.Build(template, report);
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
                    writer.WriteString("templateId", template.Id);
                    writer.WriteString("templateName", template.Name);
                    writer.WriteStartArray("sections");
                    for (int i = 0; i < template.Sections.Count; i++)
                    {
                        WriteSection(writer, template.Sections[i], summary);
                    }
                    writer.WriteEndArray();
                    WriteSummary(writer, summary);
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        private static void WriteField(Utf8JsonWriter writer, TemplateField field, ReportSummary summary)
        {
            MappedField? value = ReportText.FieldOf(summary, field.Id);
            writer.WriteStartObject();
            writer.WriteString("id", field.Id);
            writer.WriteString("label", field.Label);
            if (value == null || value.Text == null)
            {
                writer.WriteNull("text");
            }
            else
            {
                writer.WriteString("text", value.Text);
            }
            writer.WriteNumber("count", ReportSummary.CountOf(value, field.Limit));
            if (field.Limit == null)
            {
                writer.WriteNull("limit");
            }
            else
            {
                writer.WriteStartObject("limit");
                writer.WriteNumber("max", field.Limit.max);
                writer.WriteString("unit", ReportSummary.UnitName(field.Limit.unit));
                writer.WriteEndObject();
            }
            if (value == null || value.AnswerId == null)
            {
                writer.WriteNull(AaDuplicateLiteral1);
            }
            else
            {
                writer.WriteString(AaDuplicateLiteral1, value.AnswerId);
            }
            if (value == null || value.answerVersion == null)
            {
                writer.WriteNull("answerVersion");
            }
            else
            {
                writer.WriteNumber("answerVersion", value.answerVersion.Value);
            }
            writer.WriteEndObject();
        }

        private static void WriteSection(Utf8JsonWriter writer, TemplateSection section, ReportSummary summary)
        {
            writer.WriteStartObject();
            writer.WriteString("id", section.Id);
            writer.WriteString("title", section.Title);
            writer.WriteStartArray("fields");
            for (int i = 0; i < section.Fields.Count; i++)
            {
                WriteField(writer, section.Fields[i], summary);
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteSummary(Utf8JsonWriter writer, ReportSummary summary)
        {
            writer.WriteStartObject("summary");
            writer.WriteNumber("filled", summary.filled);
            writer.WriteNumber("missing", summary.missing);
            writer.WriteNumber("overLimit", summary.overLimit);
            writer.WriteStartArray("answersUsed");
            for (int i = 0; i < summary.AnswersUsed.Count; i++)
            {
                SummaryAnswerUse row = summary.AnswersUsed[i];
                writer.WriteStartObject();
                writer.WriteString(AaDuplicateLiteral2, row.FieldId);
                writer.WriteString(AaDuplicateLiteral1, row.AnswerId);
                writer.WriteNumber("version", row.version);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteStartArray("findings");
            for (int i = 0; i < summary.Findings.Count; i++)
            {
                MappingFinding finding = summary.Findings[i];
                writer.WriteStartObject();
                writer.WriteString("code", finding.Code);
                writer.WriteString("severity", finding.severity.ToString());
                writer.WriteString("message", finding.Message);
                if (finding.FieldId == null)
                {
                    writer.WriteNull(AaDuplicateLiteral2);
                }
                else
                {
                    writer.WriteString(AaDuplicateLiteral2, finding.FieldId);
                }
                if (finding.Path == null)
                {
                    writer.WriteNull("path");
                }
                else
                {
                    writer.WriteString("path", finding.Path);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
    }
}
