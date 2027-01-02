// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// The whole bank as schema-versioned JSON. An export is <see cref="AnswerBank.ToJson"/>, and an import reads that
    /// text into an empty store. Unknown properties, another schema version, a value of the wrong type and a word count
    /// that does not match its text are refused with a <see cref="GrantKitFormatException"/> that names the JSON path;
    /// malformed JSON is refused with the <see cref="JsonException"/> of the parser, which carries the position.
    /// </summary>
    public static class AnswerBankJson
    {

        private const string AaDuplicateLiteral1 = ".createdAt";
        private const string PropertyPrefix = "The property at ";

        private static readonly string[] AnswerProperties = { "id", "title", "tags", "latestVersion", "retired", "versions" };

        private static readonly string[] RootProperties = { "schemaVersion", "answers" };

        private static readonly string[] VersionProperties =
            { "version", "text", "authorLabel", "createdAt", "wordCount", "usedForNote" };

        /// <summary>Exports the whole bank as JSON.</summary>
        /// <param name="bank">The bank to export.</param>
        /// <returns>The JSON text, the same bytes for the same bank.</returns>
        /// <exception cref="ArgumentNullException">The bank is null.</exception>
        public static string Export(AnswerBank bank)
        {
            if (bank == null)
            {
                throw new ArgumentNullException(nameof(bank));
            }
            return bank.ToJson();
        }

        /// <summary>Imports a bank file into an empty store.</summary>
        /// <param name="json">The JSON text to read.</param>
        /// <param name="store">The store to fill. It must be empty.</param>
        /// <param name="clock">The clock of the new bank.</param>
        /// <returns>The bank over the filled store.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The store already holds an answer.</exception>
        /// <exception cref="GrantKitFormatException">The JSON is a bank file with an unknown property, another schema version or a broken value.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static AnswerBank Import(string json, IAnswerBankStore store, IGrantClock clock)
        {
            ArgumentNullException.ThrowIfNull(json);
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(clock);
            int held = store.All().Count;
            if (held != 0)
            {
                throw new ArgumentException(
                    "An import needs an empty store; this one holds "
                    + held.ToString(CultureInfo.InvariantCulture)
                    + " answers.",
                    nameof(store));
            }
            Dictionary<string, JsonSpot> spots = BankJsonPositions.Read(json);
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new GrantKitFormatException("A bank file holds one JSON object.", "$", 1, 1);
                }
                RequireOnlyProperties(root, "$", RootProperties, spots);
                int schemaVersion = ReadInt(Required(root, "schemaVersion", "$", spots), "$.schemaVersion", spots);
                if (schemaVersion != AnswerBank.SchemaVersion)
                {
                    throw Error(
                        "The schemaVersion must be "
                        + AnswerBank.SchemaVersion.ToString(CultureInfo.InvariantCulture)
                        + ", not "
                        + schemaVersion.ToString(CultureInfo.InvariantCulture)
                        + ".",
                        "$.schemaVersion",
                        spots);
                }
                JsonElement answersElement = Required(root, "answers", "$", spots);
                if (answersElement.ValueKind != JsonValueKind.Array)
                {
                    throw Error("The property at $.answers must be an array.", "$.answers", spots);
                }
                List<Answer> answers = new List<Answer>();
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                int index = 0;
                foreach (JsonElement answerElement in answersElement.EnumerateArray())
                {
                    string path = "$.answers[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                    Answer answer = ReadAnswer(answerElement, path, spots);
                    if (!ids.Add(answer.Id))
                    {
                        throw Error("The answer id '" + answer.Id + "' appears twice.", path + ".id", spots);
                    }
                    answers.Add(answer);
                    index++;
                }
                for (int i = 0; i < answers.Count; i++)
                {
                    store.Save(answers[i]);
                }
                return new AnswerBank(store, clock);
            }
        }

        private static GrantKitFormatException Error(
            string message,
            string path,
            Dictionary<string, JsonSpot> spots)
        {
            JsonSpot spot;
            if (spots.TryGetValue(path, out spot))
            {
                return new GrantKitFormatException(message, path, spot.line, spot.column);
            }
            return new GrantKitFormatException(message, path, 0, 0);
        }

        private static Answer ReadAnswer(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw Error("The answer at " + path + " must be an object.", path, spots);
            }
            RequireOnlyProperties(element, path, AnswerProperties, spots);
            string id = ReadString(Required(element, "id", path, spots), path + ".id", spots);
            if (string.IsNullOrWhiteSpace(id))
            {
                throw Error("The id at " + path + ".id is blank.", path + ".id", spots);
            }
            if (!IdRules.IsValid(id))
            {
                throw Error(
                    "The id at " + path + ".id must match " + IdRules.DisplayPattern + ".",
                    path + ".id",
                    spots);
            }
            string title = ReadString(Required(element, "title", path, spots), path + ".title", spots);
            if (string.IsNullOrWhiteSpace(title))
            {
                throw Error("The title at " + path + ".title is blank.", path + ".title", spots);
            }
            List<string> tags = ReadTags(element, path, spots);
            int latestVersion = ReadInt(Required(element, "latestVersion", path, spots), path + ".latestVersion", spots);
            bool retired = ReadBool(Required(element, "retired", path, spots), path + ".retired", spots);
            List<AnswerVersion> versions = ReadVersions(element, path, spots);
            if (latestVersion < 1 || latestVersion > versions.Count)
            {
                throw Error(
                    "The latestVersion at "
                    + path
                    + ".latestVersion must be one of the versions, 1 to "
                    + versions.Count.ToString(CultureInfo.InvariantCulture)
                    + ".",
                    path + ".latestVersion",
                    spots);
            }
            return new Answer(id, title, tags, versions, latestVersion, retired);
        }

        private static bool ReadBool(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (element.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            throw Error(PropertyPrefix + path + " must be true or false.", path, spots);
        }

        private static int ReadInt(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind != JsonValueKind.Number)
            {
                throw Error(PropertyPrefix + path + " must be a whole number.", path, spots);
            }
            int value;
            if (!element.TryGetInt32(out value))
            {
                throw Error(PropertyPrefix + path + " must be a whole number that fits an int.", path, spots);
            }
            return value;
        }

        private static string? ReadNullableString(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
            return ReadString(element, path, spots);
        }

        private static string ReadString(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw Error(PropertyPrefix + path + " must be a string.", path, spots);
            }
            string? value = element.GetString();
            if (value == null)
            {
                throw Error(PropertyPrefix + path + " must be a string.", path, spots);
            }
            return value;
        }

        private static List<string> ReadStringArray(
            JsonElement element,
            string path,
            Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind != JsonValueKind.Array)
            {
                throw Error(PropertyPrefix + path + " must be an array of strings.", path, spots);
            }
            List<string> values = new List<string>();
            int index = 0;
            foreach (JsonElement item in element.EnumerateArray())
            {
                values.Add(ReadString(item, path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]", spots));
                index++;
            }
            return values;
        }

        private static List<string> ReadTags(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            List<string> tags = ReadStringArray(Required(element, "tags", path, spots), path + ".tags", spots);
            for (int i = 0; i < tags.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(tags[i]))
                {
                    throw Error(
                        "The tag at "
                        + path
                        + ".tags["
                        + i.ToString(CultureInfo.InvariantCulture)
                        + "] is blank.",
                        path + ".tags[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        spots);
                }
            }
            return tags;
        }

        private static AnswerVersion ReadVersion(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw Error("The version at " + path + " must be an object.", path, spots);
            }
            RequireOnlyProperties(element, path, VersionProperties, spots);
            int number = ReadInt(Required(element, "version", path, spots), path + ".version", spots);
            string text = ReadString(Required(element, "text", path, spots), path + ".text", spots);
            if (string.IsNullOrWhiteSpace(text))
            {
                throw Error("The text at " + path + ".text is blank.", path + ".text", spots);
            }
            string authorLabel = ReadString(Required(element, "authorLabel", path, spots), path + ".authorLabel", spots);
            if (string.IsNullOrWhiteSpace(authorLabel))
            {
                throw Error("The authorLabel at " + path + ".authorLabel is blank.", path + ".authorLabel", spots);
            }
            string createdAtText = ReadString(Required(element, "createdAt", path, spots), path + AaDuplicateLiteral1, spots);
            DateTimeOffset createdDate;
            if (!DateTimeOffset.TryParseExact(
                    createdAtText,
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out createdDate))
            {
                throw Error(
                    "The createdAt at " + path + ".createdAt must be an ISO 8601 instant written by ToJson.",
                    path + AaDuplicateLiteral1,
                    spots);
            }
            if (createdDate.Offset != TimeSpan.Zero)
            {
                throw Error(
                    "The createdAt at " + path + ".createdAt must use a zero offset.",
                    path + AaDuplicateLiteral1,
                    spots);
            }
            string? usedForNote = ReadNullableString(
                Required(element, "usedForNote", path, spots),
                path + ".usedForNote",
                spots);
            int wordCount = ReadInt(Required(element, "wordCount", path, spots), path + ".wordCount", spots);
            AnswerVersion version = new AnswerVersion(number, text, authorLabel, createdDate, usedForNote);
            if (version.wordCount != wordCount)
            {
                throw Error(
                    "The wordCount at "
                    + path
                    + ".wordCount is "
                    + wordCount.ToString(CultureInfo.InvariantCulture)
                    + ", but the text holds "
                    + version.wordCount.ToString(CultureInfo.InvariantCulture)
                    + " words.",
                    path + ".wordCount",
                    spots);
            }
            return version;
        }

        private static List<AnswerVersion> ReadVersions(JsonElement element, string path, Dictionary<string, JsonSpot> spots)
        {
            JsonElement versionsElement = Required(element, "versions", path, spots);
            if (versionsElement.ValueKind != JsonValueKind.Array)
            {
                throw Error("The versions at " + path + ".versions must be an array.", path + ".versions", spots);
            }
            List<AnswerVersion> versions = new List<AnswerVersion>();
            int index = 0;
            foreach (JsonElement versionElement in versionsElement.EnumerateArray())
            {
                string versionPath = path + ".versions[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                versions.Add(ReadVersion(versionElement, versionPath, spots));
                index++;
            }
            for (int i = 0; i < versions.Count; i++)
            {
                if (versions[i].version != i + 1)
                {
                    throw Error(
                        "The versions of an answer are numbered 1 up with no gap, and "
                        + path
                        + ".versions holds version "
                        + versions[i].version.ToString(CultureInfo.InvariantCulture)
                        + " at position "
                        + (i + 1).ToString(CultureInfo.InvariantCulture)
                        + ".",
                        path + ".versions",
                        spots);
                }
            }
            return versions;
        }

        private static JsonElement Required(
            JsonElement parent,
            string name,
            string parentPath,
            Dictionary<string, JsonSpot> spots)
        {
            JsonElement found;
            if (!parent.TryGetProperty(name, out found))
            {
                throw Error(
                    "The object at " + parentPath + " needs the property '" + name + "'.",
                    parentPath + "." + name,
                    spots);
            }
            return found;
        }

        private static void RequireOnlyProperties(
            JsonElement element,
            string path,
            string[] allowed,
            Dictionary<string, JsonSpot> spots)
        {
            string? unknown = element.EnumerateObject().Select(property => property.Name)
                .FirstOrDefault(name => !allowed.Contains(name, StringComparer.Ordinal));
            if (unknown != null)
            {
                string propertyPath = path + "." + unknown;
                throw Error("Unknown property '" + unknown + "' at " + propertyPath + ".", propertyPath, spots);
            }
        }
    }
}
