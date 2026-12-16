// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Profile;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// Fills a funder report template from the answer bank and the program data, in template order. A missing value,
    /// a value of the wrong shape and a value over the funder's limit are findings, never exceptions, so one run
    /// reports everything that must be fixed before a deadline.
    /// </summary>
    public sealed partial class ReportMapper
    {
        private const string ProfileRoot = "profile";

        private const string ProfilePrefix = "profile.";

        private readonly IAnswerBankStore bank;
        private readonly IGrantClock clock;
        private readonly int staleAfterDays;

        /// <summary>Creates a mapper.</summary>
        /// <param name="Bank">Where the shared answers live. Not null.</param>
        /// <param name="Clock">The one time source, used to tell whether an answer is stale. Not null.</param>
        /// <param name="staleAfterDays">
        /// How many days an answer stays current, 1 or more. An older answer still fills the field and adds a
        /// <see cref="FindingCodes.StaleAnswer"/> finding.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="Bank"/> or <paramref name="Clock"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="staleAfterDays"/> is below 1.</exception>
        public ReportMapper(IAnswerBankStore Bank, IGrantClock Clock, int staleAfterDays)
        {
            if (Bank == null)
            {
                throw new ArgumentNullException(nameof(Bank));
            }
            if (Clock == null)
            {
                throw new ArgumentNullException(nameof(Clock));
            }
            if (staleAfterDays < 1)
            {
                throw new ArgumentException(
                    "The stale answer window must be 1 day or more, not " + staleAfterDays + ".",
                    nameof(staleAfterDays));
            }

            bank = Bank;
            clock = Clock;
            this.staleAfterDays = staleAfterDays;
        }

        /// <summary>
        /// Fills every field of the template: from the bank answer whose topic tag the field names, or from the
        /// program data path it names, with the field's transform and the funder's limit applied. A path whose root is
        /// <c>profile</c> resolves against the organization profile, and the profile's load findings come first in the
        /// report.
        /// </summary>
        /// <param name="template">The template to fill. Not null.</param>
        /// <param name="data">The program data. Not null.</param>
        /// <param name="profile">
        /// The organization profile, or null when no field names a <c>profile.</c> path. A sensitive profile path is
        /// left out with a <see cref="FindingCodes.SensitiveExcluded"/> finding.
        /// </param>
        /// <returns>One row per template field, in template order, and every finding of the run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="template"/> or <paramref name="data"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// A field names a <c>profile.</c> path and <paramref name="profile"/> is null.
        /// </exception>
        public MappedReport Map(ReportTemplate template, ProgramData data, OrgProfile? profile)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            List<MappingFinding> findings = new List<MappingFinding>();
            if (profile == null)
            {
                RequireNoProfileFields(template);
            }
            else
            {
                for (int i = 0; i < profile.LoadFindings.Count; i++)
                {
                    findings.Add(profile.LoadFindings[i]);
                }
            }

            List<MappedField> fields = new List<MappedField>();
            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    string? tag = field.BankTag;
                    string? path = field.SourcePath;
                    if (tag != null)
                    {
                        MapFromBank(field, section.Id, tag, fields, findings);
                    }
                    else if (path != null)
                    {
                        MapFromData(field, section.Id, path, data, profile, fields, findings);
                    }
                }
            }

            return new MappedReport(template.Id, clock.utcNow, fields, findings);
        }

        private void MapFromBank(
            TemplateField field,
            string sectionId,
            string tag,
            List<MappedField> fields,
            List<MappingFinding> findings)
        {
            Answer? answer = FindByTag(tag);
            if (answer == null)
            {
                fields.Add(new MappedField(field.Id, sectionId, null, null, null, null, null, field.Limit));
                if (field.required)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.MissingRequired,
                        FindingSeverity.Error,
                        "Field '" + field.Id + "' is required and no answer has the tag '" + tag + "'.",
                        field.Id,
                        null));
                }

                return;
            }

            string text = answer.Latest.Text;
            fields.Add(new MappedField(
                field.Id,
                sectionId,
                text,
                null,
                answer.Id,
                answer.latestVersion,
                CountText(text, field.Limit),
                field.Limit));

            TimeSpan age = clock.utcNow - answer.Latest.createdAt;
            if (age > TimeSpan.FromDays(staleAfterDays))
            {
                findings.Add(new MappingFinding(
                    FindingCodes.StaleAnswer,
                    FindingSeverity.Warning,
                    "Answer '" + answer.Id + "' version " + answer.latestVersion + " is older than "
                        + staleAfterDays + " days.",
                    field.Id,
                    null));
            }

            AddLimitFinding(field, text, findings);
        }

        private void MapFromData(
            TemplateField field,
            string sectionId,
            string path,
            ProgramData data,
            OrgProfile? profile,
            List<MappedField> fields,
            List<MappingFinding> findings)
        {
            string pathText = path;
            JsonElement jsonRoot;
            TemplateNode? node = null;
            if (IsProfilePath(path))
            {
                if (IsSensitivePath(path))
                {
                    fields.Add(new MappedField(field.Id, sectionId, null, null, null, null, null, field.Limit));
                    findings.Add(new MappingFinding(
                        FindingCodes.SensitiveExcluded,
                        FindingSeverity.Warning,
                        "Field '" + field.Id + "' names the sensitive profile path '" + path + "', so the report leaves "
                            + "it out; name one value inside it to include that value.",
                        field.Id,
                        path));
                    return;
                }
                if (profile == null)
                {
                    throw new ArgumentException(
                        "Field '" + field.Id + "' names the profile path '" + path
                            + "' but the map has no organization profile.",
                        nameof(profile));
                }
                pathText = path.Substring(ProfilePrefix.Length);
                jsonRoot = profile.MappingRoot;
                if (field.Transform == null)
                {
                    node = profile.MappingData.Find(pathText);
                }
            }
            else
            {
                jsonRoot = data.JsonRoot;
                if (field.Transform == null)
                {
                    node = data.Find(path);
                }
            }

            if (field.Transform != null)
            {
                PathResult resolved = PathResolver.Resolve(DataPath.Parse(pathText), jsonRoot);
                if (!resolved.found)
                {
                    AddMissingField(field, sectionId, path, fields, findings);
                    return;
                }

                TransformOutcome outcome = TransformRegistry.Apply(
                    TransformRegistry.Parse(field.Transform),
                    resolved.Values,
                    jsonRoot);
                if (outcome.status == TransformStatus.NoValue)
                {
                    AddMissingField(field, sectionId, path, fields, findings);
                    return;
                }

                string? text = outcome.Text;
                if (outcome.status == TransformStatus.TypeMismatch)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.TypeMismatch,
                        FindingSeverity.Warning,
                        "Program data at path '" + path + "' cannot run transform '" + field.Transform + "': "
                            + outcome.Message,
                        field.Id,
                        path));
                }

                fields.Add(new MappedField(
                    field.Id,
                    sectionId,
                    text,
                    path,
                    null,
                    null,
                    CountText(text, field.Limit),
                    field.Limit));
                if (text != null)
                {
                    AddLimitFinding(field, text, findings);
                }

                return;
            }

            if (node == null || (node.kind == TemplateNodeKind.Scalar && node.Scalar == null))
            {
                fields.Add(new MappedField(field.Id, sectionId, null, path, null, null, null, field.Limit));
                if (field.required)
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.MissingRequired,
                        FindingSeverity.Error,
                        "Field '" + field.Id + "' is required and has no value at path '" + path + "'.",
                        field.Id,
                        path));
                }
                else
                {
                    findings.Add(new MappingFinding(
                        FindingCodes.PathNotFound,
                        FindingSeverity.Warning,
                        "Program data has no value at path '" + path + "'.",
                        field.Id,
                        path));
                }

                return;
            }

            string? plainText = PlainText(node);
            if (plainText == null)
            {
                findings.Add(new MappingFinding(
                    FindingCodes.TypeMismatch,
                    FindingSeverity.Warning,
                    "Program data at path '" + path + "' is an object, not a value a report can write.",
                    field.Id,
                    path));
            }

            fields.Add(new MappedField(
                field.Id,
                sectionId,
                plainText,
                path,
                null,
                null,
                CountText(plainText, field.Limit),
                field.Limit));
            if (plainText != null)
            {
                AddLimitFinding(field, plainText, findings);
            }
        }

        private static void RequireNoProfileFields(ReportTemplate template)
        {
            for (int i = 0; i < template.Sections.Count; i++)
            {
                TemplateSection section = template.Sections[i];
                for (int j = 0; j < section.Fields.Count; j++)
                {
                    TemplateField field = section.Fields[j];
                    if (field.SourcePath != null && IsProfilePath(field.SourcePath))
                    {
                        throw new ArgumentException(
                            "Field '" + field.Id + "' names the profile path '" + field.SourcePath
                                + "' but the map has no organization profile.",
                            "profile");
                    }
                }
            }
        }

        private static bool IsProfilePath(string path)
        {
            if (string.Equals(path, ProfileRoot, StringComparison.Ordinal))
            {
                return true;
            }
            return path.StartsWith(ProfilePrefix, StringComparison.Ordinal);
        }

        private static bool IsSensitivePath(string path)
        {
            if (!IsProfilePath(path))
            {
                return false;
            }
            if (string.Equals(path, ProfileRoot, StringComparison.Ordinal))
            {
                return true;
            }

            string rest = path.Substring(ProfilePrefix.Length);
            if (string.Equals(rest, OrgSensitiveNames.Demographics, StringComparison.Ordinal))
            {
                return true;
            }
            if (rest.StartsWith(OrgSensitiveNames.DemographicsIndex, StringComparison.Ordinal))
            {
                return true;
            }
            if (rest.StartsWith(OrgSensitiveNames.DemographicsDot, StringComparison.Ordinal))
            {
                string leaf = rest.Substring(OrgSensitiveNames.DemographicsDot.Length);
                if (leaf.Length == 0)
                {
                    return true;
                }
                return leaf[0] == '[';
            }

            return false;
        }

        private static string? PlainText(TemplateNode node)
        {
            if (node.kind == TemplateNodeKind.Scalar)
            {
                return node.Scalar;
            }
            if (node.kind == TemplateNodeKind.Sequence)
            {
                List<string> items = new List<string>(node.Items.Count);
                for (int i = 0; i < node.Items.Count; i++)
                {
                    TemplateNode item = node.Items[i];
                    if (item.kind != TemplateNodeKind.Scalar || item.Scalar == null)
                    {
                        return null;
                    }
                    items.Add(item.Scalar);
                }

                return string.Join(", ", items);
            }

            return null;
        }

        private Answer? FindByTag(string tag)
        {
            string wanted = tag.Trim().ToLowerInvariant();
            IReadOnlyList<Answer> answers = bank.All();
            Answer? best = null;
            for (int i = 0; i < answers.Count; i++)
            {
                Answer answer = answers[i];
                if (answer.retired || !HasTag(answer, wanted))
                {
                    continue;
                }

                if (best == null)
                {
                    best = answer;
                    continue;
                }

                int order = answer.Latest.createdAt.CompareTo(best.Latest.createdAt);
                if (order > 0 || (order == 0 && string.CompareOrdinal(answer.Id, best.Id) < 0))
                {
                    best = answer;
                }
            }

            return best;
        }

        private static bool HasTag(Answer answer, string tag)
        {
            for (int i = 0; i < answer.Tags.Count; i++)
            {
                if (string.Equals(answer.Tags[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static int? CountText(string? text, Limit? limit)
        {
            if (text == null || limit == null)
            {
                return null;
            }
            if (limit.unit == LimitUnit.Characters)
            {
                return new System.Globalization.StringInfo(text).LengthInTextElements;
            }

            return WordCounter.Count(text, WordCounting.Whitespace);
        }

        private static void AddLimitFinding(
            TemplateField field,
            string text,
            List<MappingFinding> findings)
        {
            if (field.Limit == null)
            {
                return;
            }

            Limit limit = field.Limit;
            int count;
            if (limit.unit == LimitUnit.Characters)
            {
                count = text.Length;
            }
            else
            {
                count = WordCounter.Count(text, WordCounting.Whitespace);
            }

            if (count <= limit.max)
            {
                return;
            }

            string unit = limit.unit == LimitUnit.Characters ? "characters" : "words";
            findings.Add(new MappingFinding(
                FindingCodes.OverLimit,
                FindingSeverity.Warning,
                "Field '" + field.Id + "' is " + count + " " + unit + ", over the limit of "
                    + limit.max + " " + unit + ".",
                field.Id,
                null));
        }
    }
}
