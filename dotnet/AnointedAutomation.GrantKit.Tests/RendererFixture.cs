// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// The one template and mapped report the renderer tests share: a filled field with a character limit, a field
    /// over its word limit, a missing required field, a missing optional field and an answer id with its version.
    /// </summary>
    internal static class RendererFixture
    {
        /// <summary>The mission text: 36 words against a limit of 25.</summary>
        internal const string MissionText =
            "We feed hungry neighbors every Saturday, we tutor children after school, we host a weekly community meal, "
            + "and we walk with families through job searches and housing forms, because every person deserves dignity "
            + "and steady hope.";

        /// <summary>When the fixture report was mapped.</summary>
        internal static readonly DateTimeOffset MappedAt = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>Builds the report: three filled fields, two missing fields and one over-limit finding.</summary>
        /// <returns>The mapped report.</returns>
        internal static MappedReport Report()
        {
            List<MappedField> fields = new List<MappedField>
            {
                new MappedField("org-name", "organization", "Grace Table", "organization.name", null, null, 11, null),
                new MappedField("mission", "organization", MissionText, null, "mission-statement", 2, 36, null),
                new MappedField("evaluation", "organization", null, null, null, null, null, null),
                new MappedField(
                    "people-served",
                    "results",
                    "We served 120 families and 310 children in 2026.",
                    "results.peopleServed",
                    null,
                    null,
                    52,
                    null),
                new MappedField("budget", "results", null, null, null, null, null, null),
            };
            List<MappingFinding> findings = new List<MappingFinding>
            {
                new MappingFinding(
                    FindingCodes.MissingRequired,
                    FindingSeverity.Error,
                    "Field 'evaluation' is required and has no text.",
                    "evaluation",
                    null),
                new MappingFinding(
                    FindingCodes.OverLimit,
                    FindingSeverity.Warning,
                    "Field 'mission' is 36 words, over the limit of 25 words.",
                    "mission",
                    null),
            };
            return new MappedReport("foundation-annual", RendererFixture.MappedAt, fields, findings);
        }

        /// <summary>Builds the template: two sections, three limited fields and two unlimited ones.</summary>
        /// <returns>The template.</returns>
        internal static ReportTemplate Template()
        {
            TemplateField orgName = new TemplateField(
                "org-name",
                "Organization name",
                FieldType.Text,
                true,
                "organization.name",
                null,
                null,
                new Limit(80, LimitUnit.Characters));
            TemplateField mission = new TemplateField(
                "mission",
                "Mission statement",
                FieldType.Text,
                true,
                null,
                "mission",
                null,
                new Limit(25, LimitUnit.Words));
            TemplateField evaluation = new TemplateField(
                "evaluation",
                "Outcomes and evaluation",
                FieldType.Text,
                true,
                null,
                "evaluation",
                null,
                new Limit(40, LimitUnit.Words));
            TemplateField peopleServed = new TemplateField(
                "people-served",
                "People served",
                FieldType.Text,
                false,
                "results.peopleServed",
                null,
                null,
                new Limit(120, LimitUnit.Characters));
            TemplateField budget = new TemplateField(
                "budget",
                "Program budget",
                FieldType.Text,
                false,
                "program.budget",
                null,
                null,
                null);

            List<TemplateSection> sections = new List<TemplateSection>
            {
                new TemplateSection(
                    "organization",
                    "Organization",
                    new List<TemplateField> { orgName, mission, evaluation }),
                new TemplateSection(
                    "results",
                    "Results",
                    new List<TemplateField> { peopleServed, budget }),
            };
            return new ReportTemplate("foundation-annual", "Foundation annual report", 1, sections);
        }
    }
}
