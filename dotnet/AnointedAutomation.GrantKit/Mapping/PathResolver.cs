// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// Walks a <see cref="DataPath"/> over program data and returns every matching value. The walk is rules only: no
    /// network, no culture and no clock, so the same path and the same data always give the same values in the same
    /// order. <c>[*]</c> and a filter can match many items, and every one of them is returned, flattened in document
    /// order, so an aggregate transform sees the whole set.
    ///
    /// <para>
    /// The first segment names a property of the program data root object. The root <c>profile</c> reads the
    /// organization profile, which this resolver does not carry, so it finds nothing.
    /// </para>
    /// </summary>
    public static class PathResolver
    {
        private const string ProfileRoot = "profile";

        private static readonly IReadOnlyList<JsonElement> NoValues =
            Array.AsReadOnly(new JsonElement[0]);

        /// <summary>Resolves one path over one program data object.</summary>
        /// <param name="path">The path. Not null.</param>
        /// <param name="programData">The program data root element.</param>
        /// <returns>Every matching value in document order, or the prefix where resolution stopped.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        public static PathResult Resolve(DataPath path, JsonElement programData)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            IReadOnlyList<DataPathSegment> segments = path.Segments;
            if (string.Equals(segments[0].Name, ProfileRoot, StringComparison.Ordinal))
            {
                return new PathResult(false, NoValues, ProfileRoot);
            }

            List<JsonElement> current = new List<JsonElement> { programData };
            for (int i = 0; i < segments.Count; i++)
            {
                List<JsonElement> next = new List<JsonElement>();
                for (int j = 0; j < current.Count; j++)
                {
                    Take(current[j], segments[i], next);
                }

                if (next.Count == 0)
                {
                    return new PathResult(false, NoValues, Prefix(segments, i));
                }

                current = next;
            }

            return new PathResult(true, current.AsReadOnly(), null);
        }

        private static void Take(JsonElement element, DataPathSegment segment, List<JsonElement> output)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            JsonElement value;
            if (!element.TryGetProperty(segment.Name, out value))
            {
                return;
            }

            Select(value, segment, output);
        }

        private static void Select(JsonElement value, DataPathSegment segment, List<JsonElement> output)
        {
            if (segment.selector == SelectorKind.NoSelector)
            {
                output.Add(value);
                return;
            }

            if (value.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            if (segment.selector == SelectorKind.Index)
            {
                if (segment.index < value.GetArrayLength())
                {
                    output.Add(value[segment.index]);
                }
                return;
            }

            if (segment.selector == SelectorKind.All)
            {
                foreach (JsonElement item in value.EnumerateArray())
                {
                    output.Add(item);
                }
                return;
            }

            if (segment.selector == SelectorKind.Filter)
            {
                foreach (JsonElement item in value.EnumerateArray())
                {
                    if (Matches(item, segment))
                    {
                        output.Add(item);
                    }
                }
            }
        }

        private static bool Matches(JsonElement item, DataPathSegment segment)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            string? filterName = segment.FilterName;
            if (filterName == null)
            {
                throw new ArgumentException("A filter segment names the property it compares.", nameof(segment));
            }

            JsonElement property;
            if (!item.TryGetProperty(filterName, out property))
            {
                return false;
            }

            string? text = StringForm(property);
            if (text == null)
            {
                return false;
            }

            return string.Equals(text, segment.FilterValue, StringComparison.Ordinal);
        }

        /// <summary>The text a filter compares: the decoded string value, or the raw number or boolean text.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The text, or null for an object, an array or null.</returns>
        private static string? StringForm(JsonElement element)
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

        private static string Prefix(IReadOnlyList<DataPathSegment> segments, int last)
        {
            string text = string.Empty;
            for (int i = 0; i <= last; i++)
            {
                if (i > 0)
                {
                    text = text + ".";
                }

                text = text + segments[i].ToString();
            }

            return text;
        }
    }
}
