// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// The lines the Markdown and plain text renderers share: the missing-field line, an id list and a number.
    /// Keeping one copy keeps the two outputs in step.
    /// </summary>
    internal static class ReportText
    {
        /// <summary>
        /// Finds the mapped field of a template field with one dictionary lookup, so rendering stays linear in the
        /// number of fields.
        /// </summary>
        /// <param name="summary">The summary of the same template and report. Not null.</param>
        /// <param name="fieldId">The template field id. Not null.</param>
        /// <returns>The mapped field, or null when the report has no row for the id.</returns>
        internal static MappedField? FieldOf(ReportSummary summary, string fieldId)
        {
            MappedField? field;
            if (!summary.FieldsById.TryGetValue(fieldId, out field))
            {
                field = null;
            }
            return field;
        }

        /// <summary>Writes the line that stands for a field without text.</summary>
        /// <param name="builder">The output. Not null.</param>
        /// <param name="field">The template field. Not null.</param>
        internal static void AppendMissing(StringBuilder builder, TemplateField field)
        {
            builder.Append("Missing: ").Append(field.Label).Append(" (").Append(field.Id).Append(')').Append('\n');
        }

        /// <summary>Writes one line per id, or one line when the list is empty.</summary>
        /// <param name="builder">The output. Not null.</param>
        /// <param name="ids">The ids, in template order. Not null.</param>
        /// <param name="itemPrefix">The text before each id, for example <c>- </c> or two spaces.</param>
        /// <param name="noneLine">The line to write when the list is empty.</param>
        internal static void AppendIdList(StringBuilder builder, IReadOnlyList<string> ids, string itemPrefix, string noneLine)
        {
            if (ids.Count == 0)
            {
                builder.Append(noneLine).Append('\n');
                return;
            }
            for (int i = 0; i < ids.Count; i++)
            {
                builder.Append(itemPrefix).Append(ids[i]).Append('\n');
            }
        }

        /// <summary>Writes a number in the invariant culture, so the output is the same on every machine.</summary>
        /// <param name="value">The number.</param>
        /// <returns>The number as text.</returns>
        internal static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
