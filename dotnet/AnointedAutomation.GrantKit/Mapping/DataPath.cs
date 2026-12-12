// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// A path into a program-data document, parsed once and resolved many times. The grammar is a dotted list of
    /// segments, where a segment may take one selector: an array index, every array item, or an equality filter.
    /// <para>
    /// <c>path    := segment ('.' segment)*</c><br/>
    /// <c>segment := name selector?</c><br/>
    /// <c>name    := [A-Za-z_][A-Za-z0-9_-]*</c><br/>
    /// <c>selector := '[' (digits | '*' | name '=' value) ']'</c><br/>
    /// <c>value   := any characters except ']'</c>
    /// </para>
    /// <para>
    /// So <c>programs[name=Youth].participants</c> is the participants of every program named exactly <c>Youth</c>,
    /// <c>programs[*].budget</c> is the budget of every program in document order, and <c>programs[0].name</c> is the
    /// name of the first program. The first segment is a property of the program-data root object. A filter compares
    /// with the ordinal rule against the element property's string form: its JSON string, or the raw text of a number
    /// or a boolean.
    /// </para>
    /// </summary>
    public sealed class DataPath
    {
        private readonly List<DataPathSegment> _segments;

        private DataPath(List<DataPathSegment> segments)
        {
            _segments = segments;
        }

        /// <summary>The property name of the first segment, which the resolver reads from the document root.</summary>
        public string Root { get { return _segments[0].Name; } }

        /// <summary>The segments in the order they are resolved, the first one included.</summary>
        public IReadOnlyList<DataPathSegment> Segments { get { return _segments.AsReadOnly(); } }

        /// <summary>Parses a path.</summary>
        /// <param name="text">The path text, for example <c>programs[name=Youth].participants</c>.</param>
        /// <returns>The parsed path.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The text does not follow the path grammar; the message names the
        /// character index of the first character that breaks it.</exception>
        public static DataPath Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            DataPath? path;
            string? error;
            if (!TryParse(text, out path, out error))
            {
                throw new ArgumentException(error, nameof(text));
            }
            if (path == null)
            {
                throw new ArgumentException("A data path is required.", nameof(text));
            }
            return path;
        }

        /// <summary>Parses a path without throwing, so a loader can turn a bad path into a format error with a position.</summary>
        internal static bool TryParse(string? text, out DataPath? path, out string? error)
        {
            path = null;
            error = null;
            if (text == null)
            {
                error = "A data path is required.";
                return false;
            }
            if (text.Length == 0)
            {
                error = "A data path is required, and it is empty.";
                return false;
            }
            List<DataPathSegment> segments = new List<DataPathSegment>();
            int position = 0;
            while (position < text.Length)
            {
                int nameStart = position;
                if (!IsNameStart(text[position]))
                {
                    error = ErrorAt(text, position, "a name starts with a letter or '_'");
                    return false;
                }
                position++;
                while (position < text.Length && IsNameChar(text[position]))
                {
                    position++;
                }
                string name = text.Substring(nameStart, position - nameStart);
                SelectorKind selector = SelectorKind.NoSelector;
                int index = 0;
                string? filterName = null;
                string? filterValue = null;
                if (position < text.Length && text[position] == '[')
                {
                    position++;
                    int contentStart = position;
                    while (position < text.Length && text[position] != ']')
                    {
                        position++;
                    }
                    if (position >= text.Length)
                    {
                        error = ErrorAt(text, contentStart, "the '[' is not closed with ']'");
                        return false;
                    }
                    string content = text.Substring(contentStart, position - contentStart);
                    position++;
                    if (content.Length == 0)
                    {
                        error = ErrorAt(text, contentStart, "a selector is an index of digits, '*', or a name=value filter");
                        return false;
                    }
                    if (string.Equals(content, "*", StringComparison.Ordinal))
                    {
                        selector = SelectorKind.All;
                    }
                    else
                    {
                        int equals = content.IndexOf('=');
                        if (equals < 0)
                        {
                            int number;
                            if (!int.TryParse(content, NumberStyles.None, CultureInfo.InvariantCulture, out number))
                            {
                                error = ErrorAt(
                                    text,
                                    contentStart,
                                    "a selector is an index of digits, '*', or a name=value filter");
                                return false;
                            }
                            selector = SelectorKind.Index;
                            index = number;
                        }
                        else
                        {
                            string key = content.Substring(0, equals);
                            string value = content.Substring(equals + 1);
                            if (key.Length == 0 || !IsNameStart(key[0]))
                            {
                                error = ErrorAt(text, contentStart, "a filter name starts with a letter or '_'");
                                return false;
                            }
                            for (int i = 0; i < key.Length; i++)
                            {
                                if (!IsNameChar(key[i]))
                                {
                                    error = ErrorAt(
                                        text,
                                        contentStart + i,
                                        "a filter name holds letters, digits, '_' and '-'");
                                    return false;
                                }
                            }
                            if (value.Length == 0)
                            {
                                error = ErrorAt(text, contentStart, "a filter needs a value after '='");
                                return false;
                            }
                            selector = SelectorKind.Filter;
                            filterName = key;
                            filterValue = value;
                        }
                    }
                }
                segments.Add(new DataPathSegment(name, selector, index, filterName, filterValue));
                if (position == text.Length)
                {
                    break;
                }
                if (text[position] != '.')
                {
                    error = ErrorAt(text, position, "segments are separated by '.'");
                    return false;
                }
                position++;
                if (position == text.Length)
                {
                    error = ErrorAt(text, position, "the path ends with a '.'");
                    return false;
                }
            }
            path = new DataPath(segments);
            return true;
        }

        /// <summary>Writes the path as the grammar writes it, so a parsed path round-trips its text.</summary>
        /// <returns>The canonical path text.</returns>
        public override string ToString()
        {
            return Prefix(_segments.Count);
        }

        /// <summary>Writes the first segments, for a finding that names where resolution stopped.</summary>
        internal string Prefix(int count)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    builder.Append('.');
                }
                builder.Append(_segments[i].ToString());
            }
            return builder.ToString();
        }

        private static bool IsNameStart(char c)
        {
            return char.IsLetter(c) || c == '_';
        }

        private static bool IsNameChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '-';
        }

        private static string ErrorAt(string text, int position, string reason)
        {
            return "The data path '"
                + text
                + "' is not valid at character "
                + position.ToString(CultureInfo.InvariantCulture)
                + ": "
                + reason
                + ".";
        }
    }
}
