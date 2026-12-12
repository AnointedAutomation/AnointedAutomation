// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Text;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// Renders a report as Markdown: the template name, one heading per section and field, the answer text as it is,
    /// then the summary tables. A missing field is the line <c>Missing: Label (id)</c>. The output uses LF line
    /// endings and ends with one newline, so it is byte identical on every run.
    /// </summary>
    public sealed class MarkdownRenderer : IReportRenderer
    {
        /// <summary>Creates a Markdown renderer.</summary>
        public MarkdownRenderer()
        {
        }

        /// <summary>Renders the report as Markdown.</summary>
        /// <param name="template">The template the report was made from. Not null.</param>
        /// <param name="report">The mapped report. Not null, and its template id must match the template.</param>
        /// <returns>The Markdown text.</returns>
        /// <exception cref="System.ArgumentNullException">The template or the report is null.</exception>
        /// <exception cref="System.ArgumentException">The report names another template, or a field the template does not have.</exception>
        public string Render(ReportTemplate template, MappedReport report)
        {
            ReportSummary summary = ReportSummary.Build(template, report);
            StringBuilder builder = new StringBuilder();
            builder.Append("# ").Append(template.Name).Append('\n');

            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                builder.Append('\n').Append("## ").Append(section.Title).Append('\n');
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    builder.Append('\n').Append("### ").Append(field.Label).Append('\n').Append('\n');
                    MappedField? value = ReportSummary.Find(report, field.Id);
                    if (value == null)
                    {
                        AppendMissing(builder, field);
                    }
                    else if (value.Text == null)
                    {
                        AppendMissing(builder, field);
                    }
                    else
                    {
                        builder.Append(value.Text).Append('\n');
                    }
                }
            }

            builder.Append('\n').Append("## Summary").Append('\n').Append('\n');
            builder.Append("- Filled: ").Append(Number(summary.filled)).Append('\n');
            builder.Append("- Missing: ").Append(Number(summary.missing)).Append('\n');
            builder.Append("- Over limit: ").Append(Number(summary.overLimit)).Append('\n');

            builder.Append('\n').Append("### Missing").Append('\n').Append('\n');
            AppendIdList(builder, summary.MissingIds);

            builder.Append('\n').Append("### Over limit").Append('\n').Append('\n');
            AppendIdList(builder, summary.OverLimitIds);

            builder.Append('\n').Append("### Limits").Append('\n').Append('\n');
            if (summary.Limits.Count == 0)
            {
                builder.Append("No field has a limit.").Append('\n');
            }
            else
            {
                builder.Append("| Field | Count | Max | Unit |").Append('\n');
                builder.Append("| --- | --- | --- | --- |").Append('\n');
                for (int i = 0; i < summary.Limits.Count; i++)
                {
                    SummaryLimitRow row = summary.Limits[i];
                    builder.Append("| ").Append(row.FieldId)
                        .Append(" | ").Append(Number(row.count))
                        .Append(" | ").Append(Number(row.max))
                        .Append(" | ").Append(ReportSummary.UnitName(row.unit))
                        .Append(" |").Append('\n');
                }
            }

            builder.Append('\n').Append("### Answers used").Append('\n').Append('\n');
            if (summary.AnswersUsed.Count == 0)
            {
                builder.Append("No answer was used.").Append('\n');
            }
            else
            {
                builder.Append("| Field | Answer | Version |").Append('\n');
                builder.Append("| --- | --- | --- |").Append('\n');
                for (int i = 0; i < summary.AnswersUsed.Count; i++)
                {
                    SummaryAnswerUse row = summary.AnswersUsed[i];
                    builder.Append("| ").Append(row.FieldId)
                        .Append(" | ").Append(row.AnswerId)
                        .Append(" | ").Append(Number(row.version))
                        .Append(" |").Append('\n');
                }
            }

            builder.Append('\n').Append("### Findings").Append('\n').Append('\n');
            if (summary.Findings.Count == 0)
            {
                builder.Append("No findings.").Append('\n');
            }
            else
            {
                for (int i = 0; i < summary.Findings.Count; i++)
                {
                    builder.Append("- ").Append(summary.Findings[i].ToString()).Append('\n');
                }
            }

            return builder.ToString();
        }

        private static void AppendMissing(StringBuilder builder, TemplateField field)
        {
            builder.Append("Missing: ").Append(field.Label).Append(" (").Append(field.Id).Append(')').Append('\n');
        }

        private static void AppendIdList(StringBuilder builder, System.Collections.Generic.IReadOnlyList<string> ids)
        {
            if (ids.Count == 0)
            {
                builder.Append("- none").Append('\n');
                return;
            }
            for (int i = 0; i < ids.Count; i++)
            {
                builder.Append("- ").Append(ids[i]).Append('\n');
            }
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
