// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// Reads an organization profile from one JSON object written with the field names Candid documents for
    /// application prepopulation. It makes no call to Candid or to any funder: the JSON arrives from the caller. An
    /// unknown name and a value of the wrong shape are findings, so one import lists everything to fix at once.
    /// </summary>
    /// <remarks>
    /// The accepted names, exactly as documented: <c>ein</c>, <c>organization_name</c>, <c>address_line_1</c>,
    /// <c>city</c>, <c>state</c>, <c>zip</c>, <c>website_url</c>, <c>year_founded</c>, <c>mission</c>,
    /// <c>ntee_code</c>, <c>subsection_code</c>, <c>Programs</c> (with <c>name</c>, <c>description</c>,
    /// <c>target_population</c> and <c>areas_served</c>), <c>total_revenue</c>, <c>expenses_total</c>,
    /// <c>board_chair_name</c> and <c>board_of_directors</c>. Matching is ordinal, so the documented spelling is the
    /// contract. <c>demographics</c>, <c>race</c>, <c>ethnicity</c>, <c>gender</c> and <c>disability</c> are accepted
    /// and kept apart as sensitive data.
    /// </remarks>
    public static class OrgProfileJson
    {
        /// <summary>Reads one organization profile from a JSON object.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The profile, with every finding of the load.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException">The JSON is blank, or its root is not an object.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static OrgProfile Load(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The organization profile JSON is blank.", nameof(json));
            }

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException(
                        "An organization profile must be a JSON object, not " + root.ValueKind + ".",
                        nameof(json));
                }

                return Read(root);
            }
        }

        private static OrgProfile Read(JsonElement root)
        {
            Fields fields = new Fields();
            List<MappingFinding> findings = new List<MappingFinding>();
            foreach (JsonProperty property in root.EnumerateObject())
            {
                string name = property.Name;
                JsonElement value = property.Value;
                if (string.Equals(name, "ein", StringComparison.Ordinal))
                {
                    fields.Ein = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "organization_name", StringComparison.Ordinal))
                {
                    fields.OrganizationName = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "address_line_1", StringComparison.Ordinal))
                {
                    fields.AddressLine1 = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "city", StringComparison.Ordinal))
                {
                    fields.City = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "state", StringComparison.Ordinal))
                {
                    fields.State = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "zip", StringComparison.Ordinal))
                {
                    fields.Zip = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "website_url", StringComparison.Ordinal))
                {
                    fields.WebsiteUrl = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "year_founded", StringComparison.Ordinal))
                {
                    fields.yearFounded = ReadYear(name, value, findings);
                }
                else if (string.Equals(name, "mission", StringComparison.Ordinal))
                {
                    fields.Mission = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "ntee_code", StringComparison.Ordinal))
                {
                    fields.NteeCode = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "subsection_code", StringComparison.Ordinal))
                {
                    fields.SubsectionCode = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "Programs", StringComparison.Ordinal))
                {
                    fields.Programs = ReadPrograms(value, findings, fields.Extra);
                }
                else if (string.Equals(name, "total_revenue", StringComparison.Ordinal))
                {
                    fields.totalRevenue = ReadDecimal(name, value, findings);
                }
                else if (string.Equals(name, "expenses_total", StringComparison.Ordinal))
                {
                    fields.expensesTotal = ReadDecimal(name, value, findings);
                }
                else if (string.Equals(name, "board_chair_name", StringComparison.Ordinal))
                {
                    fields.BoardChairName = ReadText(name, value, findings);
                }
                else if (string.Equals(name, "board_of_directors", StringComparison.Ordinal))
                {
                    fields.BoardOfDirectors = ReadNames(name, value, findings);
                }
                else if (OrgSensitiveNames.IsName(name))
                {
                    fields.Sensitive.Add(new KeyValuePair<string, JsonElement>(name, value.Clone()));
                }
                else
                {
                    fields.Extra.Add(new KeyValuePair<string, JsonElement>(name, value.Clone()));
                    findings.Add(new MappingFinding(
                        FindingCodes.ProfileUnknownField,
                        FindingSeverity.Info,
                        "Organization profile name '" + name + "' is not one Candid documents; it is kept aside and "
                            + "never used in a report.",
                        null,
                        name));
                }
            }

            if (fields.Ein != null && !IsValidEin(fields.Ein))
            {
                findings.Add(new MappingFinding(
                    FindingCodes.ProfileInvalidEin,
                    FindingSeverity.Warning,
                    "Employer identification number '" + fields.Ein + "' at field 'ein' is not nine digits, such as "
                        + "12-3456789.",
                    "ein",
                    "ein"));
            }

            JsonElement mappingRoot = BuildMappingRoot(fields);
            return new OrgProfile(
                fields.Ein,
                fields.OrganizationName,
                fields.AddressLine1,
                fields.City,
                fields.State,
                fields.Zip,
                fields.WebsiteUrl,
                fields.yearFounded,
                fields.Mission,
                fields.NteeCode,
                fields.SubsectionCode,
                fields.Programs,
                fields.totalRevenue,
                fields.expensesTotal,
                fields.BoardChairName,
                fields.BoardOfDirectors,
                BuildObject(fields.Extra),
                BuildObject(fields.Sensitive),
                mappingRoot,
                ProgramData.FromJson(mappingRoot.GetRawText()),
                findings);
        }

        private static string? ReadText(string name, JsonElement value, List<MappingFinding> findings)
        {
            if (value.ValueKind != JsonValueKind.String)
            {
                findings.Add(TypeMismatch(name, "text", value));
                return null;
            }

            string? text = value.GetString();
            if (text == null)
            {
                return null;
            }

            string trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            return trimmed;
        }

        private static int? ReadYear(string name, JsonElement value, List<MappingFinding> findings)
        {
            if (value.ValueKind != JsonValueKind.Number)
            {
                findings.Add(TypeMismatch(name, "a whole number", value));
                return null;
            }

            int year;
            if (!value.TryGetInt32(out year))
            {
                findings.Add(TypeMismatch(name, "a whole number", value));
                return null;
            }

            return year;
        }

        private static decimal? ReadDecimal(string name, JsonElement value, List<MappingFinding> findings)
        {
            if (value.ValueKind != JsonValueKind.Number)
            {
                findings.Add(TypeMismatch(name, "a number", value));
                return null;
            }

            decimal number;
            if (!value.TryGetDecimal(out number))
            {
                findings.Add(TypeMismatch(name, "a number", value));
                return null;
            }

            return number;
        }

        private static List<string> ReadNames(string name, JsonElement value, List<MappingFinding> findings)
        {
            List<string> names = new List<string>();
            if (value.ValueKind != JsonValueKind.Array)
            {
                findings.Add(TypeMismatch(name, "a list of names", value));
                return names;
            }

            foreach (JsonElement item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    findings.Add(TypeMismatch(name, "a list of names", item));
                    continue;
                }

                string? text = item.GetString();
                if (text == null)
                {
                    continue;
                }

                string trimmed = text.Trim();
                if (trimmed.Length > 0)
                {
                    names.Add(trimmed);
                }
            }

            return names;
        }

        private static List<OrgProgram> ReadPrograms(
            JsonElement value,
            List<MappingFinding> findings,
            List<KeyValuePair<string, JsonElement>> extra)
        {
            List<OrgProgram> programs = new List<OrgProgram>();
            if (value.ValueKind != JsonValueKind.Array)
            {
                findings.Add(TypeMismatch("Programs", "a list of programs", value));
                return programs;
            }

            int index = 0;
            foreach (JsonElement item in value.EnumerateArray())
            {
                string label = "Programs[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                index++;
                if (item.ValueKind != JsonValueKind.Object)
                {
                    findings.Add(TypeMismatch(label, "a program object", item));
                    continue;
                }

                string? name = null;
                string? description = null;
                string? targetPopulation = null;
                List<string> areasServed = new List<string>();
                foreach (JsonProperty property in item.EnumerateObject())
                {
                    if (string.Equals(property.Name, "name", StringComparison.Ordinal))
                    {
                        name = ReadText(label + ".name", property.Value, findings);
                    }
                    else if (string.Equals(property.Name, "description", StringComparison.Ordinal))
                    {
                        description = ReadText(label + ".description", property.Value, findings);
                    }
                    else if (string.Equals(property.Name, "target_population", StringComparison.Ordinal))
                    {
                        targetPopulation = ReadText(label + ".target_population", property.Value, findings);
                    }
                    else if (string.Equals(property.Name, "areas_served", StringComparison.Ordinal))
                    {
                        areasServed = ReadNames(label + ".areas_served", property.Value, findings);
                    }
                    else
                    {
                        string unknown = label + "." + property.Name;
                        extra.Add(new KeyValuePair<string, JsonElement>(unknown, property.Value.Clone()));
                        findings.Add(new MappingFinding(
                            FindingCodes.ProfileUnknownField,
                            FindingSeverity.Info,
                            "Organization profile name '" + unknown + "' is not one Candid documents; it is kept aside "
                                + "and never used in a report.",
                            null,
                            unknown));
                    }
                }

                programs.Add(new OrgProgram(name, description, targetPopulation, areasServed));
            }

            return programs;
        }

        private static MappingFinding TypeMismatch(string name, string what, JsonElement value)
        {
            return new MappingFinding(
                FindingCodes.TypeMismatch,
                FindingSeverity.Warning,
                "Organization profile field '" + name + "' must be " + what + ", not " + Describe(value) + ".",
                null,
                name);
        }

        private static string Describe(JsonElement value)
        {
            string raw = value.GetRawText();
            if (raw.Length > 40)
            {
                return "'" + raw.Substring(0, 40) + "...'";
            }

            return "'" + raw + "'";
        }

        private static bool IsValidEin(string ein)
        {
            if (ein.Length != 9 && ein.Length != 10)
            {
                return false;
            }

            for (int i = 0; i < ein.Length; i++)
            {
                char current = ein[i];
                if (i == 2 && ein.Length == 10)
                {
                    if (current != '-')
                    {
                        return false;
                    }
                    continue;
                }

                if (current < '0' || current > '9')
                {
                    return false;
                }
            }

            return true;
        }

        private static JsonElement BuildMappingRoot(Fields fields)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream))
                {
                    writer.WriteStartObject();
                    WriteText(writer, "ein", fields.Ein);
                    WriteText(writer, "organization_name", fields.OrganizationName);
                    WriteText(writer, "address_line_1", fields.AddressLine1);
                    WriteText(writer, "city", fields.City);
                    WriteText(writer, "state", fields.State);
                    WriteText(writer, "zip", fields.Zip);
                    WriteText(writer, "website_url", fields.WebsiteUrl);
                    if (fields.yearFounded != null)
                    {
                        writer.WriteNumber("year_founded", fields.yearFounded.Value);
                    }
                    WriteText(writer, "mission", fields.Mission);
                    WriteText(writer, "ntee_code", fields.NteeCode);
                    WriteText(writer, "subsection_code", fields.SubsectionCode);
                    if (fields.Programs.Count > 0)
                    {
                        writer.WriteStartArray("programs");
                        for (int i = 0; i < fields.Programs.Count; i++)
                        {
                            WriteProgram(writer, fields.Programs[i]);
                        }
                        writer.WriteEndArray();
                    }
                    if (fields.totalRevenue != null)
                    {
                        writer.WriteNumber("total_revenue", fields.totalRevenue.Value);
                    }
                    if (fields.expensesTotal != null)
                    {
                        writer.WriteNumber("expenses_total", fields.expensesTotal.Value);
                    }
                    WriteText(writer, "board_chair_name", fields.BoardChairName);
                    if (fields.BoardOfDirectors.Count > 0)
                    {
                        writer.WriteStartArray("board_of_directors");
                        for (int i = 0; i < fields.BoardOfDirectors.Count; i++)
                        {
                            writer.WriteStringValue(fields.BoardOfDirectors[i]);
                        }
                        writer.WriteEndArray();
                    }
                    for (int i = 0; i < fields.Sensitive.Count; i++)
                    {
                        writer.WritePropertyName(fields.Sensitive[i].Key);
                        fields.Sensitive[i].Value.WriteTo(writer);
                    }
                    writer.WriteEndObject();
                }

                return ParseElement(stream);
            }
        }

        private static void WriteProgram(Utf8JsonWriter writer, OrgProgram program)
        {
            writer.WriteStartObject();
            WriteText(writer, "name", program.Name);
            WriteText(writer, "description", program.Description);
            WriteText(writer, "target_population", program.TargetPopulation);
            if (program.AreasServed.Count > 0)
            {
                writer.WriteStartArray("areas_served");
                for (int i = 0; i < program.AreasServed.Count; i++)
                {
                    writer.WriteStringValue(program.AreasServed[i]);
                }
                writer.WriteEndArray();
            }
            writer.WriteEndObject();
        }

        private static void WriteText(Utf8JsonWriter writer, string name, string? value)
        {
            if (value != null)
            {
                writer.WriteString(name, value);
            }
        }

        private static JsonElement BuildObject(List<KeyValuePair<string, JsonElement>> entries)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream))
                {
                    writer.WriteStartObject();
                    for (int i = 0; i < entries.Count; i++)
                    {
                        writer.WritePropertyName(entries[i].Key);
                        entries[i].Value.WriteTo(writer);
                    }
                    writer.WriteEndObject();
                }

                return ParseElement(stream);
            }
        }

        private static JsonElement ParseElement(MemoryStream stream)
        {
            using (JsonDocument document = JsonDocument.Parse(stream.ToArray()))
            {
                return document.RootElement.Clone();
            }
        }

        private sealed class Fields
        {
            internal string? Ein { get; set; }

            internal string? OrganizationName { get; set; }

            internal string? AddressLine1 { get; set; }

            internal string? City { get; set; }

            internal string? State { get; set; }

            internal string? Zip { get; set; }

            internal string? WebsiteUrl { get; set; }

            internal int? yearFounded { get; set; }

            internal string? Mission { get; set; }

            internal string? NteeCode { get; set; }

            internal string? SubsectionCode { get; set; }

            internal List<OrgProgram> Programs { get; set; } = new List<OrgProgram>();

            internal decimal? totalRevenue { get; set; }

            internal decimal? expensesTotal { get; set; }

            internal string? BoardChairName { get; set; }

            internal List<string> BoardOfDirectors { get; set; } = new List<string>();

            internal List<KeyValuePair<string, JsonElement>> Sensitive { get; } =
                new List<KeyValuePair<string, JsonElement>>();

            internal List<KeyValuePair<string, JsonElement>> Extra { get; } =
                new List<KeyValuePair<string, JsonElement>>();
        }
    }
}
