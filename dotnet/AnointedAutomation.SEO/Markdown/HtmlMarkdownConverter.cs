// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.SEO.Markdown
{
    /// <summary>
    /// Converts a page to clean Markdown for agents: headings, paragraphs, links, lists, tables, emphasis, code and the
    /// facts in JSON-LD blocks are kept; nav, header, footer, aside, form, script, style and svg chrome is dropped. The
    /// scanner is deliberately tolerant (unclosed tags, attributes it does not know) and uses no external parser.
    /// </summary>
    public static class HtmlMarkdownConverter
    {
        private static readonly string[] ChromeTags = new string[]
        {
            "script",
            "style",
            "nav",
            "header",
            "footer",
            "aside",
            "form",
            "noscript",
            "template",
            "svg"
        };

        private static readonly Dictionary<string, string> NamedEntities = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "amp", "&" },
            { "lt", "<" },
            { "gt", ">" },
            { "quot", "\"" },
            { "apos", "'" },
            { "nbsp", " " },
            { "mdash", "\u2014" },
            { "ndash", "\u2013" },
            { "hellip", "\u2026" },
        };

        /// <summary>Converts HTML to Markdown.</summary>
        /// <param name="html">The page HTML. Null or blank returns an empty document.</param>
        /// <returns>The Markdown document, trimmed, with at most one blank line between blocks.</returns>
        public static string ToMarkdown(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            List<string> jsonLd = ExtractJsonLd(html);
            string body = RemoveComments(html);
            for (int i = 0; i < ChromeTags.Length; i++)
            {
                body = RemoveElement(body, ChromeTags[i]);
            }

            Renderer renderer = new Renderer();
            renderer.Render(body);
            string markdown = Normalize(renderer.Result);

            if (jsonLd.Count > 0)
            {
                StringBuilder withFacts = new StringBuilder(markdown);
                if (withFacts.Length > 0)
                {
                    withFacts.Append("\n\n");
                }
                withFacts.Append("## Structured data");
                for (int i = 0; i < jsonLd.Count; i++)
                {
                    withFacts.Append("\n\n```json\n");
                    withFacts.Append(jsonLd[i]);
                    withFacts.Append("\n```");
                }
                markdown = withFacts.ToString();
            }

            return markdown;
        }

        private static void AddJsonLdBlock(string html, int start, int openEnd, int contentEnd, List<string> blocks)
        {
            string openTag = html.Substring(start, openEnd - start + 1);
            if (openTag.IndexOf("application/ld+json", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return;
            }
            string content = html.Substring(openEnd + 1, contentEnd - openEnd - 1).Trim();
            if (content.Length > 0)
            {
                blocks.Add(content);
            }
        }

        private static List<string> ExtractJsonLd(string html)
        {
            List<string> blocks = new List<string>();
            int index = 0;
            while (index < html.Length)
            {
                int start = IndexOfIgnoreCase(html, "<script", index);
                if (start < 0)
                {
                    break;
                }
                int openEnd = html.IndexOf('>', start);
                if (openEnd < 0)
                {
                    break;
                }
                int close = IndexOfIgnoreCase(html, "</script", openEnd);
                AddJsonLdBlock(html, start, openEnd, close < 0 ? html.Length : close, blocks);
                if (close < 0)
                {
                    break;
                }
                int closeEnd = html.IndexOf('>', close);
                index = closeEnd < 0 ? html.Length : closeEnd + 1;
            }
            return blocks;
        }

        private static int IndexOfIgnoreCase(string text, string value, int start)
        {
            return text.IndexOf(value, start, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTagBoundary(string html, int after)
        {
            if (after >= html.Length)
            {
                return true;
            }
            char next = html[after];
            return next == '>' || next == '/' || next == ' ' || next == '\t' || next == '\r' || next == '\n';
        }

        private static string Normalize(string markdown)
        {
            string[] lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            StringBuilder builder = new StringBuilder(markdown.Length);
            int blank = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd();
                if (line.Length == 0)
                {
                    blank++;
                    continue;
                }
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                    if (blank > 0)
                    {
                        builder.Append('\n');
                    }
                }
                builder.Append(line);
                blank = 0;
            }
            return builder.ToString();
        }

        private static string RemoveComments(string html)
        {
            StringBuilder builder = new StringBuilder(html.Length);
            int index = 0;
            while (index < html.Length)
            {
                int start = html.IndexOf("<!--", index, StringComparison.Ordinal);
                if (start < 0)
                {
                    builder.Append(html, index, html.Length - index);
                    break;
                }
                builder.Append(html, index, start - index);
                int end = html.IndexOf("-->", start + 4, StringComparison.Ordinal);
                index = end < 0 ? html.Length : end + 3;
            }
            return builder.ToString();
        }

        private static string RemoveElement(string html, string tag)
        {
            string open = "<" + tag;
            string close = "</" + tag;
            StringBuilder builder = new StringBuilder(html.Length);
            int index = 0;
            while (index < html.Length)
            {
                int start = IndexOfIgnoreCase(html, open, index);
                if (start < 0)
                {
                    builder.Append(html, index, html.Length - index);
                    break;
                }
                int after = start + open.Length;
                if (!IsTagBoundary(html, after))
                {
                    builder.Append(html, index, after - index);
                    index = after;
                    continue;
                }
                builder.Append(html, index, start - index);
                index = SkipElement(html, open, close, start, after);
            }
            return builder.ToString();
        }

        private static int SkipElement(string html, string open, string close, int start, int after)
        {
            // A self-closing tag such as <svg /> is removed without consuming the rest of the document.
            int openEnd = html.IndexOf('>', start);
            if (openEnd > start && html[openEnd - 1] == '/')
            {
                return openEnd + 1;
            }
            int depth = 1;
            int cursor = after;
            while (depth > 0 && cursor < html.Length)
            {
                int nextOpen = IndexOfIgnoreCase(html, open, cursor);
                int nextClose = IndexOfIgnoreCase(html, close, cursor);
                if (nextClose < 0)
                {
                    return html.Length;
                }
                if (nextOpen >= 0 && nextOpen < nextClose)
                {
                    depth++;
                    cursor = nextOpen + open.Length;
                }
                else
                {
                    depth--;
                    int closeEnd = html.IndexOf('>', nextClose);
                    cursor = closeEnd < 0 ? html.Length : closeEnd + 1;
                }
            }
            return cursor;
        }

        private sealed class Renderer
        {
            private readonly StringBuilder _cell = new StringBuilder();
            private readonly List<string> _cells = new List<string>();
            private readonly List<string> _links = new List<string>();
            private readonly List<ListState> _lists = new List<ListState>();
            private readonly StringBuilder _out = new StringBuilder();
            private bool _inCell;
            private bool _inPre;
            private int _tableRows;

            public string Result
            {
                get { return _out.ToString(); }
            }

            public void Render(string html)
            {
                int index = 0;
                while (index < html.Length)
                {
                    int lt = html.IndexOf('<', index);
                    if (lt < 0)
                    {
                        AppendText(html.Substring(index));
                        break;
                    }
                    if (lt > index)
                    {
                        AppendText(html.Substring(index, lt - index));
                    }
                    int gt = html.IndexOf('>', lt + 1);
                    if (gt < 0)
                    {
                        break;
                    }
                    HandleTag(html.Substring(lt + 1, gt - lt - 1));
                    index = gt + 1;
                }
            }

            private void AppendInline(string text)
            {
                StringBuilder target = _inCell ? _cell : _out;
                target.Append(text);
            }

            private void AppendLine(string text)
            {
                StringBuilder target = _inCell ? _cell : _out;
                target.Append(text);
                target.Append('\n');
            }

            private void AppendText(string raw)
            {
                string text = Decode(raw);
                if (!_inPre)
                {
                    text = Collapse(text);
                }
                if (text.Length == 0)
                {
                    return;
                }
                StringBuilder target = _inCell ? _cell : _out;
                if (!_inPre && target.Length > 0)
                {
                    char last = target[target.Length - 1];
                    if (last == '\n' || last == ' ')
                    {
                        text = text.TrimStart(' ');
                    }
                }
                target.Append(text);
            }

            private static string? Attribute(string attributes, string name)
            {
                int index = 0;
                while (index < attributes.Length)
                {
                    int found = IndexOfIgnoreCase(attributes, name, index);
                    if (found < 0)
                    {
                        return null;
                    }
                    int after = found + name.Length;
                    if (after < attributes.Length && !IsAttributeNameBoundary(attributes[after]))
                    {
                        index = after;
                        continue;
                    }
                    return ReadAttributeValue(attributes, after);
                }
                return null;
            }

            private static string Collapse(string text)
            {
                StringBuilder builder = new StringBuilder(text.Length);
                bool space = false;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    {
                        space = true;
                        continue;
                    }
                    if (space && builder.Length > 0)
                    {
                        builder.Append(' ');
                    }
                    space = false;
                    builder.Append(c);
                }
                return builder.ToString();
            }

            private static string Decode(string text)
            {
                if (text.IndexOf('&') < 0)
                {
                    return text;
                }
                StringBuilder builder = new StringBuilder(text.Length);
                int index = 0;
                while (index < text.Length)
                {
                    char c = text[index];
                    if (c != '&')
                    {
                        builder.Append(c);
                        index++;
                        continue;
                    }
                    int semicolon = text.IndexOf(';', index + 1);
                    if (semicolon < 0 || semicolon - index > 10)
                    {
                        builder.Append(c);
                        index++;
                        continue;
                    }
                    string entity = text.Substring(index + 1, semicolon - index - 1);
                    string? decoded = DecodeEntity(entity);
                    if (decoded == null)
                    {
                        builder.Append(c);
                        index++;
                        continue;
                    }
                    builder.Append(decoded);
                    index = semicolon + 1;
                }
                return builder.ToString();
            }

            private static string? DecodeEntity(string entity)
            {
                if (NamedEntities.TryGetValue(entity, out string? value))
                {
                    return value;
                }
                if (entity.Length > 1 && entity[0] == '#')
                {
                    return DecodeNumericEntity(entity);
                }
                return null;
            }

            private static string? DecodeNumericEntity(string entity)
            {
                bool hex = entity[1] == 'x' || entity[1] == 'X';
                string digits = hex ? entity.Substring(2) : entity.Substring(1);
                System.Globalization.NumberStyles style = hex ? System.Globalization.NumberStyles.HexNumber : System.Globalization.NumberStyles.Integer;
                if (int.TryParse(digits, style, System.Globalization.CultureInfo.InvariantCulture, out int code) && code > 0 && code <= 0x10FFFF)
                {
                    return char.ConvertFromUtf32(code);
                }
                return null;
            }

            private void EndRow()
            {
                if (_cells.Count == 0)
                {
                    return;
                }
                EnsureBreak(1);
                StringBuilder row = new StringBuilder("|");
                for (int i = 0; i < _cells.Count; i++)
                {
                    row.Append(' ');
                    row.Append(_cells[i].Replace('|', '/'));
                    row.Append(" |");
                }
                AppendLine(row.ToString());
                if (_tableRows == 0)
                {
                    StringBuilder separator = new StringBuilder("|");
                    for (int i = 0; i < _cells.Count; i++)
                    {
                        separator.Append(" --- |");
                    }
                    AppendLine(separator.ToString());
                }
                _tableRows++;
                _cells.Clear();
            }

            private void EnsureBreak(int count)
            {
                if (_inCell)
                {
                    return;
                }
                int have = 0;
                int index = _out.Length - 1;
                while (index >= 0 && (_out[index] == '\n' || _out[index] == ' '))
                {
                    if (_out[index] == '\n')
                    {
                        have++;
                    }
                    index--;
                }
                if (have == 0 && _out.Length == 0)
                {
                    return;
                }
                _out.Length = index + 1;
                for (int i = 0; i < count; i++)
                {
                    _out.Append('\n');
                }
            }

            private void HandleAnchor(string attributes, bool closing)
            {
                if (closing)
                {
                    HandleAnchorClose();
                    return;
                }
                string? href = Attribute(attributes, "href");
                _links.Add(href == null ? string.Empty : href);
                AppendInline("[");
            }

            private void HandleAnchorClose()
            {
                string href = _links.Count > 0 ? _links[_links.Count - 1] : string.Empty;
                if (_links.Count > 0)
                {
                    _links.RemoveAt(_links.Count - 1);
                }
                AppendInline(string.IsNullOrWhiteSpace(href) ? "]" : "](" + href + ")");
            }

            private void HandleBlockquote(bool closing)
            {
                EnsureBreak(2);
                if (!closing)
                {
                    AppendInline("> ");
                }
            }

            private void HandleCell(bool closing)
            {
                if (closing)
                {
                    _cells.Add(_cell.ToString().Trim());
                    _cell.Clear();
                    _inCell = false;
                    return;
                }
                _cell.Clear();
                _inCell = true;
            }

            private void HandleHeading(string name, bool closing)
            {
                if (closing)
                {
                    EnsureBreak(2);
                    return;
                }
                int level = name[1] - '0';
                EnsureBreak(2);
                AppendInline(new string('#', level) + " ");
            }

            private void HandleImage(string attributes)
            {
                string? alt = Attribute(attributes, "alt");
                string? src = Attribute(attributes, "src");
                if (!string.IsNullOrWhiteSpace(src))
                {
                    string altText = alt == null ? string.Empty : alt;
                    AppendInline("![" + altText + "](" + src + ")");
                }
            }

            private bool HandleInlineTag(string name, string attributes, bool closing)
            {
                if (string.Equals(name, "strong", StringComparison.Ordinal) || string.Equals(name, "b", StringComparison.Ordinal))
                {
                    AppendInline("**");
                    return true;
                }
                if (string.Equals(name, "em", StringComparison.Ordinal) || string.Equals(name, "i", StringComparison.Ordinal))
                {
                    AppendInline("*");
                    return true;
                }
                if (string.Equals(name, "code", StringComparison.Ordinal))
                {
                    if (!_inPre)
                    {
                        AppendInline("`");
                    }
                    return true;
                }
                if (string.Equals(name, "a", StringComparison.Ordinal))
                {
                    HandleAnchor(attributes, closing);
                    return true;
                }
                return false;
            }

            private void HandleListItem(bool closing)
            {
                if (closing)
                {
                    EnsureBreak(1);
                    return;
                }
                EnsureBreak(_lists.Count == 0 ? 2 : 1);
                ListState? list = _lists.Count > 0 ? _lists[_lists.Count - 1] : null;
                int indent = _lists.Count > 0 ? (_lists.Count - 1) * 2 : 0;
                string marker = "- ";
                if (list != null && list.Ordered)
                {
                    list.Counter++;
                    marker = list.Counter.ToString(System.Globalization.CultureInfo.InvariantCulture) + ". ";
                }
                AppendInline(new string(' ', indent) + marker);
            }

            private void HandleListTag(string name, bool closing)
            {
                if (closing)
                {
                    if (_lists.Count > 0)
                    {
                        _lists.RemoveAt(_lists.Count - 1);
                    }
                    EnsureBreak(2);
                    return;
                }
                EnsureBreak(_lists.Count == 0 ? 2 : 1);
                _lists.Add(new ListState(string.Equals(name, "ol", StringComparison.Ordinal)));
            }

            private void HandlePre(bool closing)
            {
                if (closing)
                {
                    EnsureBreak(1);
                    AppendLine("```");
                    EnsureBreak(2);
                    _inPre = false;
                    return;
                }
                EnsureBreak(2);
                AppendLine("```");
                _inPre = true;
            }

            private bool HandleStructuralTag(string name, bool closing)
            {
                if (IsHeading(name))
                {
                    HandleHeading(name, closing);
                    return true;
                }
                if (IsBlockTag(name))
                {
                    EnsureBreak(2);
                    return true;
                }
                if (string.Equals(name, "pre", StringComparison.Ordinal))
                {
                    HandlePre(closing);
                    return true;
                }
                if (string.Equals(name, "blockquote", StringComparison.Ordinal))
                {
                    HandleBlockquote(closing);
                    return true;
                }
                if (IsListTag(name))
                {
                    HandleListTag(name, closing);
                    return true;
                }
                if (string.Equals(name, "li", StringComparison.Ordinal))
                {
                    HandleListItem(closing);
                    return true;
                }
                return false;
            }

            private void HandleTableTag(string name, bool closing)
            {
                if (string.Equals(name, "table", StringComparison.Ordinal))
                {
                    EnsureBreak(2);
                    if (!closing)
                    {
                        _tableRows = 0;
                    }
                    return;
                }
                if (string.Equals(name, "tr", StringComparison.Ordinal))
                {
                    if (closing)
                    {
                        EndRow();
                    }
                    else
                    {
                        _cells.Clear();
                    }
                    return;
                }
                if (IsCellTag(name))
                {
                    HandleCell(closing);
                }
            }

            private void HandleTag(string raw)
            {
                string tag = raw.Trim();
                if (tag.Length == 0)
                {
                    return;
                }
                bool closing = tag[0] == '/';
                if (closing)
                {
                    tag = tag.Substring(1).Trim();
                }
                bool selfClosing = tag.EndsWith("/", StringComparison.Ordinal);
                if (selfClosing)
                {
                    tag = tag.Substring(0, tag.Length - 1).Trim();
                }

                int space = tag.IndexOfAny(new char[] { ' ', '\t', '\r', '\n' });
                string name = (space < 0 ? tag : tag.Substring(0, space)).ToLowerInvariant();
                string attributes = space < 0 ? string.Empty : tag.Substring(space);
                if (!closing && HandleVoidTag(name, attributes))
                {
                    return;
                }
                if (HandleInlineTag(name, attributes, closing))
                {
                    return;
                }
                if (HandleStructuralTag(name, closing))
                {
                    return;
                }
                HandleTableTag(name, closing);
            }

            private bool HandleVoidTag(string name, string attributes)
            {
                if (string.Equals(name, "br", StringComparison.Ordinal))
                {
                    AppendInline("\n");
                    return true;
                }
                if (string.Equals(name, "hr", StringComparison.Ordinal))
                {
                    EnsureBreak(2);
                    AppendLine("---");
                    EnsureBreak(2);
                    return true;
                }
                if (string.Equals(name, "img", StringComparison.Ordinal))
                {
                    HandleImage(attributes);
                    return true;
                }
                return false;
            }

            private static bool IsAttributeNameBoundary(char next)
            {
                return next == '=' || next == ' ' || next == '\t' || next == '\r' || next == '\n';
            }

            private static bool IsBlockTag(string name)
            {
                return string.Equals(name, "p", StringComparison.Ordinal)
                    || string.Equals(name, "div", StringComparison.Ordinal)
                    || string.Equals(name, "section", StringComparison.Ordinal)
                    || string.Equals(name, "article", StringComparison.Ordinal)
                    || string.Equals(name, "main", StringComparison.Ordinal);
            }

            private static bool IsCellTag(string name)
            {
                return string.Equals(name, "td", StringComparison.Ordinal) || string.Equals(name, "th", StringComparison.Ordinal);
            }

            private static bool IsHeading(string name)
            {
                return name.Length == 2 && name[0] == 'h' && name[1] >= '1' && name[1] <= '6';
            }

            private static bool IsListTag(string name)
            {
                return string.Equals(name, "ul", StringComparison.Ordinal) || string.Equals(name, "ol", StringComparison.Ordinal);
            }

            private static string? ReadAttributeValue(string attributes, int after)
            {
                int equals = attributes.IndexOf('=', after);
                if (equals < 0)
                {
                    return null;
                }
                int valueStart = equals + 1;
                while (valueStart < attributes.Length && char.IsWhiteSpace(attributes[valueStart]))
                {
                    valueStart++;
                }
                if (valueStart >= attributes.Length)
                {
                    return null;
                }
                char quote = attributes[valueStart];
                if (quote == '"' || quote == '\'')
                {
                    return ReadQuotedValue(attributes, valueStart, quote);
                }
                int valueEnd = valueStart;
                while (valueEnd < attributes.Length && !char.IsWhiteSpace(attributes[valueEnd]) && attributes[valueEnd] != '>')
                {
                    valueEnd++;
                }
                return attributes.Substring(valueStart, valueEnd - valueStart);
            }

            private static string? ReadQuotedValue(string attributes, int valueStart, char quote)
            {
                int end = attributes.IndexOf(quote, valueStart + 1);
                if (end < 0)
                {
                    return null;
                }
                return attributes.Substring(valueStart + 1, end - valueStart - 1);
            }

            private sealed class ListState
            {
                public ListState(bool ordered)
                {
                    Ordered = ordered;
                }

                [System.Text.Json.Serialization.JsonPropertyOrder(1)]
                public int Counter { get; set; }

                [System.Text.Json.Serialization.JsonPropertyOrder(0)]
                public bool Ordered { get; }
            }
        }
    }
}
