// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.ProgramData
{
    /// <summary>
    /// A path into a program-data document, parsed once and resolved many times. The grammar is a dotted list of names,
    /// where a name may take one selector: an array index or an equality filter on the items of an array.
    /// <para>
    /// <c>path   := step ('.' step)*</c><br/>
    /// <c>step   := name selector?</c><br/>
    /// <c>name   := (letter | digit | '_' | '-')+</c><br/>
    /// <c>selector := '[' (digits | name '=' value) ']'</c><br/>
    /// <c>value  := any character except '[' , ']' and '.'</c>
    /// </para>
    /// <para>
    /// So <c>programs[name=Youth].participants</c> is the <c>participants</c> of the first program whose <c>name</c> is
    /// exactly <c>Youth</c>, and <c>programs[0].budget.lines[1].amount</c> is the second budget line's amount of the
    /// first program. A filter compares with the ordinal rule and reads one string property. A path never changes the
    /// document it reads.
    /// </para>
    /// </summary>
    public sealed class ProgramDataPath
    {
        private readonly List<PathStep> _steps;

        private ProgramDataPath(string text, List<PathStep> steps)
        {
            Text = text;
            _steps = steps;
        }

        /// <summary>The path as the caller wrote it.</summary>
        public string Text { get; }

        /// <summary>Parses a path.</summary>
        /// <param name="text">The path text, for example <c>programs[name=Youth].participants</c>.</param>
        /// <returns>The parsed path.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The text does not follow the path grammar.</exception>
        public static ProgramDataPath Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A program-data path is required.", nameof(text));
            }
            List<PathStep> steps = new List<PathStep>();
            int position = 0;
            while (position < text.Length)
            {
                int nameStart = position;
                while (position < text.Length && text[position] != '.' && text[position] != '[')
                {
                    if (!IsNameChar(text[position]))
                    {
                        throw Error(
                            text,
                            position,
                            "a name holds letters, digits, '_' and '-'");
                    }
                    position++;
                }
                if (position == nameStart)
                {
                    throw Error(text, position, "a step needs a name");
                }
                string name = text.Substring(nameStart, position - nameStart);
                int? index = null;
                string? filterName = null;
                string? filterValue = null;
                if (position < text.Length && text[position] == '[')
                {
                    position++;
                    int contentStart = position;
                    while (position < text.Length && text[position] != ']')
                    {
                        if (text[position] == '.' || text[position] == '[')
                        {
                            throw Error(
                                text,
                                position,
                                "a selector holds an index or a name=value filter, with no '.' or '['");
                        }
                        position++;
                    }
                    if (position >= text.Length)
                    {
                        throw Error(text, contentStart, "the '[' is not closed with ']'");
                    }
                    string content = text.Substring(contentStart, position - contentStart);
                    position++;
                    if (content.Length == 0)
                    {
                        throw Error(text, contentStart, "a selector holds an index or a name=value filter");
                    }
                    int equals = content.IndexOf('=');
                    if (equals < 0)
                    {
                        int number;
                        if (!int.TryParse(content, NumberStyles.None, CultureInfo.InvariantCulture, out number))
                        {
                            throw Error(
                                text,
                                contentStart,
                                "a selector is an index of digits or a name=value filter");
                        }
                        index = number;
                    }
                    else
                    {
                        string filterKey = content.Substring(0, equals);
                        string filterText = content.Substring(equals + 1);
                        if (filterKey.Length == 0)
                        {
                            throw Error(text, contentStart, "a filter needs a property name before '='");
                        }
                        for (int i = 0; i < filterKey.Length; i++)
                        {
                            if (!IsNameChar(filterKey[i]))
                            {
                                throw Error(
                                    text,
                                    contentStart + i,
                                    "a filter name holds letters, digits, '_' and '-'");
                            }
                        }
                        if (filterText.Length == 0)
                        {
                            throw Error(text, contentStart, "a filter needs a value after '='");
                        }
                        filterName = filterKey;
                        filterValue = filterText;
                    }
                }
                steps.Add(new PathStep(name, index, filterName, filterValue));
                if (position == text.Length)
                {
                    break;
                }
                if (text[position] != '.')
                {
                    throw Error(text, position, "steps are separated by '.'");
                }
                position++;
                if (position == text.Length)
                {
                    throw Error(text, position, "the path ends with a '.'");
                }
            }
            return new ProgramDataPath(text, steps);
        }

        /// <summary>Resolves the path against a document.</summary>
        /// <param name="root">The document; it must be a JSON object.</param>
        /// <param name="value">The value the path reached, or the default value when it did not reach one.</param>
        /// <returns><see cref="PathStatus.Found"/> with the value, or why the path did not reach one.</returns>
        public PathStatus Resolve(JsonElement root, out JsonElement value)
        {
            value = default;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return PathStatus.TypeMismatch;
            }
            JsonElement current = root;
            for (int i = 0; i < _steps.Count; i++)
            {
                PathStep step = _steps[i];
                if (current.ValueKind != JsonValueKind.Object)
                {
                    return PathStatus.TypeMismatch;
                }
                JsonElement next;
                if (!current.TryGetProperty(step.Name, out next))
                {
                    return PathStatus.Missing;
                }
                current = next;
                if (step.HasIndex)
                {
                    if (current.ValueKind != JsonValueKind.Array)
                    {
                        return PathStatus.TypeMismatch;
                    }
                    int index = step.Index;
                    if (index < 0 || index >= current.GetArrayLength())
                    {
                        return PathStatus.Missing;
                    }
                    current = current[index];
                }
                else if (step.HasFilter)
                {
                    if (current.ValueKind != JsonValueKind.Array)
                    {
                        return PathStatus.TypeMismatch;
                    }
                    bool matched = false;
                    JsonElement match = default;
                    foreach (JsonElement item in current.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }
                        JsonElement property;
                        if (!item.TryGetProperty(step.FilterName, out property))
                        {
                            continue;
                        }
                        if (property.ValueKind != JsonValueKind.String)
                        {
                            continue;
                        }
                        string? text = property.GetString();
                        if (text == null)
                        {
                            continue;
                        }
                        if (string.Equals(text, step.FilterValue, StringComparison.Ordinal))
                        {
                            matched = true;
                            match = item;
                            break;
                        }
                    }
                    if (!matched)
                    {
                        return PathStatus.Missing;
                    }
                    current = match;
                }
            }
            value = current;
            return PathStatus.Found;
        }

        private static bool IsNameChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '-';
        }

        private static ArgumentException Error(string text, int position, string reason)
        {
            int line = 1;
            int column = 1;
            for (int i = 0; i < position && i < text.Length; i++)
            {
                if (text[i] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }
            return new ArgumentException(
                "The path '"
                + text
                + "' is not valid at line "
                + line.ToString(CultureInfo.InvariantCulture)
                + " column "
                + column.ToString(CultureInfo.InvariantCulture)
                + ": "
                + reason
                + ".",
                "text");
        }

        private sealed class PathStep
        {
            internal PathStep(string name, int? index, string? filterName, string? filterValue)
            {
                Name = name;
                if (index != null)
                {
                    Index = index.Value;
                    HasIndex = true;
                }
                if (filterName != null && filterValue != null)
                {
                    FilterName = filterName;
                    FilterValue = filterValue;
                    HasFilter = true;
                }
            }

            internal string Name { get; }

            internal bool HasIndex { get; }

            internal int Index { get; }

            internal bool HasFilter { get; }

            internal string FilterName { get; private set; } = string.Empty;

            internal string FilterValue { get; private set; } = string.Empty;
        }
    }
}
