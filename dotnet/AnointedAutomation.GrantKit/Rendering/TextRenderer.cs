// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Text;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// Renders a report as plain text: the template name underlined with <c>=</c>, each section underlined with
    /// <c>-</c>, each field as <c>Label:</c> with the text indented two spaces, then the summary. A missing field is
    /// the line <c>Missing: Label (id)</c>. The output uses LF line endings and ends with one newline.
    /// </summary>
    public sealed class TextRenderer : IReportRenderer
    {
        /// <summary>Creates a plain text renderer.</summary>
        public TextRenderer()
        {
        }

        /// <summary>Renders the report as plain text.</summary>
        /// <param name="template">The template the report was made from. Not null.</param>
        /// <param name="report">The mapped report. Not null, and its template id must match the template.</param>
        /// <returns>The plain text.</returns>
        /// <exception cref="System.ArgumentNullException">The template or the report is null.</exception>
        /// <exception cref="System.ArgumentException">The report names another template, or a field the template does not have.</exception>
        public string Render(ReportTemplate template, MappedReport report)
        {
            ReportSummary summary = ReportSummary.Build(template, report);
            StringBuilder builder = new StringBuilder();
            AppendUnderlined(builder, template.Name, '=');

            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                builder.Append('\n');
                AppendUnderlined(builder, section.Title, '-');
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    builder.Append('\n').Append(field.Label).Append(':').Append('\n');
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
                        AppendIndented(builder, value.Text);
                    }
                }
            }

            builder.Append('\n');
            AppendUnderlined(builder, "Summary", '=');
            builder.Append("Filled: ").Append(Number(summary.filled)).Append('\n');
            builder.Append("Missing: ").Append(Number(summary.missing)).Append('\n');
            builder.Append("Over limit: ").Append(Number(summary.overLimit)).Append('\n');

            builder.Append('\n');
            AppendUnderlined(builder, "Missing", '-');
            AppendIdList(builder, summary.MissingIds);

            builder.Append('\n');
            AppendUnderlined(builder, "Over limit", '-');
            AppendIdList(builder, summary.OverLimitIds);

            builder.Append('\n');
            AppendUnderlined(builder, "Limits", '-');
            if (summary.Limits.Count == 0)
            {
                builder.Append("  No field has a limit.").Append('\n');
            }
            else
            {
                for (int i = 0; i < summary.Limits.Count; i++)
                {
                    SummaryLimitRow row = summary.Limits[i];
                    builder.Append("  ").Append(row.FieldId)
                        .Append(": ").Append(Number(row.count))
                        .Append(" of ").Append(Number(row.max))
                        .Append(' ').Append(ReportSummary.UnitName(row.unit))
                        .Append('\n');
                }
            }

            builder.Append('\n');
            AppendUnderlined(builder, "Answers used", '-');
            if (summary.AnswersUsed.Count == 0)
            {
                builder.Append("  No answer was used.").Append('\n');
            }
            else
            {
                for (int i = 0; i < summary.AnswersUsed.Count; i++)
                {
                    SummaryAnswerUse row = summary.AnswersUsed[i];
                    builder.Append("  ").Append(row.FieldId)
                        .Append(": ").Append(row.AnswerId)
                        .Append(" version ").Append(Number(row.version))
                        .Append('\n');
                }
            }

            builder.Append('\n');
            AppendUnderlined(builder, "Findings", '-');
            if (summary.Findings.Count == 0)
            {
                builder.Append("  No findings.").Append('\n');
            }
            else
            {
                for (int i = 0; i < summary.Findings.Count; i++)
                {
                    builder.Append("  ").Append(summary.Findings[i].ToString()).Append('\n');
                }
            }

            return builder.ToString();
        }

        private static void AppendUnderlined(StringBuilder builder, string title, char underline)
        {
            builder.Append(title).Append('\n');
            for (int i = 0; i < title.Length; i++)
            {
                builder.Append(underline);
            }
            builder.Append('\n');
        }

        private static void AppendMissing(StringBuilder builder, TemplateField field)
        {
            builder.Append("Missing: ").Append(field.Label).Append(" (").Append(field.Id).Append(')').Append('\n');
        }

        private static void AppendIndented(StringBuilder builder, string text)
        {
            builder.Append("  ");
            for (int i = 0; i < text.Length; i++)
            {
                char current = text[i];
                builder.Append(current);
                if (current == '\n')
                {
                    builder.Append("  ");
                }
            }
            builder.Append('\n');
        }

        private static void AppendIdList(StringBuilder builder, System.Collections.Generic.IReadOnlyList<string> ids)
        {
            if (ids.Count == 0)
            {
                builder.Append("  none").Append('\n');
                return;
            }
            for (int i = 0; i < ids.Count; i++)
            {
                builder.Append("  ").Append(ids[i]).Append('\n');
            }
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
