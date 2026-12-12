// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Profile;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// Maps one organization's program data into one funder report template: it resolves each field's source path,
    /// applies the field's transform, fills a bank field from an answer that carries its tag, trims a bank answer to the
    /// field's limit and records what is missing, mistyped, over the limit or stale.
    /// <para>
    /// A map is pure: it reads the program data and the bank, writes nothing, and takes time only from
    /// <see cref="MappingOptions.Clock"/>. Every field of the template appears in the report, in template order, whether
    /// or not its value was found, so the rest of the report still renders when one field is missing. Program-data text
    /// is never cut, because a number or a name must not lose characters; only a bank answer is trimmed.
    /// </para>
    /// </summary>
    public static class ReportMapper
    {
        /// <summary>Maps program data into a template.</summary>
        /// <param name="template">The report template to fill.</param>
        /// <param name="programData">The organization's program data; one JSON object.</param>
        /// <param name="bank">The answer bank, or null when no field carries a bank tag.</param>
        /// <param name="options">The clock, the stale-answer age and the word-counting rule.</param>
        /// <returns>The filled fields, in template order, and the findings, in template order and then code order.</returns>
        /// <exception cref="ArgumentNullException">The template or the options is null.</exception>
        /// <exception cref="ArgumentException">The program data is not a JSON object, or the bank is null while a field
        /// carries a bank tag.</exception>
        public static MappedReport Map(
            ReportTemplate template,
            JsonElement programData,
            AnswerBank? bank,
            MappingOptions options)
        {
            return Map(template, programData, null, bank, options);
        }

        /// <summary>Maps program data and an organization profile into a template.</summary>
        /// <param name="template">The report template to fill.</param>
        /// <param name="programData">The organization's program data; one JSON object.</param>
        /// <param name="profile">The organization profile, or null when no field carries a <c>profile.</c> path.</param>
        /// <param name="bank">The answer bank, or null when no field carries a bank tag.</param>
        /// <param name="options">The clock, the stale-answer age and the word-counting rule.</param>
        /// <returns>The filled fields, in template order, and the findings, in template order and then code order.</returns>
        /// <exception cref="ArgumentNullException">The template or the options is null.</exception>
        /// <exception cref="ArgumentException">The program data is not a JSON object, or the bank is null while a field
        /// carries a bank tag.</exception>
        public static MappedReport Map(
            ReportTemplate template,
            JsonElement programData,
            OrgProfile? profile,
            AnswerBank? bank,
            MappingOptions options)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (programData.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("Program data is one JSON object.", nameof(programData));
            }
            if (bank == null)
            {
                for (int s = 0; s < template.Sections.Count; s++)
                {
                    TemplateSection section = template.Sections[s];
                    for (int i = 0; i < section.Fields.Count; i++)
                    {
                        TemplateField check = section.Fields[i];
                        if (check.BankTag != null)
                        {
                            throw new ArgumentException(
                                "The field '" + check.Id + "' takes its text from the bank tag '"
                                + check.BankTag + "', so the map needs a bank.",
                                nameof(bank));
                        }
                    }
                }
            }
            List<MappedField> fields = new List<MappedField>();
            List<MappingFinding> findings = new List<MappingFinding>();
            for (int s = 0; s < template.Sections.Count; s++)
            {
                TemplateSection section = template.Sections[s];
                for (int i = 0; i < section.Fields.Count; i++)
                {
                    TemplateField field = section.Fields[i];
                    List<MappingFinding> fieldFindings = new List<MappingFinding>();
                    MappedField mapped;
                    if (field.BankTag != null)
                    {
                        mapped = MapBankField(field, section.Id, RequireBank(bank), options, fieldFindings);
                    }
                    else
                    {
                        mapped = MapSourceField(field, section.Id, programData, profile, options, fieldFindings);
                    }
                    fields.Add(mapped);
                    AppendInCodeOrder(findings, fieldFindings);
                }
            }
            return new MappedReport(template.Id, options.Clock.utcNow, fields, findings);
        }

        private static MappedField MapSourceField(
            TemplateField field,
            string sectionId,
            JsonElement programData,
            OrgProfile? profile,
            MappingOptions options,
            List<MappingFinding> fieldFindings)
        {
            string? source = field.SourcePath;
            if (source == null)
            {
                throw new InvalidOperationException("A source field carries its source path.");
            }
            DataPath path = DataPath.Parse(source);
            PathResult resolved;
            if (string.Equals(path.Root, "profile", StringComparison.Ordinal))
            {
                if (profile == null)
                {
                    resolved = PathResult.FromFailure("profile");
                }
                else
                {
                    resolved = PathResolver.ResolveProfile(path, profile.Json);
                }
            }
            else
            {
                resolved = PathResolver.Resolve(path, programData);
            }
            if (!resolved.found)
            {
                fieldFindings.Add(new MappingFinding(
                    RequiredOrOptionalCode(field),
                    RequiredOrOptionalSeverity(field),
                    "The " + RequiredText(field) + "field '" + field.Id + "' has no value at '" + source + "'.",
                    field.Id,
                    source));
                return Empty(field, sectionId, source, null, null);
            }
            string text;
            if (field.Transform != null)
            {
                TransformSpec transform = TransformRegistry.Parse(field.Transform);
                TransformOutcome outcome = TransformRegistry.Apply(transform, resolved.Values, programData);
                if (outcome.status == TransformStatus.NoValue)
                {
                    string message = "The field '" + field.Id + "' has no value from its transform.";
                    if (outcome.Message != null)
                    {
                        message = message + " " + outcome.Message;
                    }
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.MissingRequired,
                        FindingSeverity.Error,
                        message,
                        field.Id,
                        source));
                    return Empty(field, sectionId, source, null, null);
                }
                if (outcome.status != TransformStatus.Value)
                {
                    string message = "The field '" + field.Id + "' cannot read its value at '" + source + "'.";
                    if (outcome.Message != null)
                    {
                        message = message + " " + outcome.Message;
                    }
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        message,
                        field.Id,
                        source));
                    return Empty(field, sectionId, source, null, null);
                }
                string? written = outcome.Text;
                if (written == null)
                {
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        "The field '" + field.Id + "' has a transform that wrote no text.",
                        field.Id,
                        source));
                    return Empty(field, sectionId, source, null, null);
                }
                text = written;
            }
            else
            {
                string? joined = JoinValues(resolved.Values);
                if (joined == null)
                {
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        "The field '" + field.Id + "' at '" + source
                        + "' holds an object or an array, not a text value.",
                        field.Id,
                        source));
                    return Empty(field, sectionId, source, null, null);
                }
                text = joined;
            }
            Limit? limit = field.Limit;
            int? count = null;
            if (limit != null)
            {
                count = CountText(text, limit.unit, options.wordCounting);
                if (count.Value > limit.max)
                {
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.OverLimit,
                        FindingSeverity.Warning,
                        "The field '"
                        + field.Id
                        + "' holds "
                        + count.Value.ToString(CultureInfo.InvariantCulture)
                        + " "
                        + UnitText(limit.unit)
                        + " and the limit is "
                        + limit.max.ToString(CultureInfo.InvariantCulture)
                        + "; program data is never cut, so the funder needs a shorter value.",
                        field.Id,
                        source));
                }
            }
            return new MappedField(field.Id, sectionId, text, source, null, null, count, limit);
        }

        private static MappedField MapBankField(
            TemplateField field,
            string sectionId,
            AnswerBank bank,
            MappingOptions options,
            List<MappingFinding> fieldFindings)
        {
            string? tag = field.BankTag;
            if (tag == null)
            {
                throw new InvalidOperationException("A bank field carries its tag.");
            }
            string path = "tag:" + tag;
            IReadOnlyList<Answer> matches = bank.FindByTags(new List<string> { tag }, TagMatch.Any);
            if (matches.Count == 0)
            {
                fieldFindings.Add(new MappingFinding(
                    RequiredOrOptionalCode(field),
                    RequiredOrOptionalSeverity(field),
                    "The " + RequiredText(field) + "field '" + field.Id + "' needs an answer with the tag '"
                    + tag + "', and no answer in the bank carries it.",
                    field.Id,
                    path));
                return Empty(field, sectionId, path, null, null);
            }
            Answer chosen = matches[0];
            if (matches.Count > 1)
            {
                fieldFindings.Add(new MappingFinding(
                    FindingCodes.AmbiguousBankTag,
                    FindingSeverity.Info,
                    "The tag '"
                    + tag
                    + "' is on "
                    + matches.Count.ToString(CultureInfo.InvariantCulture)
                    + " answers; the map used the answer with the lowest id, '"
                    + chosen.Id
                    + "'.",
                    field.Id,
                    path));
            }
            AnswerVersion version = bank.Latest(chosen.Id);
            DateTimeOffset now = options.Clock.utcNow;
            if (version.createdDate < now.Subtract(options.staleAfter))
            {
                fieldFindings.Add(new MappingFinding(
                    FindingCodes.StaleAnswer,
                    FindingSeverity.Warning,
                    "The answer version "
                    + version.version.ToString(CultureInfo.InvariantCulture)
                    + " that fills the field '"
                    + field.Id
                    + "' was written on "
                    + version.createdDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    + ", older than "
                    + options.staleAfter.TotalDays.ToString("0.###", CultureInfo.InvariantCulture)
                    + " days.",
                    field.Id,
                    path));
            }
            string text = version.Text;
            Limit? limit = field.Limit;
            int? count = null;
            if (limit != null)
            {
                TrimResult trimmed = AnswerTrimmer.Trim(text, new TrimOptions(limit, options.wordCounting));
                text = trimmed.Text;
                count = trimmed.finalCount;
                if (!trimmed.fits)
                {
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.OverLimit,
                        FindingSeverity.Error,
                        "The field '"
                        + field.Id
                        + "' cannot be cut to "
                        + limit.max.ToString(CultureInfo.InvariantCulture)
                        + " "
                        + UnitText(limit.unit)
                        + " without cutting its first sentence, so the answer is not filled.",
                        field.Id,
                        path,
                        trimmed.RemovedSegments));
                }
                else if (trimmed.trimmed)
                {
                    fieldFindings.Add(new MappingFinding(
                        FindingCodes.OverLimit,
                        FindingSeverity.Warning,
                        "The field '"
                        + field.Id
                        + "' holds "
                        + trimmed.originalCount.ToString(CultureInfo.InvariantCulture)
                        + " "
                        + UnitText(limit.unit)
                        + " and the limit is "
                        + limit.max.ToString(CultureInfo.InvariantCulture)
                        + ", so the rest was removed: "
                        + RemovedText(trimmed.RemovedSegments),
                        field.Id,
                        path,
                        trimmed.RemovedSegments));
                }
            }
            return new MappedField(
                field.Id,
                sectionId,
                text,
                path,
                chosen.Id,
                version.version,
                count,
                limit);
        }

        private static AnswerBank RequireBank(AnswerBank? bank)
        {
            if (bank == null)
            {
                throw new InvalidOperationException(
                    "A bank field is mapped only when the map has a bank; the up-front check refuses a null one.");
            }
            return bank;
        }

        private static MappedField Empty(
            TemplateField field,
            string sectionId,
            string sourcePath,
            string? answerId,
            int? answerVersion)
        {
            return new MappedField(
                field.Id,
                sectionId,
                null,
                sourcePath,
                answerId,
                answerVersion,
                null,
                field.Limit);
        }

        private static string RequiredOrOptionalCode(TemplateField field)
        {
            if (field.required)
            {
                return FindingCodes.MissingRequired;
            }
            return FindingCodes.PathNotFound;
        }

        private static FindingSeverity RequiredOrOptionalSeverity(TemplateField field)
        {
            if (field.required)
            {
                return FindingSeverity.Error;
            }
            return FindingSeverity.Warning;
        }

        private static string RequiredText(TemplateField field)
        {
            if (field.required)
            {
                return "required ";
            }
            return string.Empty;
        }

        private static string? JoinValues(IReadOnlyList<JsonElement> values)
        {
            if (values.Count == 0)
            {
                return string.Empty;
            }
            if (values.Count == 1)
            {
                return PathResolver.StringForm(values[0]);
            }
            List<string> parts = new List<string>();
            for (int i = 0; i < values.Count; i++)
            {
                string? part = PathResolver.StringForm(values[i]);
                if (part == null)
                {
                    return null;
                }
                parts.Add(part);
            }
            return string.Join(", ", parts);
        }

        private static int CountText(string text, LimitUnit unit, WordCounting wordCounting)
        {
            if (unit == LimitUnit.Words)
            {
                return WordCounter.Count(text, wordCounting);
            }
            return new System.Globalization.StringInfo(text).LengthInTextElements;
        }

        private static string UnitText(LimitUnit unit)
        {
            if (unit == LimitUnit.Words)
            {
                return "words";
            }
            return "characters";
        }

        private static string RemovedText(IReadOnlyList<string> removedSegments)
        {
            if (removedSegments.Count == 0)
            {
                return "nothing was cut.";
            }
            List<string> quoted = new List<string>();
            for (int i = 0; i < removedSegments.Count; i++)
            {
                quoted.Add("'" + removedSegments[i] + "'");
            }
            return string.Join(" ", quoted);
        }

        private static void AppendInCodeOrder(List<MappingFinding> findings, List<MappingFinding> fieldFindings)
        {
            List<MappingFinding> ordered = new List<MappingFinding>(fieldFindings);
            for (int i = 1; i < ordered.Count; i++)
            {
                MappingFinding current = ordered[i];
                int k = i - 1;
                while (k >= 0 && string.CompareOrdinal(ordered[k].code, current.code) > 0)
                {
                    ordered[k + 1] = ordered[k];
                    k--;
                }
                ordered[k + 1] = current;
            }
            for (int i = 0; i < ordered.Count; i++)
            {
                findings.Add(ordered[i]);
            }
        }
    }
}
