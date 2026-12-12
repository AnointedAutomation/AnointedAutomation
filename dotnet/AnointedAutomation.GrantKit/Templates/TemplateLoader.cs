// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Loads a funder report template from JSON. The loader validates every field as it builds it: a bad source path, a
    /// bad transform, an unknown property, a missing name or a bad limit fails with a <see cref="GrantKitFormatException"/>
    /// that names the field and the file position, so a template never half-loads.
    /// <para>
    /// The shape is:
    /// <c>{ "id": "...", "name": "...", "sections": [ { "id": "...", "title": "...", "fields": [ { "id": "...",
    /// "label": "...", "source": "a.b[0]", "transform": "sum", "required": true, "limit": { "words": 50 } } ] } ] }</c>.
    /// A field takes either a <c>source</c> or a <c>bankTag</c>, never both.
    /// </para>
    /// </summary>
    public static class TemplateLoader
    {
        private static readonly string[] TemplateProperties = { "id", "name", "sections" };
        private static readonly string[] SectionProperties = { "id", "title", "fields" };
        private static readonly string[] FieldProperties =
            { "id", "label", "source", "bankTag", "transform", "required", "limit" };

        /// <summary>Loads a template from JSON.</summary>
        /// <param name="json">The template file text. Not null.</param>
        /// <returns>The template, with every path and transform parsed.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="GrantKitFormatException">The text is a JSON value that is not a template, an unknown
        /// property appears, a required property is missing or blank, a source path or transform is invalid, or a
        /// limit is not words or characters.</exception>
        /// <exception cref="JsonException">The text is not JSON.</exception>
        public static ReportTemplate FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw TemplateBuilder.Format("A template file is one JSON object.", string.Empty, 0, 0);
            }
            RejectUnknownProperties(root, "template", TemplateProperties);
            string id = RequiredString(root, "id", "the template");
            string name = RequiredString(root, "name", "the template");
            JsonElement sectionsJson = RequiredProperty(root, "sections", "the template");
            if (sectionsJson.ValueKind != JsonValueKind.Array)
            {
                throw TemplateBuilder.Format("The template property 'sections' is an array.", "sections", 0, 0);
            }
            List<ReportSection> sections = new List<ReportSection>();
            int sectionIndex = 0;
            foreach (JsonElement sectionJson in sectionsJson.EnumerateArray())
            {
                string sectionWhere = "sections[" + sectionIndex.ToString(CultureInfo.InvariantCulture) + "]";
                if (sectionJson.ValueKind != JsonValueKind.Object)
                {
                    throw TemplateBuilder.Format("The " + sectionWhere + " value is an object.", sectionWhere, 0, 0);
                }
                RejectUnknownProperties(sectionJson, sectionWhere, SectionProperties);
                string sectionId = RequiredString(sectionJson, "id", sectionWhere);
                string title = RequiredString(sectionJson, "title", sectionWhere);
                JsonElement fieldsJson = RequiredProperty(sectionJson, "fields", sectionWhere);
                if (fieldsJson.ValueKind != JsonValueKind.Array)
                {
                    throw TemplateBuilder.Format(
                        "The property 'fields' of " + sectionWhere + " is an array.",
                        sectionId,
                        0,
                        0);
                }
                List<ReportField> fields = new List<ReportField>();
                int fieldIndex = 0;
                foreach (JsonElement fieldJson in fieldsJson.EnumerateArray())
                {
                    string fieldWhere = sectionWhere
                        + ".fields[" + fieldIndex.ToString(CultureInfo.InvariantCulture) + "]";
                    if (fieldJson.ValueKind != JsonValueKind.Object)
                    {
                        throw TemplateBuilder.Format(
                            "The " + fieldWhere + " value is an object.",
                            sectionId,
                            0,
                            0);
                    }
                    RejectUnknownProperties(fieldJson, fieldWhere, FieldProperties);
                    string fieldId = RequiredString(fieldJson, "id", fieldWhere);
                    string label = RequiredString(fieldJson, "label", fieldWhere);
                    string? source = OptionalString(fieldJson, "source", fieldWhere);
                    string? bankTag = OptionalString(fieldJson, "bankTag", fieldWhere);
                    string? transform = OptionalString(fieldJson, "transform", fieldWhere);
                    bool required = OptionalBoolean(fieldJson, "required", fieldWhere);
                    Limit? limit = ReadLimit(fieldJson, fieldWhere, fieldId);
                    int line = 0;
                    int column = 0;
                    if (source != null)
                    {
                        Position(json, source, out line, out column);
                    }
                    else if (transform != null)
                    {
                        Position(json, transform, out line, out column);
                    }
                    fields.Add(TemplateBuilder.BuildField(
                        sectionId,
                        fieldId,
                        label,
                        source,
                        bankTag,
                        transform,
                        required,
                        limit,
                        line,
                        column));
                    fieldIndex++;
                }
                if (fields.Count == 0)
                {
                    throw TemplateBuilder.Format(
                        "The section '" + sectionId + "' needs at least one field.",
                        sectionId,
                        0,
                        0);
                }
                sections.Add(new ReportSection(sectionId, title, fields));
                sectionIndex++;
            }
            if (sections.Count == 0)
            {
                throw TemplateBuilder.Format("A template needs at least one section.", id, 0, 0);
            }
            return new ReportTemplate(id, name, sections);
        }

        private static void RejectUnknownProperties(JsonElement element, string where, string[] known)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                bool found = false;
                for (int i = 0; i < known.Length; i++)
                {
                    if (string.Equals(known[i], property.Name, StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    throw TemplateBuilder.Format(
                        "The property '" + property.Name + "' of " + where + " is not part of a template.",
                        property.Name,
                        0,
                        0);
                }
            }
        }

        private static JsonElement RequiredProperty(JsonElement element, string name, string where)
        {
            JsonElement property;
            if (!element.TryGetProperty(name, out property))
            {
                throw TemplateBuilder.Format(
                    "The " + where + " has no '" + name + "' property.",
                    name,
                    0,
                    0);
            }
            return property;
        }

        private static string RequiredString(JsonElement element, string name, string where)
        {
            JsonElement property = RequiredProperty(element, name, where);
            if (property.ValueKind != JsonValueKind.String)
            {
                throw TemplateBuilder.Format(
                    "The '" + name + "' property of " + where + " is a string.",
                    name,
                    0,
                    0);
            }
            string? text = property.GetString();
            if (text == null || string.IsNullOrWhiteSpace(text))
            {
                throw TemplateBuilder.Format(
                    "The '" + name + "' property of " + where + " is not blank.",
                    name,
                    0,
                    0);
            }
            return text;
        }

        private static string? OptionalString(JsonElement element, string name, string where)
        {
            JsonElement property;
            if (!element.TryGetProperty(name, out property))
            {
                return null;
            }
            if (property.ValueKind != JsonValueKind.String)
            {
                throw TemplateBuilder.Format(
                    "The '" + name + "' property of " + where + " is a string.",
                    name,
                    0,
                    0);
            }
            return property.GetString();
        }

        private static bool OptionalBoolean(JsonElement element, string name, string where)
        {
            JsonElement property;
            if (!element.TryGetProperty(name, out property))
            {
                return false;
            }
            if (property.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (property.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            throw TemplateBuilder.Format(
                "The '" + name + "' property of " + where + " is true or false.",
                name,
                0,
                0);
        }

        private static Limit? ReadLimit(JsonElement element, string where, string fieldId)
        {
            JsonElement property;
            if (!element.TryGetProperty("limit", out property))
            {
                return null;
            }
            if (property.ValueKind != JsonValueKind.Object)
            {
                throw TemplateBuilder.Format(
                    "The limit of the field '" + fieldId + "' is an object with words or characters.",
                    fieldId,
                    0,
                    0);
            }
            LimitUnit unit = LimitUnit.None;
            int count = 0;
            int seen = 0;
            foreach (JsonProperty limitProperty in property.EnumerateObject())
            {
                if (string.Equals(limitProperty.Name, "words", StringComparison.Ordinal))
                {
                    unit = LimitUnit.Words;
                }
                else if (string.Equals(limitProperty.Name, "characters", StringComparison.Ordinal))
                {
                    unit = LimitUnit.Characters;
                }
                else
                {
                    throw TemplateBuilder.Format(
                        "The limit of the field '" + fieldId + "' counts words or characters, not '"
                        + limitProperty.Name + "'.",
                        fieldId,
                        0,
                        0);
                }
                if (limitProperty.Value.ValueKind != JsonValueKind.Number)
                {
                    throw TemplateBuilder.Format(
                        "The limit of the field '" + fieldId + "' is a number.",
                        fieldId,
                        0,
                        0);
                }
                int number;
                if (!limitProperty.Value.TryGetInt32(out number) || number < 1)
                {
                    throw TemplateBuilder.Format(
                        "The limit of the field '" + fieldId + "' is a number of 1 or more.",
                        fieldId,
                        0,
                        0);
                }
                count = number;
                seen++;
            }
            if (seen == 0)
            {
                throw TemplateBuilder.Format(
                    "The limit of the field '" + fieldId + "' is words or characters.",
                    fieldId,
                    0,
                    0);
            }
            return new Limit(count, unit);
        }

        /// <summary>Finds the one-based line and column of a value in the template text.</summary>
        /// <param name="json">The whole template text.</param>
        /// <param name="value">The value to find, quoted as JSON writes it.</param>
        /// <param name="line">The one-based line, or 0 when the value is not found.</param>
        /// <param name="column">The one-based column, or 0 when the value is not found.</param>
        internal static void Position(string json, string value, out int line, out int column)
        {
            line = 0;
            column = 0;
            string needle = "\"" + value + "\"";
            int index = json.IndexOf(needle, StringComparison.Ordinal);
            if (index < 0)
            {
                return;
            }
            int foundLine = 1;
            int foundColumn = 1;
            for (int i = 0; i < index; i++)
            {
                if (json[i] == '\n')
                {
                    foundLine++;
                    foundColumn = 1;
                }
                else
                {
                    foundColumn++;
                }
            }
            line = foundLine;
            column = foundColumn;
        }
    }
}
