// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// Resolves a <see cref="DataPath"/> against program data. Every selector that matches many values keeps all of
    /// them, flattened in document order, because aggregate transforms need the whole set. Resolution never throws for
    /// data that does not match: it says where it stopped.
    /// </summary>
    public static class PathResolver
    {
        /// <summary>Resolves a path against a program-data document.</summary>
        /// <param name="path">The path to resolve. Not null.</param>
        /// <param name="programData">The document to read; it must be a JSON object.</param>
        /// <returns>The values the path reached, or the prefix where it stopped.</returns>
        /// <exception cref="ArgumentNullException">The path is null.</exception>
        public static PathResult Resolve(DataPath path, JsonElement programData)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }
            if (programData.ValueKind != JsonValueKind.Object)
            {
                return PathResult.FromFailure(string.Empty);
            }
            if (string.Equals(path.Root, "profile", StringComparison.Ordinal))
            {
                // #877 adds the organization profile; until then a profile path reaches nothing.
                return PathResult.FromFailure("profile");
            }
            List<JsonElement> current = new List<JsonElement>();
            current.Add(programData);
            IReadOnlyList<DataPathSegment> segments = path.Segments;
            for (int i = 0; i < segments.Count; i++)
            {
                DataPathSegment segment = segments[i];
                List<JsonElement> next = new List<JsonElement>();
                for (int k = 0; k < current.Count; k++)
                {
                    JsonElement element = current[k];
                    if (element.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }
                    JsonElement property;
                    if (!element.TryGetProperty(segment.Name, out property))
                    {
                        continue;
                    }
                    Take(segment, property, next);
                }
                if (next.Count == 0)
                {
                    return PathResult.FromFailure(path.Prefix(i + 1));
                }
                current = next;
            }
            return PathResult.FromValues(current);
        }

        private static void Take(DataPathSegment segment, JsonElement value, List<JsonElement> next)
        {
            if (segment.selector == SelectorKind.NoSelector)
            {
                next.Add(value);
                return;
            }
            if (value.ValueKind != JsonValueKind.Array)
            {
                return;
            }
            if (segment.selector == SelectorKind.All)
            {
                foreach (JsonElement item in value.EnumerateArray())
                {
                    next.Add(item);
                }
                return;
            }
            if (segment.selector == SelectorKind.Index)
            {
                int index = segment.index;
                if (index < value.GetArrayLength())
                {
                    next.Add(value[index]);
                }
                return;
            }
            string? filterName = segment.FilterName;
            string? filterValue = segment.FilterValue;
            if (filterName == null || filterValue == null)
            {
                return;
            }
            foreach (JsonElement item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }
                JsonElement property;
                if (!item.TryGetProperty(filterName, out property))
                {
                    continue;
                }
                string? text = StringForm(property);
                if (text == null)
                {
                    continue;
                }
                if (string.Equals(text, filterValue, StringComparison.Ordinal))
                {
                    next.Add(item);
                }
            }
        }

        /// <summary>Reads the string form of a property value a filter compares.</summary>
        /// <param name="value">The property value.</param>
        /// <returns>The JSON string, the raw text of a number or a boolean, or null for a shape a filter never matches.</returns>
        internal static string? StringForm(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
            if (value.ValueKind == JsonValueKind.Number)
            {
                return value.GetRawText();
            }
            if (value.ValueKind == JsonValueKind.True)
            {
                return "true";
            }
            if (value.ValueKind == JsonValueKind.False)
            {
                return "false";
            }
            return null;
        }
    }
}
