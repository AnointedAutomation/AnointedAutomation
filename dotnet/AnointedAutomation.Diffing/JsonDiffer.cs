// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// Compares two JSON trees and reports the differences by JSON Pointer path.
    /// </summary>
    public static class JsonDiffer
    {
        private const char PointerSeparator = '/';

        /// <summary>
        /// Computes the changes from <paramref name="before"/> to <paramref name="after"/>.
        /// </summary>
        /// <param name="before">The starting JSON tree, or null.</param>
        /// <param name="after">The target JSON tree, or null.</param>
        /// <param name="options">The diff options, including array key mappings.</param>
        /// <returns>The changes in deterministic path order. A missing key and a null value are distinct changes.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">An array keyed by a property has a duplicate or missing key.</exception>
        public static IReadOnlyList<JsonChange> Diff(JsonNode? before, JsonNode? after, JsonDiffOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            List<JsonChange> changes = new List<JsonChange>();
            DiffNode(before, before != null, after, after != null, string.Empty, options, changes);
            changes.Sort(CompareByPath);
            return changes;
        }

        private static Dictionary<string, int> BuildKeyMap(JsonArray array, string path, string keyProp)
        {
            Dictionary<string, int> map = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < array.Count; i++)
            {
                string? key = KeyText(array[i], keyProp);

                if (key == null)
                {
                    throw new ArgumentException(
                        "The array at pointer '" + path + "' has an element without the key property '" + keyProp + "'.",
                        nameof(keyProp));
                }

                if (map.ContainsKey(key))
                {
                    throw new ArgumentException(
                        "The array at pointer '" + path + "' has a duplicate key '" + key + "' for property '" + keyProp + "'.",
                        nameof(keyProp));
                }

                map[key] = i;
            }

            return map;
        }

        private static string ChildPath(string path, string segment)
        {
            return path.Length == 0 ? PointerSeparator + segment : path + PointerSeparator + segment;
        }

        private static int CompareByPath(JsonChange left, JsonChange right)
        {
            return string.CompareOrdinal(left.Path, right.Path);
        }

        private static void DiffArray(JsonArray before, JsonArray after, string path, JsonDiffOptions options, List<JsonChange> changes)
        {
            string? keyProp = FindKeyProp(path, options);

            if (keyProp != null)
            {
                DiffKeyedArray(before, after, path, keyProp, options, changes);
            }
            else
            {
                DiffIndexedArray(before, after, path, options, changes);
            }
        }

        private static void DiffIndexedArray(JsonArray before, JsonArray after, string path, JsonDiffOptions options, List<JsonChange> changes)
        {
            int count = before.Count > after.Count ? before.Count : after.Count;

            for (int i = 0; i < count; i++)
            {
                bool beforeExists = i < before.Count;
                bool afterExists = i < after.Count;

                if (!beforeExists && !afterExists)
                {
                    continue;
                }

                JsonNode? beforeValue = beforeExists ? before[i] : null;
                JsonNode? afterValue = afterExists ? after[i] : null;
                string childPath = ChildPath(path, i.ToString(CultureInfo.InvariantCulture));
                DiffNode(beforeValue, beforeExists, afterValue, afterExists, childPath, options, changes);
            }
        }

        private static void DiffKeyedArray(JsonArray before, JsonArray after, string path, string keyProp, JsonDiffOptions options, List<JsonChange> changes)
        {
            Dictionary<string, int> beforeMap = BuildKeyMap(before, path, keyProp);
            Dictionary<string, int> afterMap = BuildKeyMap(after, path, keyProp);

            HashSet<string> allKeys = new HashSet<string>(beforeMap.Keys, StringComparer.Ordinal);
            foreach (string key in afterMap.Keys)
            {
                allKeys.Add(key);
            }

            List<string> sorted = new List<string>(allKeys);
            sorted.Sort(StringComparer.Ordinal);

            foreach (string key in sorted)
            {
                bool beforeHas = beforeMap.TryGetValue(key, out int beforeIndex);
                bool afterHas = afterMap.TryGetValue(key, out int afterIndex);
                string childPath = ChildPath(path, Escape(key));

                JsonNode? beforeValue = beforeHas ? before[beforeIndex] : null;
                JsonNode? afterValue = afterHas ? after[afterIndex] : null;
                DiffNode(beforeValue, beforeHas, afterValue, afterHas, childPath, options, changes);
            }
        }

        private static void DiffNode(
            JsonNode? before,
            bool beforeExists,
            JsonNode? after,
            bool afterExists,
            string path,
            JsonDiffOptions options,
            List<JsonChange> changes)
        {
            if (HandleExistence(before, beforeExists, after, afterExists, path, changes))
            {
                return;
            }

            if (before == null && after == null)
            {
                return;
            }

            if (before == null || after == null)
            {
                changes.Add(new JsonChange(path, ChangeKind.Changed, true, before, true, after));
                return;
            }

            if (TryDiffStructured(before, after, path, options, changes))
            {
                return;
            }

            if (TryDiffScalars(before, after, path, changes))
            {
                return;
            }

            changes.Add(new JsonChange(path, ChangeKind.Changed, true, before, true, after));
        }

        private static void DiffObject(JsonObject before, JsonObject after, string path, JsonDiffOptions options, List<JsonChange> changes)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, JsonNode?> pair in before)
            {
                names.Add(pair.Key);
            }

            foreach (KeyValuePair<string, JsonNode?> pair in after)
            {
                names.Add(pair.Key);
            }

            List<string> sorted = new List<string>(names);
            sorted.Sort(StringComparer.Ordinal);

            foreach (string name in sorted)
            {
                bool beforeHas = before.TryGetPropertyValue(name, out JsonNode? beforeValue);
                bool afterHas = after.TryGetPropertyValue(name, out JsonNode? afterValue);
                string childPath = ChildPath(path, Escape(name));

                DiffNode(beforeValue, beforeHas, afterValue, afterHas, childPath, options, changes);
            }
        }

        /// <summary>
        /// Escapes a JSON Pointer segment: <c>~</c> becomes <c>~0</c> and <c>/</c> becomes <c>~1</c>.
        /// </summary>
        /// <param name="segment">The segment to escape.</param>
        /// <returns>The escaped segment.</returns>
        private static string Escape(string segment)
        {
            return segment.Replace("~", "~0").Replace("/", "~1");
        }

        private static string? FindKeyProp(string path, JsonDiffOptions options)
        {
            if (options.ArrayKeysByPointer == null)
            {
                return null;
            }

            string[] pathSegs = Segments(path);

            foreach (KeyValuePair<string, string> pair in options.ArrayKeysByPointer)
            {
                string[] patSegs = Segments(pair.Key);

                if (patSegs.Length != pathSegs.Length)
                {
                    continue;
                }

                bool match = true;

                for (int i = 0; i < patSegs.Length; i++)
                {
                    if (!string.Equals(patSegs[i], "*", StringComparison.Ordinal) && !string.Equals(patSegs[i], pathSegs[i], StringComparison.Ordinal))
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    return pair.Value;
                }
            }

            return null;
        }

        private static bool HandleExistence(
            JsonNode? before,
            bool beforeExists,
            JsonNode? after,
            bool afterExists,
            string path,
            List<JsonChange> changes)
        {
            if (!beforeExists && !afterExists)
            {
                return true;
            }

            if (!beforeExists)
            {
                changes.Add(new JsonChange(path, ChangeKind.Added, false, null, true, after));
                return true;
            }

            if (!afterExists)
            {
                changes.Add(new JsonChange(path, ChangeKind.Removed, true, before, false, null));
                return true;
            }

            return false;
        }

        private static bool IsComposite(JsonNode node)
        {
            JsonValueKind kind = node.GetValueKind();
            return kind == JsonValueKind.Object || kind == JsonValueKind.Array;
        }

        private static string? KeyText(JsonNode? element, string keyProp)
        {
            if (element != null && element.GetValueKind() == JsonValueKind.Object)
            {
                JsonObject obj = element.AsObject();
                if (obj.TryGetPropertyValue(keyProp, out JsonNode? keyNode) && keyNode != null)
                {
                    return keyNode.ToJsonString();
                }
            }

            return null;
        }

        private static string[] Segments(string pointer)
        {
            if (pointer.Length == 0)
            {
                return Array.Empty<string>();
            }

            return pointer.Substring(1).Split('/');
        }

        private static bool TryDiffScalars(JsonNode before, JsonNode after, string path, List<JsonChange> changes)
        {
            if (IsComposite(before) || IsComposite(after))
            {
                return false;
            }

            if (!ValuesEqual(before.AsValue(), after.AsValue()))
            {
                changes.Add(new JsonChange(path, ChangeKind.Changed, true, before, true, after));
            }

            return true;
        }

        private static bool TryDiffStructured(JsonNode before, JsonNode after, string path, JsonDiffOptions options, List<JsonChange> changes)
        {
            JsonValueKind beforeKind = before.GetValueKind();
            JsonValueKind afterKind = after.GetValueKind();

            if (beforeKind == JsonValueKind.Object && afterKind == JsonValueKind.Object)
            {
                DiffObject(before.AsObject(), after.AsObject(), path, options, changes);
                return true;
            }

            if (beforeKind == JsonValueKind.Array && afterKind == JsonValueKind.Array)
            {
                DiffArray(before.AsArray(), after.AsArray(), path, options, changes);
                return true;
            }

            return false;
        }

        private static bool ValuesEqual(JsonValue before, JsonValue after)
        {
            string beforeText = before.ToJsonString();
            string afterText = after.ToJsonString();

            if (decimal.TryParse(beforeText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal beforeValue)
                && decimal.TryParse(afterText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal afterValue))
            {
                return beforeValue == afterValue;
            }

            return string.Equals(beforeText, afterText, StringComparison.Ordinal);
        }
    }
}
