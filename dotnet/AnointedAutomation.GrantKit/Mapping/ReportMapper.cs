// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.ProgramData;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Text;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// Maps one organization's program data into one funder report template: it resolves each field's path, applies the
    /// field's transform, fills a bank field from the newest answer that carries its tag, trims the text to the field's
    /// limit and records what is missing, mistyped, over the limit or stale.
    /// <para>
    /// A map is pure: it reads the program data and the bank, writes nothing, and takes time only from
    /// <see cref="MappingOptions.Clock"/>. Every field of the template appears in the report, in form order, whether or
    /// not its value was found, so the rest of the report still renders when one path is missing.
    /// </para>
    /// </summary>
    public static class ReportMapper
    {
        /// <summary>Maps program data into a template.</summary>
        /// <param name="template">The report template to fill.</param>
        /// <param name="programData">The organization's program data; one JSON object.</param>
        /// <param name="bank">The answer bank for the fields that carry a tag, or null when there is no bank.</param>
        /// <param name="options">The clock and the stale-answer age.</param>
        /// <returns>The filled fields, in form order, and the findings, in field order.</returns>
        /// <exception cref="ArgumentNullException">The template or the options is null.</exception>
        /// <exception cref="ArgumentException">The program data is not a JSON object.</exception>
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
                    "Program data is one JSON object.",
                    nameof(programData));
            }
            List<MappedField> fields = new List<MappedField>();
            List<Finding> findings = new List<Finding>();
            for (int i = 0; i < template.Fields.Count; i++)
            {
                ReportField field = template.Fields[i];
                if (field.BankTag != null)
                {
                    MapBankField(field, bank, options, fields, findings);
                }
                else
                {
                    MapPathField(field, programData, fields, findings);
                }
            }
            return new MappedReport(template.Id, fields, findings);
        }

        private static void MapPathField(
            ReportField field,
            JsonElement programData,
            List<MappedField> fields,
            List<Finding> findings)
        {
            string? pathText = field.Path;
            ProgramDataPath? path = field.ParsedPath;
            if (pathText == null || path == null)
            {
                throw new InvalidOperationException("A path field carries its parsed path.");
            }
            JsonElement value;
            PathStatus status = path.Resolve(programData, out value);
            if (status != PathStatus.Found)
            {
                FindingCode code;
                string message;
                if (status == PathStatus.TypeMismatch)
                {
                    code = FindingCode.TypeMismatch;
                    message = "The field '"
                        + field.Id
                        + "' at '"
                        + pathText
                        + "' meets a value that is not an object or an array on the way.";
                }
                else if (field.required)
                {
                    code = FindingCode.MissingRequired;
                    message = "The required field '" + field.Id + "' has no value at '" + pathText + "'.";
                }
                else
                {
                    code = FindingCode.PathNotFound;
                    message = "The field '" + field.Id + "' has no value at '" + pathText + "'.";
                }
                fields.Add(new MappedField(field.Id, field.Label, string.Empty, null));
                findings.Add(new Finding(code, field.Id, pathText, message, null));
                return;
            }
            string text;
            if (field.Transform == null)
            {
                if (!TryReadText(value, out text))
                {
                    fields.Add(new MappedField(field.Id, field.Label, string.Empty, null));
                    findings.Add(new Finding(
                        FindingCode.TypeMismatch,
                        field.Id,
                        pathText,
                        "The field '" + field.Id + "' at '" + pathText + "' holds " + Describe(value) + ", not a text value.",
                        null));
                    return;
                }
            }
            else
            {
                TransformStatus applied = Transforms.Apply(field.Transform, value, field.TransformArgument, out text);
                if (applied != TransformStatus.Ok)
                {
                    fields.Add(new MappedField(field.Id, field.Label, string.Empty, null));
                    findings.Add(new Finding(
                        FindingCode.TypeMismatch,
                        field.Id,
                        pathText,
                        "The transform '" + field.Transform + "' of the field '" + field.Id + "' at '" + pathText + "' cannot read this value.",
                        null));
                    return;
                }
            }
            string limited = ApplyLimit(field, pathText, text, findings);
            fields.Add(new MappedField(field.Id, field.Label, limited, null));
        }

        private static void MapBankField(
            ReportField field,
            AnswerBank? bank,
            MappingOptions options,
            List<MappedField> fields,
            List<Finding> findings)
        {
            string? tag = field.BankTag;
            if (tag == null)
            {
                throw new InvalidOperationException("A bank field carries its tag.");
            }
            string pathText = "tag:" + tag;
            Answer? chosen = null;
            if (bank != null)
            {
                chosen = Newest(bank, tag);
            }
            if (bank == null || chosen == null)
            {
                FindingCode code;
                string message;
                if (field.required)
                {
                    code = FindingCode.MissingRequired;
                    message = "The required field '"
                        + field.Id
                        + "' needs an answer with the tag '"
                        + tag
                        + "', and no answer in the bank carries it.";
                }
                else
                {
                    code = FindingCode.PathNotFound;
                    message = "The field '"
                        + field.Id
                        + "' needs an answer with the tag '"
                        + tag
                        + "', and no answer in the bank carries it.";
                }
                fields.Add(new MappedField(field.Id, field.Label, string.Empty, null));
                findings.Add(new Finding(code, field.Id, pathText, message, null));
                return;
            }
            AnswerVersion version = bank.Latest(chosen.Id);
            TimeSpan? stale = options.staleAnswerAfter;
            if (stale != null)
            {
                DateTimeOffset now = options.Clock.utcNow;
                TimeSpan used = now - version.createdDate;
                if (used > stale.Value)
                {
                    findings.Add(new Finding(
                        FindingCode.StaleAnswer,
                        field.Id,
                        pathText,
                        "The answer version "
                        + version.version.ToString(CultureInfo.InvariantCulture)
                        + " that fills the field '"
                        + field.Id
                        + "' was written on "
                        + version.createdDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        + ", which is older than "
                        + stale.Value.TotalDays.ToString("0.###", CultureInfo.InvariantCulture)
                        + " days.",
                        null));
                }
            }
            string limited = ApplyLimit(field, pathText, version.Text, findings);
            fields.Add(new MappedField(field.Id, field.Label, limited, version.version));
        }

        private static string ApplyLimit(
            ReportField field,
            string pathText,
            string text,
            List<Finding> findings)
        {
            if (field.limit == 0)
            {
                return text;
            }
            TrimResult result = TextTrimmer.Trim(text, field.limit, field.limitUnit);
            if (!result.trimmed)
            {
                return result.Text;
            }
            string removed = string.Empty;
            if (result.RemovedText != null)
            {
                removed = result.RemovedText;
            }
            string counted;
            string unit;
            if (field.limitUnit == LimitUnit.Words)
            {
                counted = TextTrimmer.CountWords(text).ToString(CultureInfo.InvariantCulture);
                unit = "words";
            }
            else
            {
                counted = text.Length.ToString(CultureInfo.InvariantCulture);
                unit = "characters";
            }
            findings.Add(new Finding(
                FindingCode.OverLimit,
                field.Id,
                pathText,
                "The field '"
                + field.Id
                + "' holds "
                + counted
                + " "
                + unit
                + " and the limit is "
                + field.limit.ToString(CultureInfo.InvariantCulture)
                + ", so the rest was removed.",
                removed));
            return result.Text;
        }

        private static Answer? Newest(AnswerBank bank, string tag)
        {
            IReadOnlyList<Answer> matches = bank.FindByTags(new List<string> { tag }, TagMatch.Any);
            if (matches.Count == 0)
            {
                return null;
            }
            Answer chosen = matches[0];
            AnswerVersion chosenVersion = chosen.Versions[chosen.latestVersion - 1];
            for (int i = 1; i < matches.Count; i++)
            {
                Answer candidate = matches[i];
                AnswerVersion candidateVersion = candidate.Versions[candidate.latestVersion - 1];
                if (candidateVersion.createdDate > chosenVersion.createdDate)
                {
                    chosen = candidate;
                    chosenVersion = candidateVersion;
                }
            }
            return chosen;
        }

        private static bool TryReadText(JsonElement value, out string text)
        {
            text = string.Empty;
            if (value.ValueKind == JsonValueKind.String)
            {
                string? read = value.GetString();
                if (read == null)
                {
                    return false;
                }
                text = read;
                return true;
            }
            if (value.ValueKind == JsonValueKind.Number)
            {
                decimal number;
                if (value.TryGetDecimal(out number))
                {
                    text = number.ToString(CultureInfo.InvariantCulture);
                    return true;
                }
                text = value.GetRawText();
                return true;
            }
            if (value.ValueKind == JsonValueKind.True)
            {
                text = "true";
                return true;
            }
            if (value.ValueKind == JsonValueKind.False)
            {
                text = "false";
                return true;
            }
            return false;
        }

        private static string Describe(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Array)
            {
                return "an array";
            }
            if (value.ValueKind == JsonValueKind.Object)
            {
                return "an object";
            }
            if (value.ValueKind == JsonValueKind.Null)
            {
                return "null";
            }
            return "a value of another shape";
        }
    }
}
