// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// Reads the organization profile from JSON in Candid's documented snake_case field names. A present field of the
    /// wrong type fails with a <see cref="GrantKitFormatException"/> that names the JSON path; a missing field is an
    /// empty value; an invalid EIN is reported through <see cref="OrgProfile.einValid"/>, never thrown, because it is a
    /// normal outcome. No call is made to Candid or to any other service.
    /// </summary>
    public static class OrgProfileJson
    {
        private static readonly string[] Known =
        {
            "ein",
            "organization_name",
            "address_line_1",
            "city",
            "state",
            "zip",
            "website_url",
            "year_founded",
            "mission",
            "ntee_code",
            "subsection_code",
            "programs",
            "total_revenue",
            "expenses_total",
            "board_chair_name",
            "board_of_directors",
        };

        private static readonly string[] ProgramKnown =
        {
            "name",
            "description",
            "target_population",
            "areas_served",
        };

        /// <summary>Loads a profile from JSON.</summary>
        /// <param name="json">The whole profile file. Not null.</param>
        /// <returns>The profile, with its extra fields and its raw document kept.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="GrantKitFormatException">The text is a JSON value that is not one profile object, or a
        /// present field has the wrong type.</exception>
        /// <exception cref="JsonException">The text is not JSON.</exception>
        public static OrgProfile Load(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new GrantKitFormatException(
                    "A profile file is one JSON object.",
                    "$",
                    1,
                    1);
            }

            string ein = String(root, "ein", "$.ein");
            bool einValid = IsValidEin(ein);
            string name = String(root, "organization_name", "$.organization_name");
            string addressLine1 = String(root, "address_line_1", "$.address_line_1");
            string city = String(root, "city", "$.city");
            string state = String(root, "state", "$.state");
            string zip = String(root, "zip", "$.zip");
            string websiteUrl = String(root, "website_url", "$.website_url");
            string yearFounded = TextOrNumber(root, "year_founded", "$.year_founded");
            string mission = String(root, "mission", "$.mission");
            string nteeCode = String(root, "ntee_code", "$.ntee_code");
            string subsectionCode = String(root, "subsection_code", "$.subsection_code");
            IReadOnlyList<OrgProgram> programs = ReadPrograms(root);
            decimal totalRevenue = Number(root, "total_revenue", "$.total_revenue");
            decimal expensesTotal = Number(root, "expenses_total", "$.expenses_total");
            string boardChairName = String(root, "board_chair_name", "$.board_chair_name");
            IReadOnlyList<string> board = StringArray(root, "board_of_directors", "$.board_of_directors");

            SortedDictionary<string, string> extra = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (!IsKnown(property.Name, Known))
                {
                    extra.Add(property.Name, property.Value.GetRawText());
                }
            }
            IReadOnlyDictionary<string, string> extraReadOnly =
                new ReadOnlyDictionary<string, string>(extra);

            return new OrgProfile(
                ein,
                einValid,
                name,
                addressLine1,
                city,
                state,
                zip,
                websiteUrl,
                yearFounded,
                mission,
                nteeCode,
                subsectionCode,
                programs,
                totalRevenue,
                expensesTotal,
                boardChairName,
                board,
                extraReadOnly,
                root.Clone());
        }

        /// <summary>Tells whether an EIN is nine digits with an optional dash after the second.</summary>
        /// <param name="ein">The value to check.</param>
        /// <returns>True for <c>12-3456701</c>, <c>123456701</c> and the empty string; false for anything else.</returns>
        public static bool IsValidEin(string ein)
        {
            if (ein == null)
            {
                throw new ArgumentNullException(nameof(ein));
            }
            if (ein.Length == 0)
            {
                return true;
            }
            if (ein.Length == 10)
            {
                if (ein[2] != '-')
                {
                    return false;
                }
            }
            else if (ein.Length != 9)
            {
                return false;
            }
            for (int i = 0; i < ein.Length; i++)
            {
                char current = ein[i];
                if (current == '-')
                {
                    if (i != 2)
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

        private static IReadOnlyList<OrgProgram> ReadPrograms(JsonElement root)
        {
            JsonElement property;
            if (!root.TryGetProperty("programs", out property))
            {
                return Array.Empty<OrgProgram>();
            }
            if (property.ValueKind != JsonValueKind.Array)
            {
                throw Error("The property at $.programs is an array.", "$.programs");
            }
            List<OrgProgram> programs = new List<OrgProgram>();
            int index = 0;
            foreach (JsonElement item in property.EnumerateArray())
            {
                string path = "$.programs[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                if (item.ValueKind != JsonValueKind.Object)
                {
                    throw Error("The value at " + path + " is an object.", path);
                }
                foreach (JsonProperty member in item.EnumerateObject())
                {
                    if (!IsKnown(member.Name, ProgramKnown))
                    {
                        throw Error(
                            "The property '" + member.Name + "' at " + path + " is not part of a program.",
                            path + "." + member.Name);
                    }
                }
                programs.Add(new OrgProgram(
                    String(item, "name", path + ".name"),
                    String(item, "description", path + ".description"),
                    String(item, "target_population", path + ".target_population"),
                    StringArray(item, "areas_served", path + ".areas_served")));
                index++;
            }
            return programs.AsReadOnly();
        }

        private static string String(JsonElement parent, string name, string path)
        {
            JsonElement property;
            if (!parent.TryGetProperty(name, out property))
            {
                return string.Empty;
            }
            if (property.ValueKind == JsonValueKind.Null)
            {
                return string.Empty;
            }
            if (property.ValueKind != JsonValueKind.String)
            {
                throw Error("The property at " + path + " is a string.", path);
            }
            string? value = property.GetString();
            if (value == null)
            {
                return string.Empty;
            }
            return value;
        }

        private static string TextOrNumber(JsonElement parent, string name, string path)
        {
            JsonElement property;
            if (!parent.TryGetProperty(name, out property))
            {
                return string.Empty;
            }
            if (property.ValueKind == JsonValueKind.Null)
            {
                return string.Empty;
            }
            if (property.ValueKind == JsonValueKind.String)
            {
                string? value = property.GetString();
                if (value == null)
                {
                    return string.Empty;
                }
                return value;
            }
            if (property.ValueKind == JsonValueKind.Number)
            {
                return property.GetRawText();
            }
            throw Error("The property at " + path + " is a string or a number.", path);
        }

        private static decimal Number(JsonElement parent, string name, string path)
        {
            JsonElement property;
            if (!parent.TryGetProperty(name, out property))
            {
                return 0m;
            }
            if (property.ValueKind == JsonValueKind.Null)
            {
                return 0m;
            }
            if (property.ValueKind != JsonValueKind.Number)
            {
                throw Error("The property at " + path + " is a number.", path);
            }
            decimal value;
            if (!property.TryGetDecimal(out value))
            {
                throw Error("The property at " + path + " is a number.", path);
            }
            return value;
        }

        private static IReadOnlyList<string> StringArray(JsonElement parent, string name, string path)
        {
            JsonElement property;
            if (!parent.TryGetProperty(name, out property))
            {
                return Array.Empty<string>();
            }
            if (property.ValueKind != JsonValueKind.Array)
            {
                throw Error("The property at " + path + " is an array of strings.", path);
            }
            List<string> values = new List<string>();
            int index = 0;
            foreach (JsonElement item in property.EnumerateArray())
            {
                string itemPath = path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                if (item.ValueKind != JsonValueKind.String)
                {
                    throw Error("The value at " + itemPath + " is a string.", itemPath);
                }
                string? value = item.GetString();
                if (value == null)
                {
                    throw Error("The value at " + itemPath + " is a string.", itemPath);
                }
                values.Add(value);
                index++;
            }
            return values.AsReadOnly();
        }

        private static bool IsKnown(string name, string[] known)
        {
            for (int i = 0; i < known.Length; i++)
            {
                if (string.Equals(known[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static GrantKitFormatException Error(string message, string path)
        {
            return new GrantKitFormatException(message, path, 0, 0);
        }
    }
}
