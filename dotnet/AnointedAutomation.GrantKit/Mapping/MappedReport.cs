// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The result of one map: every template field in template order with the text that goes in it, every finding in
    /// template order and then code order, and the instant the map ran. The type is immutable, and
    /// <see cref="ToJson"/> writes the same bytes for the same report, so a report can be compared with the one a
    /// colleague made.
    /// </summary>
    public sealed class MappedReport
    {
        private readonly List<MappedField> _fields;
        private readonly List<MappingFinding> _findings;

        /// <summary>Creates a mapped report without a mapping instant, for a renderer test.</summary>
        /// <param name="TemplateId">The template the report was made from, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Fields">The mapped fields. Not null, with one id at most.</param>
        /// <param name="Findings">The findings of the run, in the order the run reported them. Not null.</param>
        /// <exception cref="ArgumentException">An id is invalid, a field or finding is null, or a field id repeats.</exception>
        public MappedReport(string TemplateId, IReadOnlyList<MappedField> Fields, IReadOnlyList<MappingFinding> Findings)
            : this(TemplateId, DateTimeOffset.MinValue, Fields, Findings)
        {
        }

        /// <summary>Creates a mapped report.</summary>
        /// <param name="templateId">The template the report was made from.</param>
        /// <param name="mappedAt">The instant the map ran, read from the injected clock.</param>
        /// <param name="fields">The mapped fields.</param>
        /// <param name="findings">The findings of the run.</param>
        /// <exception cref="ArgumentException">An id is invalid, a field or finding is null, or a field id repeats.</exception>
        internal MappedReport(
            string templateId,
            DateTimeOffset mappedAt,
            IReadOnlyList<MappedField> fields,
            IReadOnlyList<MappingFinding> findings)
        {
            if (templateId == null)
            {
                throw new ArgumentNullException(nameof(templateId));
            }
            if (!IdRules.IsValid(templateId))
            {
                throw new ArgumentException(
                    "Mapped report template id '" + templateId + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            List<MappedField> fieldCopy = new List<MappedField>(fields.Count);
            HashSet<string> fieldIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fields.Count; i++)
            {
                MappedField field = fields[i];
                if (field == null)
                {
                    throw new ArgumentException("A mapped field must not be null.", nameof(fields));
                }
                if (!fieldIds.Add(field.Id))
                {
                    throw new ArgumentException(
                        "Mapped field id '" + field.Id + "' appears more than once.", nameof(fields));
                }
                fieldCopy.Add(field);
            }

            List<MappingFinding> findingCopy = new List<MappingFinding>(findings.Count);
            for (int i = 0; i < findings.Count; i++)
            {
                MappingFinding finding = findings[i];
                if (finding == null)
                {
                    throw new ArgumentException("A finding must not be null.", nameof(findings));
                }
                findingCopy.Add(finding);
            }

            this.TemplateId = templateId;
            this.mappedAt = mappedAt;
            this._fields = fieldCopy;
            this._findings = findingCopy;
        }

        /// <summary>The id of the template that was mapped.</summary>
        public string TemplateId { get; }

        /// <summary>The instant the map ran, read from the injected clock.</summary>
        public DateTimeOffset mappedAt { get; }

        /// <summary>The mapped fields, in template order.</summary>
        public IReadOnlyList<MappedField> Fields { get { return _fields.AsReadOnly(); } }

        /// <summary>The findings, in template order and then code order.</summary>
        public IReadOnlyList<MappingFinding> Findings { get { return _findings.AsReadOnly(); } }

        /// <summary>True when the map found nothing to report.</summary>
        public bool IsComplete { get { return _findings.Count == 0; } }

        /// <summary>Writes the report as JSON.</summary>
        /// <returns>The JSON text, the same bytes for the same report.</returns>
        public string ToJson()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n  \"templateId\": ");
            builder.Append(JsonSerializer.Serialize(TemplateId));
            builder.Append(",\n  \"mappedAt\": ");
            builder.Append(JsonSerializer.Serialize(mappedAt.ToString("O", CultureInfo.InvariantCulture)));
            builder.Append(",\n  \"fields\": ");
            AppendArrayStart(builder, _fields.Count);
            for (int i = 0; i < _fields.Count; i++)
            {
                MappedField field = _fields[i];
                builder.Append("    {\n      \"fieldId\": ");
                builder.Append(JsonSerializer.Serialize(field.FieldId));
                builder.Append(",\n      \"sectionId\": ");
                AppendText(builder, field.SectionId);
                builder.Append(",\n      \"text\": ");
                AppendText(builder, field.Text);
                builder.Append(",\n      \"sourcePath\": ");
                AppendText(builder, field.SourcePath);
                builder.Append(",\n      \"answerId\": ");
                AppendText(builder, field.AnswerId);
                builder.Append(",\n      \"answerVersion\": ");
                AppendNumber(builder, field.answerVersion);
                builder.Append(",\n      \"count\": ");
                AppendNumber(builder, field.count);
                builder.Append(",\n      \"limit\": ");
                AppendLimit(builder, field.Limit);
                builder.Append("\n    }");
                AppendSeparator(builder, i, _fields.Count);
            }
            AppendArrayEnd(builder, _fields.Count);
            builder.Append(",\n  \"findings\": ");
            AppendArrayStart(builder, _findings.Count);
            for (int i = 0; i < _findings.Count; i++)
            {
                MappingFinding finding = _findings[i];
                builder.Append("    {\n      \"code\": ");
                builder.Append(JsonSerializer.Serialize(finding.code));
                builder.Append(",\n      \"severity\": ");
                builder.Append(JsonSerializer.Serialize(MappingFinding.WireName(finding.severity)));
                builder.Append(",\n      \"fieldId\": ");
                AppendText(builder, finding.FieldId);
                builder.Append(",\n      \"path\": ");
                AppendText(builder, finding.Path);
                builder.Append(",\n      \"message\": ");
                builder.Append(JsonSerializer.Serialize(finding.Message));
                builder.Append(",\n      \"removedSegments\": [");
                for (int k = 0; k < finding.RemovedSegments.Count; k++)
                {
                    if (k > 0)
                    {
                        builder.Append(", ");
                    }
                    builder.Append(JsonSerializer.Serialize(finding.RemovedSegments[k]));
                }
                builder.Append("]\n    }");
                AppendSeparator(builder, i, _findings.Count);
            }
            AppendArrayEnd(builder, _findings.Count);
            builder.Append("\n}");
            return builder.ToString();
        }

        private static void AppendText(StringBuilder builder, string? value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }
            builder.Append(JsonSerializer.Serialize(value));
        }

        private static void AppendNumber(StringBuilder builder, int? value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }
            builder.Append(value.Value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendLimit(StringBuilder builder, Limit? limit)
        {
            if (limit == null)
            {
                builder.Append("null");
                return;
            }
            builder.Append("{\n        \"max\": ");
            builder.Append(limit.max.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\n        \"unit\": ");
            if (limit.unit == LimitUnit.Words)
            {
                builder.Append("\"words\"");
            }
            else if (limit.unit == LimitUnit.Characters)
            {
                builder.Append("\"characters\"");
            }
            else
            {
                builder.Append("null");
            }
            builder.Append("\n      }");
        }

        private static void AppendArrayStart(StringBuilder builder, int count)
        {
            if (count == 0)
            {
                builder.Append("[]");
                return;
            }
            builder.Append("[\n");
        }

        private static void AppendSeparator(StringBuilder builder, int index, int count)
        {
            if (index < count - 1)
            {
                builder.Append(",\n");
                return;
            }
            builder.Append('\n');
        }

        private static void AppendArrayEnd(StringBuilder builder, int count)
        {
            if (count == 0)
            {
                return;
            }
            builder.Append("  ]");
        }
    }
}
