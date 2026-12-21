// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Loads a sensitive-category pack from its JSON, so an organization defines a sensitive category as data and not as
    /// code: its name, the phrases and patterns that mark it, how many hits one sentence or paragraph needs and whether a
    /// match masks the unit or refuses the prompt. The JSON has exactly five fields and every failure is an
    /// <see cref="ArgumentException"/> that names the pack and the field, so a hand-written pack never half loads.
    /// </summary>
    /// <remarks>
    /// <para>The shape, with the exact field names:</para>
    /// <code>
    /// { "category": "pastoral-care", "action": "mask-sentence", "phrases": ["confession"], "patterns": [], "minHits": 2 }
    /// </code>
    /// <para>
    /// <c>category</c> matches <c>^[a-z][a-z0-9-]{0,47}$</c>; <c>action</c> is <c>mask-sentence</c>,
    /// <c>mask-paragraph</c> or <c>block</c>; <c>phrases</c> holds at least one entry; <c>patterns</c> may be empty; and
    /// <c>minHits</c> is at least 1. An unknown property fails, so a misspelled field never falls back to a default.
    /// </para>
    /// <para>
    /// The two example packs are embedded in this package as sample data. They are examples, not complete vocabularies,
    /// and an organization supplies its own pack for its own policy.
    /// </para>
    /// </remarks>
    public static partial class CategoryPackLoader
    {
        private const string FieldPrefix = ": field '";

        /// <summary>The example pack for medical notes.</summary>
        public const string Medical = "medical";

        /// <summary>The example pack for pastoral care and counseling notes.</summary>
        public const string PastoralCounseling = "pastoral-counseling";
        private const string ResourcePrefix = "AnointedAutomation.AiUseGuard.Packs.";
        private const string ResourceSuffix = ".example.json";

        private static readonly string[] Fields = new string[] { "category", "action", "phrases", "patterns", "minHits" };

        private static readonly LogSource Log = LogMessage.For(typeof(CategoryPackLoader).FullName ?? throw new InvalidOperationException("Missing loader category."));

        private static readonly RegexOptions PatternOptions =
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

        /// <summary>Loads one pack from its JSON.</summary>
        /// <param name="json">The pack JSON. Not null or blank.</param>
        /// <returns>The checked pack.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The JSON is blank or malformed, the root is not an object, a field is missing or unknown, or a field breaks its
        /// rule. The message names the pack and the field.
        /// </exception>
        public static CategoryPack FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("A category pack needs its JSON.", nameof(json));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json);
            }
            catch (JsonException ex)
            {
                Log.Warning("Category pack JSON is malformed", ex);
                throw new ArgumentException("Category pack JSON is malformed.", nameof(json), ex);
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException(
                        "Category pack '(unnamed)': the JSON must be an object.",
                        nameof(json));
                }

                string label = RootLabel(root);
                RequireFiveFields(root, label, nameof(json));

                string category = ReadCategory(root, label, nameof(json));
                string pack = "Category pack '" + category + "'";
                CategoryAction action = ReadAction(root, pack, nameof(json));
                IReadOnlyList<string> phrases = ReadPhrases(root, pack, nameof(json));
                IReadOnlyList<Regex> patterns = ReadPatterns(root, pack, category, nameof(json));
                int minHits = ReadMinHits(root, pack, nameof(json));

                return new CategoryPack(category, action, phrases, patterns, minHits);
            }
        }

        /// <summary>Loads one of the two example packs that ship in this package.</summary>
        /// <param name="name">
        /// <see cref="PastoralCounseling"/> or <see cref="Medical"/>. The packs are examples, not complete vocabularies.
        /// </param>
        /// <returns>The checked pack.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is neither example name.</exception>
        /// <exception cref="InvalidOperationException">The package is missing the embedded resource.</exception>
        public static CategoryPack LoadExample(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            if (!string.Equals(name, PastoralCounseling, StringComparison.Ordinal)
                && !string.Equals(name, Medical, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "An example category pack is '" + PastoralCounseling + "' or '" + Medical + "'.",
                    nameof(name));
            }

            string resource = ResourcePrefix + name + ResourceSuffix;
            Stream resourceStream = ReadResource(resource);
            using (resourceStream)
            {
                using (StreamReader reader = new StreamReader(resourceStream, Encoding.UTF8))
                {
                    return FromJson(reader.ReadToEnd());
                }
            }
        }

        /// <summary>The rule a pack category name matches.</summary>
        /// <returns>The compiled pattern.</returns>
        [GeneratedRegex("^[a-z][a-z0-9-]{0,47}$", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex CategoryName();

        /// <summary>Tells whether a JSON property is one of the five pack fields.</summary>
        /// <param name="name">The property name.</param>
        /// <returns>True for a pack field.</returns>
        private static bool IsField(string name)
        {
            for (int i = 0; i < Fields.Length; i++)
            {
                if (string.Equals(Fields[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Builds the message for a rejected pattern, after the catch logged the cause.</summary>
        /// <param name="pack">The message prefix.</param>
        /// <param name="index">The position of the pattern in the pack.</param>
        /// <returns>The message, which names the pack and the pattern position.</returns>
        private static string PatternMessage(string pack, int index)
        {
            return pack + ": field 'patterns[" + index.ToString(CultureInfo.InvariantCulture)
                + "]' is not a regular expression this guard can run.";
        }

        /// <summary>Reads the action.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="pack">The message prefix.</param>
        /// <returns>The action.</returns>
        /// <exception cref="ArgumentException">The action is not one of the three names.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static CategoryAction ReadAction(JsonElement root, string pack, string parameterName)
        {
            string action = ReadString(root, "action", pack, parameterName);
            if (string.Equals(action, "mask-sentence", StringComparison.Ordinal))
            {
                return CategoryAction.MaskSentence;
            }
            if (string.Equals(action, "mask-paragraph", StringComparison.Ordinal))
            {
                return CategoryAction.MaskParagraph;
            }
            if (string.Equals(action, "block", StringComparison.Ordinal))
            {
                return CategoryAction.Block;
            }

            throw new ArgumentException(
                pack + ": field 'action' must be mask-sentence, mask-paragraph or block.",
                parameterName);
        }

        /// <summary>Reads the category and checks its name.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="label">The message prefix.</param>
        /// <returns>The category name.</returns>
        /// <exception cref="ArgumentException">The category is not a string or does not match the name rule.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static string ReadCategory(JsonElement root, string label, string parameterName)
        {
            string category = ReadString(root, "category", label, parameterName);
            if (!CategoryName().IsMatch(category))
            {
                throw new ArgumentException(
                    label + ": field 'category' must match ^[a-z][a-z0-9-]{0,47}$.",
                    parameterName);
            }

            return category;
        }

        /// <summary>Reads the hit threshold.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="pack">The message prefix.</param>
        /// <returns>The threshold, at least 1.</returns>
        /// <exception cref="ArgumentException">The threshold is not a whole number or is below 1.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static int ReadMinHits(JsonElement root, string pack, string parameterName)
        {
            JsonElement field = root.GetProperty("minHits");
            int minHits;
            if (field.ValueKind != JsonValueKind.Number || !field.TryGetInt32(out minHits))
            {
                throw new ArgumentException(pack + ": field 'minHits' must be a whole number.", parameterName);
            }
            if (minHits < 1)
            {
                throw new ArgumentException(pack + ": field 'minHits' must be at least 1.", parameterName);
            }

            return minHits;
        }

        /// <summary>Reads and compiles the patterns, which may be empty.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="pack">The message prefix.</param>
        /// <param name="category">The category name the pack reports, for the log row of a rejected pattern.</param>
        /// <returns>The compiled patterns, in the order the JSON gives them.</returns>
        /// <exception cref="ArgumentException">The list is not an array, or an entry is not a pattern the guard can run.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static IReadOnlyList<Regex> ReadPatterns(JsonElement root, string pack, string category, string parameterName)
        {
            JsonElement field = root.GetProperty("patterns");
            if (field.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException(pack + ": field 'patterns' must be an array of strings.", parameterName);
            }

            List<Regex> patterns = new List<Regex>();
            int index = 0;
            foreach (JsonElement item in field.EnumerateArray())
            {
                string where = pack + ": field 'patterns[" + index.ToString(CultureInfo.InvariantCulture) + "]'";
                if (item.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException(where + " must be a string.", parameterName);
                }

                string? pattern = item.GetString();
                if (string.IsNullOrWhiteSpace(pattern))
                {
                    throw new ArgumentException(where + " must not be blank.", parameterName);
                }

                Regex compiled;
                try
                {
                    compiled = new Regex(pattern, PatternOptions);
                }
                catch (RegexParseException ex)
                {
                    Log.Warning("Category pack pattern rejected", ex, ("pack", category), ("index", index));
                    throw new ArgumentException(PatternMessage(pack, index), parameterName, ex);
                }
                catch (NotSupportedException ex)
                {
                    Log.Warning("Category pack pattern rejected", ex, ("pack", category), ("index", index));
                    throw new ArgumentException(PatternMessage(pack, index), parameterName, ex);
                }

                patterns.Add(compiled);
                index++;
            }

            return patterns.AsReadOnly();
        }

        /// <summary>Reads and trims the phrases.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="pack">The message prefix.</param>
        /// <returns>The phrases, in the order the JSON gives them.</returns>
        /// <exception cref="ArgumentException">The list is empty, is not an array or holds a blank entry.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static IReadOnlyList<string> ReadPhrases(JsonElement root, string pack, string parameterName)
        {
            JsonElement field = root.GetProperty("phrases");
            if (field.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException(pack + ": field 'phrases' must be an array of strings.", parameterName);
            }

            List<string> phrases = new List<string>();
            int index = 0;
            foreach (JsonElement item in field.EnumerateArray())
            {
                string where = pack + ": field 'phrases[" + index.ToString(CultureInfo.InvariantCulture) + "]'";
                if (item.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException(where + " must be a string.", parameterName);
                }

                string? phrase = item.GetString();
                if (string.IsNullOrWhiteSpace(phrase))
                {
                    throw new ArgumentException(where + " must not be blank.", parameterName);
                }

                phrases.Add(phrase.Trim());
                index++;
            }

            if (phrases.Count == 0)
            {
                throw new ArgumentException(pack + ": field 'phrases' needs at least one phrase.", parameterName);
            }

            return phrases.AsReadOnly();
        }

        /// <summary>Opens one embedded example pack.</summary>
        /// <param name="resource">The full logical resource name.</param>
        /// <returns>The open stream, which the caller closes.</returns>
        /// <exception cref="InvalidOperationException">The package does not carry the resource.</exception>
        private static Stream ReadResource(string resource)
        {
            Stream? resourceStream = typeof(CategoryPackLoader).Assembly.GetManifestResourceStream(resource);
            if (resourceStream == null)
            {
                throw new InvalidOperationException(
                    "The embedded category pack '" + resource + "' is missing from the package.");
            }

            return resourceStream;
        }

        /// <summary>Reads a field that must be a non-blank string.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="name">The field name.</param>
        /// <param name="pack">The message prefix.</param>
        /// <returns>The trimmed text.</returns>
        /// <exception cref="ArgumentException">The field is not a string or is blank.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static string ReadString(JsonElement root, string name, string pack, string parameterName)
        {
            JsonElement field = root.GetProperty(name);
            if (field.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException(pack + FieldPrefix + name + "' must be a string.", parameterName);
            }

            string? value = field.GetString();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(pack + FieldPrefix + name + "' must not be blank.", parameterName);
            }

            return value.Trim();
        }

        /// <summary>Requires exactly the five pack fields, so a misspelled or unknown field fails.</summary>
        /// <param name="root">The JSON root.</param>
        /// <param name="label">The message prefix.</param>
        /// <exception cref="ArgumentException">A field is unknown or missing.</exception>
        /// <param name="parameterName">The public argument that supplied the JSON.</param>
        private static void RequireFiveFields(JsonElement root, string label, string parameterName)
        {
            string? unknown = root.EnumerateObject().Select(property => property.Name).FirstOrDefault(name => !IsField(name));
            if (unknown != null)
            {
                throw new ArgumentException(
                    label + FieldPrefix + unknown
                    + "' is not one of category, action, phrases, patterns, minHits.",
                    parameterName);
            }

            for (int i = 0; i < Fields.Length; i++)
            {
                JsonElement ignored;
                if (!root.TryGetProperty(Fields[i], out ignored))
                {
                    throw new ArgumentException(label + FieldPrefix + Fields[i] + "' is missing.", parameterName);
                }
            }
        }

        /// <summary>Names the pack for an error: its category when the JSON states one, otherwise <c>(unnamed)</c>.</summary>
        /// <param name="root">The JSON root.</param>
        /// <returns>The message prefix, for example <c>Category pack 'pastoral-care'</c>.</returns>
        private static string RootLabel(JsonElement root)
        {
            JsonElement category;
            if (root.TryGetProperty("category", out category) && category.ValueKind == JsonValueKind.String)
            {
                string? categoryName = category.GetString();
                if (!string.IsNullOrWhiteSpace(categoryName))
                {
                    return "Category pack '" + categoryName + "'";
                }
            }

            return "Category pack '(unnamed)'";
        }
    }
}
