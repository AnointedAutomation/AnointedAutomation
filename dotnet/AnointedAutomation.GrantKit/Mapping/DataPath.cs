// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One parsed program data path, for example <c>programs[name=Youth].participants</c>. The grammar is
    /// <c>segment ("." segment)*</c>, where a segment is a name with an optional selector: <c>name[n]</c> takes one
    /// item of a sequence, <c>name[*]</c> every item, and <c>name[key=value]</c> every item whose property
    /// <c>key</c> reads as <c>value</c>. A name starts with a letter or an underscore and holds letters, digits,
    /// underscores and hyphens.
    ///
    /// <para>
    /// The first segment names a property of the program data root object, except the root <c>profile</c>, which
    /// reads the organization profile. <see cref="ToString"/> writes the canonical text, so two runs of the same
    /// path give the same bytes.
    /// </para>
    /// </summary>
    public sealed class DataPath
    {
        private const string AtIndex = "' at index ";

        private readonly IReadOnlyList<DataPathSegment> segments;

        private DataPath(IReadOnlyList<DataPathSegment> segments)
        {
            this.segments = segments;
        }

        /// <summary>The name of the first segment, which is a property of the program data root object.</summary>
        public string Root
        {
            get { return segments[0].Name; }
        }

        /// <summary>Every segment in order, the root first, so a root selector is kept.</summary>
        public IReadOnlyList<DataPathSegment> Segments
        {
            get { return segments; }
        }

        /// <summary>Parses the text of one path.</summary>
        /// <param name="text">The path text. Not null.</param>
        /// <returns>The path.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="ArgumentException">The text is not a path; the message names the character index.</exception>
        public static DataPath Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            DataPath? path;
            string? error;
            if (TryParse(text, out path, out error) && path != null)
            {
                return path;
            }

            string message = "The path '" + text + "' is not valid.";
            if (error != null)
            {
                message = message + " " + error;
            }

            throw new ArgumentException(message, nameof(text));
        }

        /// <summary>Writes the canonical text of the path.</summary>
        /// <returns>The canonical text.</returns>
        public override string ToString()
        {
            return string.Join(".", segments);
        }

        /// <summary>Tells whether a text is a name: a letter or an underscore, then letters, digits, underscores and hyphens.</summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>True when the whole text is one name.</returns>
        internal static bool IsName(string? text)
        {
            if (text == null || text.Length == 0)
            {
                return false;
            }
            if (!IsNameStart(text[0]))
            {
                return false;
            }
            for (int i = 1; i < text.Length; i++)
            {
                if (!IsNameChar(text[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Tries to parse one path without throwing, so a loader can report the problem with its file position.
        /// </summary>
        /// <param name="text">The path text, or null.</param>
        /// <param name="path">The path when the text is valid.</param>
        /// <param name="error">What is wrong, when the text is not valid.</param>
        /// <returns>True when the text is a path.</returns>
        internal static bool TryParse(string? text, out DataPath? path, out string? error)
        {
            path = null;
            error = null;
            if (text == null)
            {
                error = "A path is not null.";
                return false;
            }
            if (text.Length == 0)
            {
                error = "A path is not blank, but the text is empty at index 0.";
                return false;
            }

            List<DataPathSegment> segments = new List<DataPathSegment>();
            int position = 0;
            while (true)
            {
                if (!TryReadSegment(text, ref position, segments, out error))
                {
                    return false;
                }
                if (position == text.Length)
                {
                    break;
                }
                if (text[position] != '.')
                {
                    error = "The path has the character '"
                        + text[position]
                        + AtIndex
                        + position.ToString(CultureInfo.InvariantCulture)
                        + " where a dot or a selector belongs.";
                    return false;
                }

                position++;
                if (position == text.Length)
                {
                    error = "The path ends with a dot at index "
                        + (position - 1).ToString(CultureInfo.InvariantCulture) + ".";
                    return false;
                }
            }

            path = new DataPath(segments.AsReadOnly());
            return true;
        }

        private static char CharAt(string text, int position)
        {
            if (position >= text.Length)
            {
                return ' ';
            }

            return text[position];
        }

        private static bool IsAsciiDigit(char value)
        {
            return value >= '0' && value <= '9';
        }

        private static bool IsNameChar(char value)
        {
            return IsNameStart(value) || IsAsciiDigit(value) || value == '-';
        }

        private static bool IsNameStart(char value)
        {
            return (value >= 'A' && value <= 'Z') || (value >= 'a' && value <= 'z') || value == '_';
        }

        private static bool TryReadClose(string text, ref int position, out string? error)
        {
            error = null;
            if (position >= text.Length)
            {
                error = "The selector is not closed; the text ends at index "
                    + position.ToString(CultureInfo.InvariantCulture) + ".";
                return false;
            }
            if (text[position] != ']')
            {
                error = "The selector has the character '"
                    + text[position]
                    + AtIndex
                    + position.ToString(CultureInfo.InvariantCulture)
                    + " where ']' belongs.";
                return false;
            }

            position++;
            return true;
        }

        private static bool TryReadFilter(string text, ref int position, out SelectorKind selector, out string? filterName, out string? filterValue, out string? error)
        {
            selector = SelectorKind.NoSelector;
            filterName = null;
            filterValue = null;
            string? name;
            if (!TryReadName(text, ref position, out name) || name == null)
            {
                error = "The selector at index "
                    + position.ToString(CultureInfo.InvariantCulture)
                    + " is not a number, '*' or a name with '=' after it.";
                return false;
            }
            if (position == text.Length || text[position] != '=')
            {
                error = "The filter name '" + name + AtIndex
                    + position.ToString(CultureInfo.InvariantCulture) + " needs '=' after it.";
                return false;
            }

            position++;
            int valueStart = position;
            while (position < text.Length && text[position] != ']')
            {
                position++;
            }

            string value = text.Substring(valueStart, position - valueStart);
            if (!TryReadClose(text, ref position, out error))
            {
                return false;
            }

            selector = SelectorKind.Filter;
            filterName = name;
            filterValue = value;
            return true;
        }

        private static bool TryReadName(string text, ref int position, out string? name)
        {
            name = null;
            if (position >= text.Length || !IsNameStart(text[position]))
            {
                return false;
            }

            int start = position;
            position++;
            while (position < text.Length && IsNameChar(text[position]))
            {
                position++;
            }

            name = text.Substring(start, position - start);
            return true;
        }

        private static bool TryReadSegment(string text, ref int position, List<DataPathSegment> segments, out string? error)
        {
            error = null;
            string? name;
            if (!TryReadName(text, ref position, out name) || name == null)
            {
                error = "The path has the character '"
                    + CharAt(text, position)
                    + AtIndex
                    + position.ToString(CultureInfo.InvariantCulture)
                    + " where a segment name starts with a letter or an underscore.";
                return false;
            }

            SelectorKind selector = SelectorKind.NoSelector;
            int index = 0;
            string? filterName = null;
            string? filterValue = null;
            if (position < text.Length && text[position] == '[' &&
                !TryReadSelector(text, ref position, out selector, out index, out filterName, out filterValue, out error))
            {
                return false;
            }

            segments.Add(new DataPathSegment(name, selector, index, filterName, filterValue));
            return true;
        }

        private static bool TryReadSelector(
            string text,
            ref int position,
            out SelectorKind selector,
            out int index,
            out string? filterName,
            out string? filterValue,
            out string? error)
        {
            selector = SelectorKind.NoSelector;
            index = 0;
            filterName = null;
            filterValue = null;
            error = null;

            position++;
            if (position == text.Length)
            {
                error = "The selector that starts at index "
                    + (position - 1).ToString(CultureInfo.InvariantCulture) + " is not closed.";
                return false;
            }

            if (text[position] == '*')
            {
                position++;
                if (!TryReadClose(text, ref position, out error))
                {
                    return false;
                }

                selector = SelectorKind.All;
                return true;
            }

            if (IsAsciiDigit(text[position]))
            {
                int start = position;
                while (position < text.Length && IsAsciiDigit(text[position]))
                {
                    position++;
                }

                string digits = text.Substring(start, position - start);
                int number;
                if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out number))
                {
                    error = "The index '" + digits + AtIndex
                        + start.ToString(CultureInfo.InvariantCulture) + " is too large.";
                    return false;
                }
                if (!TryReadClose(text, ref position, out error))
                {
                    return false;
                }

                selector = SelectorKind.Index;
                index = number;
                return true;
            }

            return TryReadFilter(text, ref position, out selector, out filterName, out filterValue, out error);
        }
    }
}
