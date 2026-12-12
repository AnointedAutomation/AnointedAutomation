// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Rendering
{
    /// <summary>
    /// The numbers and lists every renderer writes after the report body: how many fields are filled, missing or
    /// over a limit, the limit of each limited field, the answers used and every finding, all in template order.
    /// </summary>
    internal sealed class ReportSummary
    {
        private ReportSummary(
            int filled,
            int missing,
            int overLimit,
            IReadOnlyList<string> MissingIds,
            IReadOnlyList<string> OverLimitIds,
            IReadOnlyList<SummaryLimitRow> Limits,
            IReadOnlyList<SummaryAnswerUse> AnswersUsed,
            IReadOnlyList<MappingFinding> Findings)
        {
            this.filled = filled;
            this.missing = missing;
            this.overLimit = overLimit;
            this.MissingIds = MissingIds;
            this.OverLimitIds = OverLimitIds;
            this.Limits = Limits;
            this.AnswersUsed = AnswersUsed;
            this.Findings = Findings;
        }

        /// <summary>How many template fields have text.</summary>
        internal int filled { get; }

        /// <summary>How many template fields have no text.</summary>
        internal int missing { get; }

        /// <summary>How many template fields have an over-limit finding.</summary>
        internal int overLimit { get; }

        /// <summary>The ids of the missing fields, in template order.</summary>
        internal IReadOnlyList<string> MissingIds { get; }

        /// <summary>The ids of the fields with an over-limit finding, in template order.</summary>
        internal IReadOnlyList<string> OverLimitIds { get; }

        /// <summary>One row per field with a limit, in template order.</summary>
        internal IReadOnlyList<SummaryLimitRow> Limits { get; }

        /// <summary>One row per field filled from the bank, in template order.</summary>
        internal IReadOnlyList<SummaryAnswerUse> AnswersUsed { get; }

        /// <summary>Every finding of the run, in the order the run reported them.</summary>
        internal IReadOnlyList<MappingFinding> Findings { get; }

        /// <summary>Builds the summary, checking that the report belongs to the template.</summary>
        /// <param name="template">The template. Not null.</param>
        /// <param name="report">The report. Not null.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">The template or the report is null.</exception>
        /// <exception cref="ArgumentException">The report names another template, or a field the template does not have.</exception>
        internal static ReportSummary Build(ReportTemplate template, MappedReport report)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (!string.Equals(report.TemplateId, template.Id, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Mapped report template id '" + report.TemplateId + "' does not match template '" + template.Id + "'.",
                    nameof(report));
            }

            Dictionary<string, MappedField> reportFields = new Dictionary<string, MappedField>(StringComparer.Ordinal);
            for (int i = 0; i < report.Fields.Count; i++)
            {
                MappedField field = report.Fields[i];
                reportFields.Add(field.Id, field);
            }

            HashSet<string> templateIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    templateIds.Add(section.Fields[j].Id);
                }
            }

            for (int i = 0; i < report.Fields.Count; i++)
            {
                string fieldId = report.Fields[i].Id;
                if (!templateIds.Contains(fieldId))
                {
                    throw new ArgumentException(
                        "Mapped field '" + fieldId + "' is not in template '" + template.Id + "'.",
                        nameof(report));
                }
            }

            HashSet<string> overLimitIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < report.Findings.Count; i++)
            {
                MappingFinding finding = report.Findings[i];
                if (string.Equals(finding.Code, FindingCodes.OverLimit, StringComparison.Ordinal)
                    && finding.FieldId != null)
                {
                    overLimitIds.Add(finding.FieldId);
                }
            }

            List<string> missingIds = new List<string>();
            List<string> overLimitFieldIds = new List<string>();
            List<SummaryLimitRow> limits = new List<SummaryLimitRow>();
            List<SummaryAnswerUse> answersUsed = new List<SummaryAnswerUse>();
            int filled = 0;

            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField templateField = section.Fields[j];
                    MappedField? mappedField = Find(report, templateField.Id);
                    if (mappedField != null && mappedField.Text != null)
                    {
                        filled++;
                    }
                    else
                    {
                        missingIds.Add(templateField.Id);
                    }

                    if (overLimitIds.Contains(templateField.Id))
                    {
                        overLimitFieldIds.Add(templateField.Id);
                    }

                    if (templateField.Limit != null)
                    {
                        limits.Add(new SummaryLimitRow(
                            templateField.Id,
                            CountOf(mappedField, templateField.Limit),
                            templateField.Limit.max,
                            templateField.Limit.unit));
                    }

                    if (mappedField != null && mappedField.AnswerId != null && mappedField.answerVersion != null)
                    {
                        answersUsed.Add(new SummaryAnswerUse(
                            templateField.Id,
                            mappedField.AnswerId,
                            mappedField.answerVersion.Value));
                    }
                }
            }

            List<MappingFinding> findings = new List<MappingFinding>(report.Findings.Count);
            for (int i = 0; i < report.Findings.Count; i++)
            {
                findings.Add(report.Findings[i]);
            }

            return new ReportSummary(
                filled,
                missingIds.Count,
                overLimitFieldIds.Count,
                missingIds.AsReadOnly(),
                overLimitFieldIds.AsReadOnly(),
                limits.AsReadOnly(),
                answersUsed.AsReadOnly(),
                findings.AsReadOnly());
        }

        /// <summary>Finds the mapped field for a template field id.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <param name="fieldId">The template field id. Not null.</param>
        /// <returns>The mapped field, or null when the report has no row for the id.</returns>
        internal static MappedField? Find(MappedReport report, string fieldId)
        {
            for (int i = 0; i < report.Fields.Count; i++)
            {
                if (string.Equals(report.Fields[i].Id, fieldId, StringComparison.Ordinal))
                {
                    return report.Fields[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Counts a field in its limit unit: characters for a character limit, words otherwise. A missing field
        /// counts 0.
        /// </summary>
        /// <param name="field">The mapped field, or null when the report has no row for it.</param>
        /// <param name="limit">The limit, or null when the field has none.</param>
        /// <returns>The count.</returns>
        internal static int CountOf(MappedField? field, Limit? limit)
        {
            if (field == null || field.Text == null)
            {
                return 0;
            }
            if (limit != null && limit.unit == LimitUnit.Characters)
            {
                return field.Text.Length;
            }
            return WordCounter.Count(field.Text, WordCounting.Whitespace);
        }

        /// <summary>Writes a limit unit as the word a reader expects.</summary>
        /// <param name="unit">The unit.</param>
        /// <returns><c>words</c> or <c>characters</c>.</returns>
        internal static string UnitName(LimitUnit unit)
        {
            if (unit == LimitUnit.Characters)
            {
                return "characters";
            }
            return "words";
        }
    }

    /// <summary>One field with a limit, and how much of the limit its text uses.</summary>
    internal sealed class SummaryLimitRow
    {
        /// <summary>Creates a limit row.</summary>
        internal SummaryLimitRow(string FieldId, int count, int max, LimitUnit unit)
        {
            this.FieldId = FieldId;
            this.count = count;
            this.max = max;
            this.unit = unit;
        }

        /// <summary>The template field id.</summary>
        internal string FieldId { get; }

        /// <summary>How much of the limit the text uses, in the limit unit.</summary>
        internal int count { get; }

        /// <summary>The funder's maximum.</summary>
        internal int max { get; }

        /// <summary>Words or characters.</summary>
        internal LimitUnit unit { get; }
    }

    /// <summary>One field filled from the bank, and the answer version it used.</summary>
    internal sealed class SummaryAnswerUse
    {
        /// <summary>Creates an answer use row.</summary>
        internal SummaryAnswerUse(string FieldId, string AnswerId, int version)
        {
            this.FieldId = FieldId;
            this.AnswerId = AnswerId;
            this.version = version;
        }

        /// <summary>The template field id.</summary>
        internal string FieldId { get; }

        /// <summary>The bank answer id.</summary>
        internal string AnswerId { get; }

        /// <summary>The answer version used.</summary>
        internal int version { get; }
    }
}
