// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.A11yAudit.Html
{
    /// <summary>What one token of the source is.</summary>
    internal enum HtmlTokenKind
    {
        /// <summary>A run of decoded text.</summary>
        Text,

        /// <summary>A start tag.</summary>
        StartTag,

        /// <summary>An end tag.</summary>
        EndTag,

        /// <summary>The end of the input.</summary>
        EndOfFile
    }

    /// <summary>One token of the source, with where it sits and, for a start tag, its raw text.</summary>
    internal sealed class HtmlToken
    {
        /// <summary>The attributes in source order, names in their source case.</summary>
        internal List<KeyValuePair<string, string>> Attributes { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>The 1-based column of the token's first character.</summary>
        internal int Column { get; set; }

        /// <summary>What the token is.</summary>
        internal HtmlTokenKind Kind { get; set; }

        /// <summary>The 1-based line of the token's first character.</summary>
        internal int Line { get; set; }

        /// <summary>The lower-case tag name for a tag; an empty string for text.</summary>
        internal string Name { get; set; } = string.Empty;

        /// <summary>True when the start tag ended with <c>/&gt;</c>.</summary>
        internal bool SelfClosing { get; set; }

        /// <summary>The 0-based index of the token's first character in the source.</summary>
        internal int SourceIndex { get; set; }

        /// <summary>The raw source of a start tag, from <c>&lt;</c> to <c>&gt;</c>.</summary>
        internal string StartTagSource { get; set; } = string.Empty;

        /// <summary>The decoded text of a text token; an empty string otherwise.</summary>
        internal string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// A single forward pass over the HTML string: tags, attributes, text, entities, comments and the raw text of
    /// <c>script</c> and <c>style</c>. It allocates only the strings a token needs and never uses a regular expression,
    /// so a one megabyte page parses well under a second. The tree builder is <see cref="HtmlTreeBuilder"/>.
    /// </summary>
    internal sealed class HtmlTokenizer
    {
        /// <summary>The named entities this parser decodes to one character.</summary>
        private static readonly Dictionary<string, string> NamedEntities = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "amp", "&" },
            { "lt", "<" },
            { "gt", ">" },
            { "quot", "\"" },
            { "apos", "'" },
            { "nbsp", "\u00A0" },
            { "copy", "\u00A9" }
        };

        private readonly string _html;
        private int _index;
        private int _lastNewline;
        private int _line;
        private int _lineCursor;

        /// <summary>The raw text this scan has to skip before the next tag, or null.</summary>
        private string? _rawTextTag;

        /// <summary>Creates a tokenizer over one source string.</summary>
        /// <param name="html">The page HTML. Not null.</param>
        internal HtmlTokenizer(string html)
        {
            _html = html;
            _line = 1;
            _lastNewline = -1;
        }

        /// <summary>
        /// Reads the next token. Comments, doctypes and processing instructions are skipped here, and the raw text of
        /// <c>script</c> and <c>style</c> is skipped between their tags.
        /// </summary>
        /// <returns>The token; <see cref="HtmlTokenKind.EndOfFile"/> at the end of the input.</returns>
        internal HtmlToken Next()
        {
            while (true)
            {
                if (_rawTextTag != null && !SkipRawText())
                {
                    return EndOfFile();
                }

                if (_index >= _html.Length)
                {
                    return EndOfFile();
                }

                int tagStart = _html.IndexOf('<', _index);
                if (tagStart < 0)
                {
                    return RestAsText();
                }

                if (tagStart > _index)
                {
                    string run = DecodeEntities(_html.Substring(_index, tagStart - _index));
                    _index = tagStart;
                    return TextToken(run);
                }

                HtmlToken? token = ReadTokenAt(tagStart);
                if (token != null)
                {
                    return token;
                }
            }
        }

        /// <summary>
        /// Decodes the five XML entities, <c>&amp;nbsp;</c>, <c>&amp;copy;</c> and the decimal and hex numeric character
        /// references. Any other named entity is kept literally, as the source wrote it.
        /// </summary>
        /// <param name="text">The raw text.</param>
        /// <returns>The decoded text.</returns>
        private static string DecodeEntities(string text)
        {
            if (text.IndexOf('&') < 0)
            {
                return text;
            }

            StringBuilder decoded = new StringBuilder(text.Length);
            int position = 0;
            while (position < text.Length)
            {
                char c = text[position];
                if (c != '&')
                {
                    decoded.Append(c);
                    position++;
                    continue;
                }

                int semicolon = text.IndexOf(';', position + 1);
                if (semicolon < 0 || semicolon - position > 32)
                {
                    decoded.Append('&');
                    position++;
                    continue;
                }

                string name = text.Substring(position + 1, semicolon - position - 1);
                string? value = DecodeEntity(name);
                if (value == null)
                {
                    decoded.Append(text, position, semicolon - position + 1);
                }
                else
                {
                    decoded.Append(value);
                }
                position = semicolon + 1;
            }

            return decoded.ToString();
        }

        /// <summary>Decodes one entity name, without its <c>&amp;</c> and <c>;</c>.</summary>
        /// <param name="name">The entity name.</param>
        /// <returns>The decoded text, or null when the name is not one this parser decodes.</returns>
        private static string? DecodeEntity(string name)
        {
            string? named;
            if (NamedEntities.TryGetValue(name, out named))
            {
                return named;
            }

            return IsNumericEntity(name) ? DecodeNumericEntity(name) : null;
        }

        /// <summary>Decodes one numeric entity name, with its <c>#</c> prefix and without <c>&amp;</c> and <c>;</c>.</summary>
        /// <param name="name">The numeric entity name.</param>
        /// <returns>The decoded text, or null when the number is invalid or out of range.</returns>
        private static string? DecodeNumericEntity(string name)
        {
            int code;
            if (name.Length > 2 && (name[1] == 'x' || name[1] == 'X'))
            {
                if (!int.TryParse(name.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                {
                    return null;
                }
            }
            else if (!int.TryParse(name.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out code))
            {
                return null;
            }

            if (code <= 0 || code > 0x10FFFF)
            {
                return null;
            }

            return char.ConvertFromUtf32(code);
        }

        /// <summary>Creates an end-of-file token.</summary>
        /// <returns>The token.</returns>
        private HtmlToken EndOfFile()
        {
            HtmlToken token = new HtmlToken();
            token.Kind = HtmlTokenKind.EndOfFile;
            token.SourceIndex = _html.Length;
            return token;
        }

        /// <summary>Tells whether a character can start a tag or attribute name.</summary>
        /// <param name="c">The character.</param>
        /// <returns>True for a letter.</returns>
        private static bool IsNameStart(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        /// <summary>Checks whether an entity name has the <c>#</c> prefix of a numeric reference.</summary>
        /// <param name="name">The entity name.</param>
        /// <returns>True when the name starts with <c>#</c> and has at least one character after it.</returns>
        private static bool IsNumericEntity(string name)
        {
            return name.Length >= 2 && name[0] == '#';
        }

        /// <summary>Tells whether a character is HTML whitespace.</summary>
        /// <param name="c">The character.</param>
        /// <returns>True for space, tab, form feed, carriage return and line feed.</returns>
        private static bool IsSpace(char c)
        {
            return c == ' ' || c == '\t' || c == '\f' || c == '\r' || c == '\n';
        }

        /// <summary>
        /// Works out the 1-based line and column of a source index, walking forward from the last position asked about,
        /// so the whole parse stays one pass over the string.
        /// </summary>
        /// <param name="position">The source index.</param>
        /// <param name="line">The 1-based line.</param>
        /// <param name="column">The 1-based column.</param>
        private void Locate(int position, out int line, out int column)
        {
            while (_lineCursor < position && _lineCursor < _html.Length)
            {
                if (_html[_lineCursor] == '\n')
                {
                    _line++;
                    _lastNewline = _lineCursor;
                }
                _lineCursor++;
            }

            line = _line;
            column = position - _lastNewline;
        }

        /// <summary>Reads one attribute, with its optional value, and adds it to the token.</summary>
        /// <param name="position">The index of the first character of the attribute name.</param>
        /// <param name="token">The token that receives the attribute.</param>
        /// <returns>The index after the attribute.</returns>
        private int ReadAttribute(int position, HtmlToken token)
        {
            string attributeName = ReadAttributeName(ref position);

            string attributeValue = string.Empty;

            int afterName = position;
            SkipSpaces(ref position);
            if (position < _html.Length && _html[position] == '=')
            {
                position++;
                SkipSpaces(ref position);
                attributeValue = ReadAttributeValue(ref position);
            }
            else
            {
                position = afterName;
            }

            if (attributeName.Length > 0)
            {
                token.Attributes.Add(new KeyValuePair<string, string>(attributeName, attributeValue));
            }

            return position;
        }

        /// <summary>Reads one attribute name from a position.</summary>
        /// <param name="position">The index of the first character; advanced past the name.</param>
        /// <returns>The attribute name.</returns>
        private string ReadAttributeName(ref int position)
        {
            int start = position;
            while (position < _html.Length
                && !IsSpace(_html[position])
                && _html[position] != '='
                && _html[position] != '>'
                && _html[position] != '/')
            {
                position++;
            }

            return _html.Substring(start, position - start);
        }

        /// <summary>Reads one attribute value: double-quoted, single-quoted or unquoted.</summary>
        /// <param name="position">The index of the first value character; advanced past the value.</param>
        /// <returns>The decoded value.</returns>
        private string ReadAttributeValue(ref int position)
        {
            if (position >= _html.Length)
            {
                return string.Empty;
            }

            char quote = _html[position];
            if (quote == '"' || quote == '\'')
            {
                position++;
                int valueStart = position;
                while (position < _html.Length && _html[position] != quote)
                {
                    position++;
                }
                string quoted = _html.Substring(valueStart, position - valueStart);
                if (position < _html.Length)
                {
                    position++;
                }
                return DecodeEntities(quoted);
            }

            int start = position;
            while (position < _html.Length && !IsSpace(_html[position]) && _html[position] != '>')
            {
                position++;
            }
            return DecodeEntities(_html.Substring(start, position - start));
        }

        /// <summary>Reads an end tag and skips anything after its name up to <c>&gt;</c>.</summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        /// <returns>The end tag token.</returns>
        private HtmlToken ReadEndTag(int tagStart)
        {
            HtmlToken token = new HtmlToken();
            token.Kind = HtmlTokenKind.EndTag;
            token.SourceIndex = tagStart;
            Locate(tagStart, out int line, out int column);
            token.Line = line;
            token.Column = column;

            int position = tagStart + 2;
            int nameStart = position;
            while (position < _html.Length && !IsSpace(_html[position]) && _html[position] != '>' && _html[position] != '/')
            {
                position++;
            }
            token.Name = _html.Substring(nameStart, position - nameStart).ToLowerInvariant();

            int end = _html.IndexOf('>', position);
            _index = end < 0 ? _html.Length : end + 1;
            return token;
        }

        /// <summary>Reads a start tag, its attributes and, on <c>/&gt;</c>, its self-closing flag.</summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        /// <returns>The start tag token.</returns>
        private HtmlToken ReadStartTag(int tagStart)
        {
            HtmlToken token = new HtmlToken();
            token.Kind = HtmlTokenKind.StartTag;
            token.SourceIndex = tagStart;
            Locate(tagStart, out int line, out int column);
            token.Line = line;
            token.Column = column;

            int position = tagStart + 1;
            int nameStart = position;
            while (position < _html.Length && !IsSpace(_html[position]) && _html[position] != '/' && _html[position] != '>')
            {
                position++;
            }
            token.Name = _html.Substring(nameStart, position - nameStart).ToLowerInvariant();

            position = ReadStartTagBody(position, token);

            int tagEnd = position > tagStart ? position : tagStart + 1;
            token.StartTagSource = _html.Substring(tagStart, tagEnd - tagStart);
            _index = tagEnd;

            if (string.Equals(token.Name, "script", StringComparison.Ordinal)
                || string.Equals(token.Name, "style", StringComparison.Ordinal))
            {
                _rawTextTag = token.Name;
            }

            return token;
        }

        /// <summary>Reads attributes and the closing of a start tag from a position just after the tag name.</summary>
        /// <param name="position">The index of the first character after the tag name.</param>
        /// <param name="token">The token that receives the attributes and the self-closing flag.</param>
        /// <returns>The index just after the start tag.</returns>
        private int ReadStartTagBody(int position, HtmlToken token)
        {
            while (position < _html.Length)
            {
                char c = _html[position];
                if (IsSpace(c))
                {
                    position++;
                    continue;
                }
                if (c == '>')
                {
                    position++;
                    break;
                }
                if (c == '/')
                {
                    if (position + 1 < _html.Length && _html[position + 1] == '>')
                    {
                        token.SelfClosing = true;
                        position += 2;
                        break;
                    }
                    position++;
                    continue;
                }

                position = ReadAttribute(position, token);
            }

            return position;
        }

        /// <summary>
        /// Reads the token starting at <paramref name="tagStart"/>. Returns null when the scanner skipped a comment or
        /// declaration and must read the next token, or when the <c>&lt;</c> is text.
        /// </summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        /// <returns>The token, or null when this position produced no token.</returns>
        private HtmlToken? ReadTokenAt(int tagStart)
        {
            if (StartsWith(tagStart, "<!--"))
            {
                int commentEnd = _html.IndexOf("-->", tagStart + 4, StringComparison.Ordinal);
                if (commentEnd < 0)
                {
                    _index = _html.Length;
                    return EndOfFile();
                }
                _index = commentEnd + 3;
                return null;
            }

            if (StartsWith(tagStart, "<!") || StartsWith(tagStart, "<?"))
            {
                int declarationEnd = _html.IndexOf('>', tagStart + 2);
                if (declarationEnd < 0)
                {
                    _index = _html.Length;
                    return EndOfFile();
                }
                _index = declarationEnd + 1;
                return null;
            }

            if (tagStart + 1 < _html.Length && _html[tagStart + 1] == '/')
            {
                return ReadEndTag(tagStart);
            }

            if (tagStart + 1 < _html.Length && IsNameStart(_html[tagStart + 1]))
            {
                return ReadStartTag(tagStart);
            }

            // A lone '<' is text, as a browser reads it.
            _index = tagStart + 1;
            return TextToken("<");
        }

        /// <summary>Consumes the rest of the input as one decoded text token.</summary>
        /// <returns>The text token.</returns>
        private HtmlToken RestAsText()
        {
            string rest = DecodeEntities(_html.Substring(_index));
            _index = _html.Length;
            return TextToken(rest);
        }

        /// <summary>
        /// Skips the raw text of a <c>script</c> or <c>style</c> element up to its end tag. Its content is never parsed.
        /// </summary>
        /// <returns>False when the input ended before the end tag, so the caller reports the end of input.</returns>
        private bool SkipRawText()
        {
            string marker = "</" + _rawTextTag;
            int found = _html.IndexOf(marker, _index, StringComparison.OrdinalIgnoreCase);
            if (found < 0)
            {
                _index = _html.Length;
                return false;
            }

            _index = found;
            _rawTextTag = null;
            return true;
        }

        /// <summary>Advances a position past HTML whitespace.</summary>
        /// <param name="position">The index to advance.</param>
        private void SkipSpaces(ref int position)
        {
            while (position < _html.Length && IsSpace(_html[position]))
            {
                position++;
            }
        }

        /// <summary>Tells whether the source at an index starts with a literal, ignoring case.</summary>
        /// <param name="index">The index to test.</param>
        /// <param name="literal">The literal to match.</param>
        /// <returns>True when it matches.</returns>
        private bool StartsWith(int index, string literal)
        {
            if (index + literal.Length > _html.Length)
            {
                return false;
            }

            return string.Compare(_html, index, literal, 0, literal.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }

        /// <summary>Creates a text token.</summary>
        /// <param name="text">The decoded text.</param>
        /// <returns>The token.</returns>
        private static HtmlToken TextToken(string text)
        {
            HtmlToken token = new HtmlToken();
            token.Kind = HtmlTokenKind.Text;
            token.Text = text;
            return token;
        }
    }
}
