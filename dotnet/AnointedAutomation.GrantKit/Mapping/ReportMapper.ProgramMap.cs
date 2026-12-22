// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using static AnointedAutomation.Utility.Forms.FieldMessages;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The plain program data run of the mapper: every field comes from a program data path or from a bank answer,
    /// one field's finding never stops the report, and the same inputs with the same clock give the same bytes.
    /// </summary>
    public sealed partial class ReportMapper
    {
        private const string ProgramDataPrefix = "Program data at path '";

        private static readonly string[] IsoDateFormats = new string[]
        {
            "yyyy-MM-dd",
            "yyyy-MM-dd'T'HH:mm:ssK",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
            "o",
        };

        /// <summary>
        /// Fills a template from one program data object and, for the fields that name a bank tag, from the answer
        /// bank. Every path that was not found, every value of the wrong type, every text over the funder's limit and
        /// every stale answer becomes a finding; the rest of the report always renders.
        /// </summary>
        /// <param name="template">The template to fill. Not null.</param>
        /// <param name="programData">The program data, a JSON object.</param>
        /// <param name="bank">
        /// The answer bank, or null only when no template field names a bank tag.
        /// </param>
        /// <param name="options">The clock, the stale window and the word counting mode. Not null.</param>
        /// <returns>The mapped fields in template order, and every finding of the run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="template"/> or <paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The program data is not a JSON object, or a field names a bank tag and <paramref name="bank"/> is null.
        /// </exception>
        public static MappedReport Map(
            ReportTemplate template,
            JsonElement programData,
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
                throw new ArgumentException(
                    "Program data must be a JSON object, not " + programData.ValueKind + ".", nameof(programData));
            }
            RequireBankForTagFields(template, bank);

            List<MappedField> fields = new List<MappedField>();
            List<MappingFinding> findings = new List<MappingFinding>();
            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    if (field.BankTag != null)
                    {
                        if (bank == null)
                        {
                            // RequireBankForTagFields already refused this run, so this line never runs.
                            throw new ArgumentNullException(nameof(bank));
                        }
                        MapBankField(field, section.Id, field.BankTag, bank, options, fields, findings);
                    }
                    else if (field.SourcePath != null)
                    {
                        MapSourceField(field, section.Id, field.SourcePath, programData, options, fields, findings);
                    }
                }
            }

            return new MappedReport(template.Id, options.Clock.utcNow, fields, findings);
        }

        private static void AddMappedSource(TemplateField field, string sectionId, string path, MappingOptions options, List<MappedField> fields, List<MappingFinding> findings, string? text)
        {
            int? count = CountOf(text, field.Limit, options.wordCounting);
            fields.Add(new MappedField(field.Id, sectionId, text, path, (null, null), count, field.Limit));
            if (text != null && field.Limit != null && count != null && count.Value > field.Limit.max)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.OverLimit,
                    FindingSeverity.Warning,
                    FieldPrefix + field.Id + "' is " + count.Value + " " + UnitName(field.Limit)
                        + ", over the limit of " + field.Limit.max + " " + UnitName(field.Limit)
                        + ". The value comes from program data path '" + path
                        + "', so the kit does not trim it.",
                    field.Id,
                    path));
            }
        }

        private static void AddMissingField(
            TemplateField field,
            string sectionId,
            string path,
            List<MappedField> fields,
            List<MappingFinding> findings)
        {
            fields.Add(new MappedField(field.Id, sectionId, null, path, (null, null), null, field.Limit));
            if (field.required)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.MissingRequired,
                    FindingSeverity.Error,
                    FieldPrefix + field.Id + "' is required and has no value at path '" + path + "'.",
                    field.Id,
                    path));
                return;
            }

            findings.Add(new MappingFinding(
                FindingCodes.PathNotFound,
                FindingSeverity.Warning,
                "Program data has no value at path '" + path + "'.",
                field.Id,
                path));
        }

        private static int? CountOf(string? text, Limit? limit, WordCounting wordCounting)
        {
            if (text == null || limit == null)
            {
                return null;
            }
            if (limit.unit == LimitUnit.Characters)
            {
                return new StringInfo(text).LengthInTextElements;
            }

            return WordCounter.Count(text, wordCounting);
        }

        private static string DescribeRemoved(IReadOnlyList<string> removed)
        {
            if (removed.Count == 0)
            {
                return "nothing";
            }

            return "'" + string.Join("' '", removed) + "'";
        }

        private static List<JsonElement> ExpandedValues(IReadOnlyList<JsonElement> values)
        {
            List<JsonElement> items = new List<JsonElement>();
            if (values.Count == 1 && values[0].ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in values[0].EnumerateArray())
                {
                    items.Add(item);
                }

                return items;
            }

            for (int i = 0; i < values.Count; i++)
            {
                items.Add(values[i]);
            }

            return items;
        }

        private static bool IsIsoDate(string text)
        {
            DateTimeOffset value;
            return DateTimeOffset.TryParseExact(
                text,
                IsoDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value);
        }

        private static bool IsNullValue(IReadOnlyList<JsonElement> values)
        {
            return values.Count == 1 && values[0].ValueKind == JsonValueKind.Null;
        }

        private static bool IsNumber(string text)
        {
            double value;
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static void MapBankField(
            TemplateField field,
            string sectionId,
            string tag,
            AnswerBank bank,
            MappingOptions options,
            List<MappedField> fields,
            List<MappingFinding> findings)
        {
            IReadOnlyList<Answer> matches = bank.FindByTags(new string[] { tag }, TagMatch.Any);
            List<Answer> live = new List<Answer>(matches.Count);
            for (int i = 0; i < matches.Count; i++)
            {
                if (!matches[i].retired)
                {
                    live.Add(matches[i]);
                }
            }

            if (live.Count == 0)
            {
                fields.Add(new MappedField(field.Id, sectionId, null, null, (null, null), null, field.Limit));
                if (field.required)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.MissingRequired,
                        FindingSeverity.Error,
                        FieldPrefix + field.Id + "' is required and no answer has the tag '" + tag + "'.",
                        field.Id,
                        null));
                    return;
                }

                findings.Add(new MappingFinding(
                    FindingCodes.PathNotFound,
                    FindingSeverity.Warning,
                    "No answer has the tag '" + tag + "'.",
                    field.Id,
                    null));
                return;
            }

            // FindByTags orders by id, so the first live answer is the lowest id: a second run picks the same one.
            Answer answer = live[0];
            if (live.Count > 1)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.AmbiguousBankTag,
                    FindingSeverity.Info,
                    live.Count + " answers have the tag '" + tag + "', so the lowest id '" + answer.Id
                        + "' was used.",
                    field.Id,
                    null));
            }

            string text = answer.Latest.Text;
            if (field.Limit != null)
            {
                TrimResult trim = AnswerTrimmer.Trim(
                    answer.Latest.Text,
                    new TrimOptions(field.Limit, options.wordCounting));
                if (!trim.fits)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.OverLimit,
                        FindingSeverity.Error,
                        FieldPrefix + field.Id + "' cannot be cut to the limit of " + field.Limit.max + " "
                            + UnitName(field.Limit) + ", so the untrimmed answer is kept.",
                        field.Id,
                        null));
                }
                else if (trim.trimmed)
                {
                    text = trim.Text;
                    findings.Add(new MappingFinding(
                        FindingCodes.OverLimit,
                        FindingSeverity.Warning,
                        FieldPrefix + field.Id + "' was trimmed to the limit of " + field.Limit.max + " "
                            + UnitName(field.Limit) + ". Removed: " + DescribeRemoved(trim.RemovedSegments),
                        field.Id,
                        null));
                }
            }

            int? count = CountOf(text, field.Limit, options.wordCounting);
            fields.Add(new MappedField(
                field.Id,
                sectionId,
                text,
                null,
                (answer.Id, answer.latestVersion),
                count,
                field.Limit));

            TimeSpan age = options.Clock.utcNow - answer.Latest.createdAt;
            if (age > options.StaleAfter)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.StaleAnswer,
                    FindingSeverity.Warning,
                    "Answer '" + answer.Id + "' version " + answer.latestVersion + " is older than "
                        + options.StaleAfter.TotalDays.ToString(CultureInfo.InvariantCulture) + " days.",
                    field.Id,
                    null));
            }
        }

        private static void MapSourceField(
            TemplateField field,
            string sectionId,
            string path,
            JsonElement programData,
            MappingOptions options,
            List<MappedField> fields,
            List<MappingFinding> findings)
        {
            string? text;
            PathResult resolved = PathResolver.Resolve(DataPath.Parse(path), programData);
            if (field.Transform != null)
            {
                if (!resolved.found)
                {
                    AddMissingField(field, sectionId, path, fields, findings);
                    return;
                }

                TransformOutcome outcome = TransformRegistry.Apply(
                    TransformRegistry.Parse(field.Transform),
                    resolved.Values,
                    programData);
                if (outcome.status == TransformStatus.NoValue)
                {
                    // A required field with nothing to transform is missing, not mistyped.
                    AddMissingField(field, sectionId, path, fields, findings);
                    return;
                }

                text = outcome.Text;
                if (outcome.status == TransformStatus.TypeMismatch)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        ProgramDataPrefix + path + "' cannot run transform '" + field.Transform
                            + "', which field '" + field.Id + "' asks for: " + outcome.Message,
                        field.Id,
                        path));
                }
            }
            else
            {
                if (!resolved.found || IsNullValue(resolved.Values))
                {
                    AddMissingField(field, sectionId, path, fields, findings);
                    return;
                }

                text = ParseFieldText(field, path, resolved, findings);
            }

            AddMappedSource(field, sectionId, path, options, fields, findings, text);
        }

        private static string? ParseFieldText(TemplateField field, string path, PathResult resolved, List<MappingFinding> findings)
        {
            string? text;
            if (field.type == FieldType.Number)
            {
                text = ProgramText(resolved.Values);
                if (text == null || !IsNumber(text))
                {
                    text = null;
                    findings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        ProgramDataPrefix + path + "' is not a number, which field '" + field.Id + "' needs.",
                        field.Id,
                        path));
                }
            }
            else if (field.type == FieldType.Date)
            {
                text = ProgramText(resolved.Values);
                if (text == null || !IsIsoDate(text))
                {
                    text = null;
                    findings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        ProgramDataPrefix + path + "' is not an ISO date, which field '" + field.Id + "' needs.",
                        field.Id,
                        path));
                }
            }
            else
            {
                text = PlainText(resolved.Values);
                if (text == null)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Error,
                        ProgramDataPrefix + path + "' is an object, not a value a report can write.",
                        field.Id,
                        path));
                }
            }
            return text;
        }

        private static string? PlainText(IReadOnlyList<JsonElement> values)
        {
            List<JsonElement> items = ExpandedValues(values);
            if (items.Count == 0)
            {
                return null;
            }

            List<string> texts = new List<string>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                string? text = ScalarText(items[i]);
                if (text == null)
                {
                    return null;
                }

                texts.Add(text);
            }

            return string.Join(", ", texts);
        }

        private static string? ProgramText(IReadOnlyList<JsonElement> values)
        {
            if (values.Count != 1)
            {
                return null;
            }

            return ScalarText(values[0]);
        }

        private static void RequireBankForTagFields(ReportTemplate template, AnswerBank? bank)
        {
            if (bank != null)
            {
                return;
            }

            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    if (field.BankTag != null)
                    {
                        throw new ArgumentException(
                            FieldPrefix + field.Id + "' names the bank tag '" + field.BankTag
                                + "', so the map needs an answer bank.",
                            nameof(bank));
                    }
                }
            }
        }

        private static string? ScalarText(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                return element.GetString();
            }
            if (element.ValueKind == JsonValueKind.Number
                || element.ValueKind == JsonValueKind.True
                || element.ValueKind == JsonValueKind.False)
            {
                return element.GetRawText();
            }

            return null;
        }

        private static string UnitName(Limit limit)
        {
            if (limit.unit == LimitUnit.Characters)
            {
                return "characters";
            }

            return "words";
        }
    }
}
