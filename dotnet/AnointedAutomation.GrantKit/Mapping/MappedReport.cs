// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The result of one map: every template field in form order with the text that goes in it, and every finding in
    /// field order. The type is immutable, and <see cref="ToJson"/> writes the same bytes for the same report, so a
    /// report can be compared with the one a colleague made.
    /// </summary>
    public sealed class MappedReport
    {
        private readonly List<MappedField> _fields;
        private readonly List<Finding> _findings;

        /// <summary>Creates a mapped report.</summary>
        /// <param name="templateId">The id of the template that was mapped.</param>
        /// <param name="fields">The fields, in form order.</param>
        /// <param name="findings">The findings, in field order.</param>
        /// <exception cref="ArgumentNullException">The template id, the field list or the finding list is null.</exception>
        public MappedReport(string templateId, IReadOnlyList<MappedField> fields, IReadOnlyList<Finding> findings)
        {
            if (templateId == null)
            {
                throw new ArgumentNullException(nameof(templateId));
            }
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }
            TemplateId = templateId;
            _fields = new List<MappedField>(fields);
            _findings = new List<Finding>(findings);
        }

        /// <summary>The id of the template that was mapped.</summary>
        public string TemplateId { get; }

        /// <summary>The fields, in form order.</summary>
        public IReadOnlyList<MappedField> Fields { get { return _fields.AsReadOnly(); } }

        /// <summary>The findings, in field order.</summary>
        public IReadOnlyList<Finding> Findings { get { return _findings.AsReadOnly(); } }

        /// <summary>True when the map found nothing to report.</summary>
        public bool IsComplete { get { return _findings.Count == 0; } }

        /// <summary>Writes the report as JSON.</summary>
        /// <returns>The JSON text, the same bytes for the same report.</returns>
        public string ToJson()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n  \"templateId\": ");
            builder.Append(JsonSerializer.Serialize(TemplateId));
            builder.Append(",\n  \"complete\": ");
            builder.Append(IsComplete ? "true" : "false");
            builder.Append(",\n  \"fields\": ");
            AppendArrayStart(builder, _fields.Count);
            for (int i = 0; i < _fields.Count; i++)
            {
                MappedField field = _fields[i];
                builder.Append("    {\n      \"id\": ");
                builder.Append(JsonSerializer.Serialize(field.Id));
                builder.Append(",\n      \"label\": ");
                builder.Append(JsonSerializer.Serialize(field.Label));
                builder.Append(",\n      \"text\": ");
                builder.Append(JsonSerializer.Serialize(field.Text));
                builder.Append(",\n      \"answerVersion\": ");
                if (field.answerVersion == null)
                {
                    builder.Append("null");
                }
                else
                {
                    builder.Append(field.answerVersion.Value.ToString(CultureInfo.InvariantCulture));
                }
                builder.Append("\n    }");
                AppendSeparator(builder, i, _fields.Count);
            }
            AppendArrayEnd(builder, _fields.Count);
            builder.Append(",\n  \"findings\": ");
            AppendArrayStart(builder, _findings.Count);
            for (int i = 0; i < _findings.Count; i++)
            {
                Finding finding = _findings[i];
                builder.Append("    {\n      \"code\": ");
                builder.Append(JsonSerializer.Serialize(Finding.WireName(finding.code)));
                builder.Append(",\n      \"fieldId\": ");
                builder.Append(JsonSerializer.Serialize(finding.FieldId));
                builder.Append(",\n      \"path\": ");
                builder.Append(JsonSerializer.Serialize(finding.Path));
                builder.Append(",\n      \"message\": ");
                builder.Append(JsonSerializer.Serialize(finding.Message));
                builder.Append(",\n      \"removedText\": ");
                if (finding.RemovedText == null)
                {
                    builder.Append("null");
                }
                else
                {
                    builder.Append(JsonSerializer.Serialize(finding.RemovedText));
                }
                builder.Append("\n    }");
                AppendSeparator(builder, i, _findings.Count);
            }
            AppendArrayEnd(builder, _findings.Count);
            builder.Append("\n}");
            return builder.ToString();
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
