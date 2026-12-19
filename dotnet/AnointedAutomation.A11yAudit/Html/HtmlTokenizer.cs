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
            if (name.Length < 2 || name[0] != '#')
            {
                return null;
            }

            return DecodeNumericEntity(name);
        }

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

        /// <summary>Reads the attributes and end of a start tag.</summary>
        /// <param name="position">The index after the tag name; advanced past the tag.</param>
        /// <param name="token">The token to fill.</param>
        private void ReadAttributeList(ref int position, HtmlToken token)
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

                ReadAttributePair(ref position, token);
            }
        }

        /// <summary>Reads one attribute of a start tag.</summary>
        /// <param name="position">The index of the attribute name; advanced past the attribute.</param>
        /// <param name="token">The token to fill.</param>
        private void ReadAttributePair(ref int position, HtmlToken token)
        {
            int attributeStart = position;
            while (position < _html.Length
                && !IsSpace(_html[position])
                && _html[position] != '='
                && _html[position] != '>'
                && _html[position] != '/')
            {
                position++;
            }

            string attributeName = _html.Substring(attributeStart, position - attributeStart);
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
            ReadTagName(ref position, token);
            ReadAttributeList(ref position, token);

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

        /// <summary>Reads the tag name into the token.</summary>
        /// <param name="position">The index after <c>&lt;</c>; advanced past the name.</param>
        /// <param name="token">The token to fill.</param>
        private void ReadTagName(ref int position, HtmlToken token)
        {
            int nameStart = position;
            while (position < _html.Length && !IsSpace(_html[position]) && _html[position] != '/' && _html[position] != '>')
            {
                position++;
            }
            token.Name = _html.Substring(nameStart, position - nameStart).ToLowerInvariant();
        }

        /// <summary>Reads the markup token at a tag start, or skips a comment or declaration.</summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        /// <returns>The token, or null when the markup was skipped.</returns>
        private HtmlToken? ReadTokenAt(int tagStart)
        {
            if (tagStart > _index)
            {
                return TextRun(tagStart);
            }
            if (StartsWith(tagStart, "<!--"))
            {
                SkipComment(tagStart);
                return null;
            }
            if (StartsWith(tagStart, "<!") || StartsWith(tagStart, "<?"))
            {
                SkipDeclaration(tagStart);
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

        /// <summary>Decodes the rest of the source as one text token.</summary>
        /// <returns>The text token.</returns>
        private HtmlToken RestAsText()
        {
            string rest = DecodeEntities(_html.Substring(_index));
            _index = _html.Length;
            return TextToken(rest);
        }

        /// <summary>Skips a comment up to its closing marker, or to the end of the input.</summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        private void SkipComment(int tagStart)
        {
            int commentEnd = _html.IndexOf("-->", tagStart + 4, StringComparison.Ordinal);
            _index = commentEnd < 0 ? _html.Length : commentEnd + 3;
        }

        /// <summary>Skips a declaration or processing instruction up to <c>&gt;</c>, or to the end of the input.</summary>
        /// <param name="tagStart">The index of the <c>&lt;</c>.</param>
        private void SkipDeclaration(int tagStart)
        {
            int declarationEnd = _html.IndexOf('>', tagStart + 2);
            _index = declarationEnd < 0 ? _html.Length : declarationEnd + 1;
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

        /// <summary>Advances past HTML whitespace.</summary>
        /// <param name="position">The current index; advanced past any spaces.</param>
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

        /// <summary>Decodes text up to a tag start as one text token.</summary>
        /// <param name="tagStart">The index of the next <c>&lt;</c>.</param>
        /// <returns>The text token.</returns>
        private HtmlToken TextRun(int tagStart)
        {
            string run = DecodeEntities(_html.Substring(_index, tagStart - _index));
            _index = tagStart;
            return TextToken(run);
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
