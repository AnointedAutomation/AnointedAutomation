// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The result of one mapping run: when it ran, a row per template field, in template order, and every finding the
    /// run reported. A missing field and an over-limit field are normal outcomes, never exceptions.
    /// </summary>
    public sealed class MappedReport
    {
        /// <summary>Creates a mapped report.</summary>
        /// <param name="TemplateId">The template the report was made from, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="mappedAt">When the run happened, from the injected clock.</param>
        /// <param name="Fields">The mapped fields. Not null, with one id at most.</param>
        /// <param name="Findings">The findings of the run, in the order the run reported them. Not null.</param>
        /// <exception cref="ArgumentException">An id is invalid, a field or finding is null, or a field id repeats.</exception>
        public MappedReport(
            string TemplateId,
            DateTimeOffset mappedAt,
            IReadOnlyList<MappedField> Fields,
            IReadOnlyList<MappingFinding> Findings)
        {
            if (TemplateId == null)
            {
                throw new ArgumentNullException(nameof(TemplateId));
            }
            if (!IdRules.IsValid(TemplateId))
            {
                throw new ArgumentException(
                    "Mapped report template id '" + TemplateId + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (Fields == null)
            {
                throw new ArgumentNullException(nameof(Fields));
            }
            if (Findings == null)
            {
                throw new ArgumentNullException(nameof(Findings));
            }

            List<MappedField> fieldCopy = new List<MappedField>(Fields.Count);
            HashSet<string> fieldIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Fields.Count; i++)
            {
                MappedField field = Fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A mapped field must not be null.", nameof(Fields));
                }
                if (!fieldIds.Add(field.FieldId))
                {
                    throw new ArgumentException(
                        "Mapped field id '" + field.FieldId + "' appears more than once.", nameof(Fields));
                }
                fieldCopy.Add(field);
            }

            List<MappingFinding> findingCopy = new List<MappingFinding>(Findings.Count);
            for (int i = 0; i < Findings.Count; i++)
            {
                MappingFinding finding = Findings[i];
                if (finding == null)
                {
                    throw new ArgumentException("A finding must not be null.", nameof(Findings));
                }
                findingCopy.Add(finding);
            }

            this.TemplateId = TemplateId;
            this.mappedAt = mappedAt;
            this.Fields = fieldCopy.AsReadOnly();
            this.Findings = findingCopy.AsReadOnly();
        }

        /// <summary>The mapped fields, in template order.</summary>
        public IReadOnlyList<MappedField> Fields { get; }

        /// <summary>The findings of the run, in the order the run reported them.</summary>
        public IReadOnlyList<MappingFinding> Findings { get; }

        /// <summary>When the run happened, from the injected clock.</summary>
        public DateTimeOffset mappedAt { get; }

        /// <summary>The template the report was made from.</summary>
        public string TemplateId { get; }

        /// <summary>
        /// Writes the report as JSON in a fixed order: the template id, when the run happened, every field and every
        /// finding. The same inputs and the same clock give the same bytes on every run.
        /// </summary>
        /// <returns>The JSON text, with LF line endings.</returns>
        public string ToJson()
        {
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
                    writer.WriteString("templateId", TemplateId);
                    writer.WriteString("mappedAt", mappedAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
                    writer.WriteStartArray("fields");
                    for (int i = 0; i < Fields.Count; i++)
                    {
                        WriteField(writer, Fields[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteStartArray("findings");
                    for (int i = 0; i < Findings.Count; i++)
                    {
                        WriteFinding(writer, Findings[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static void WriteField(Utf8JsonWriter writer, MappedField field)
        {
            writer.WriteStartObject();
            writer.WriteString("fieldId", field.FieldId);
            writer.WriteString("sectionId", field.SectionId);
            WriteTextOrNull(writer, "text", field.Text);
            WriteTextOrNull(writer, "sourcePath", field.SourcePath);
            WriteTextOrNull(writer, "answerId", field.AnswerId);
            if (field.answerVersion == null)
            {
                writer.WriteNull("answerVersion");
            }
            else
            {
                writer.WriteNumber("answerVersion", field.answerVersion.Value);
            }
            if (field.count == null)
            {
                writer.WriteNull("count");
            }
            else
            {
                writer.WriteNumber("count", field.count.Value);
            }
            if (field.Limit == null)
            {
                writer.WriteNull("limit");
            }
            else
            {
                writer.WriteStartObject("limit");
                writer.WriteNumber("max", field.Limit.max);
                writer.WriteString("unit", field.Limit.unit == Templates.LimitUnit.Characters ? "characters" : "words");
                writer.WriteEndObject();
            }
            writer.WriteEndObject();
        }

        private static void WriteFinding(Utf8JsonWriter writer, MappingFinding finding)
        {
            writer.WriteStartObject();
            writer.WriteString("code", finding.Code);
            writer.WriteString("severity", finding.severity.ToString());
            writer.WriteString("message", finding.Message);
            WriteTextOrNull(writer, "fieldId", finding.FieldId);
            WriteTextOrNull(writer, "path", finding.Path);
            writer.WriteEndObject();
        }

        private static void WriteTextOrNull(Utf8JsonWriter writer, string name, string? value)
        {
            if (value == null)
            {
                writer.WriteNull(name);
            }
            else
            {
                writer.WriteString(name, value);
            }
        }
    }
}
