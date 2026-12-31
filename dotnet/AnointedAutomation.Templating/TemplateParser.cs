// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// Parses the small <c>{{ }}</c> template syntax into an immutable <see cref="Template"/>.
    /// </summary>
    public static class TemplateParser
    {
        /// <summary>
        /// Parses a template source in one pass and reports syntax errors with 1-based line and column positions.
        /// </summary>
        /// <param name="source">The template source text.</param>
        /// <param name="options">The options the template is parsed and rendered with.</param>
        /// <returns>The parsed, immutable template.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="options"/> is null.</exception>
        /// <exception cref="TemplateSyntaxException">
        /// The source has an unterminated tag, an invalid variable path or directive, a stray <c>{{else}}</c> or
        /// <c>{{/if}}</c>, an unmatched <c>{{#if}}</c>, or nesting deeper than
        /// <see cref="TemplateOptions.MaxNestingDepth"/>.
        /// </exception>
        public static Template Parse(string source, TemplateOptions options)
        {
            if (object.ReferenceEquals(source, null))
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (object.ReferenceEquals(options, null))
            {
                throw new ArgumentNullException(nameof(options));
            }

            ParserState state = new ParserState(source, options);
            return state.ParseTemplate();
        }

        /// <summary>
        /// The single-pass scanner behind <see cref="TemplateParser.Parse(string, TemplateOptions)"/>.
        /// </summary>
        private sealed class ParserState
        {
            /// <summary>The open conditional blocks, innermost last.</summary>
            private readonly Stack<IfNode> openBlocks = new Stack<IfNode>();

            /// <summary>The options the source is parsed with.</summary>
            private readonly TemplateOptions options;

            /// <summary>The source text being scanned.</summary>
            private readonly string source;

            /// <summary>The 1-based current column.</summary>
            private int column = 1;

            /// <summary>The 0-based index of the next character to read.</summary>
            private int index;

            /// <summary>The 1-based current line.</summary>
            private int line = 1;

            /// <summary>
            /// Creates the scanner state at line 1, column 1.
            /// </summary>
            /// <param name="source">The source text.</param>
            /// <param name="options">The parse options.</param>
            internal ParserState(string source, TemplateOptions options)
            {
                this.source = source;
                this.options = options;
            }

            /// <summary>
            /// Scans the whole source and builds the template, or throws on the first syntax error.
            /// </summary>
            /// <returns>The parsed template.</returns>
            /// <exception cref="TemplateSyntaxException">The source is not valid.</exception>
            public Template ParseTemplate()
            {
                List<TemplateNode> rootNodes = new List<TemplateNode>();
                StringBuilder buffer = new StringBuilder();
                int textLine = 1;
                int textColumn = 1;
                while (index < source.Length)
                {
                    if (source[index] == '\\')
                    {
                        AppendEscape(buffer, ref textLine, ref textColumn);
                        continue;
                    }

                    if (IsTagStart())
                    {
                        AppendText(CurrentList(rootNodes), buffer, textLine, textColumn);
                        int tagLine = line;
                        int tagColumn = column;
                        string tag = ReadTag(tagLine, tagColumn);
                        ProcessTag(tag, tagLine, tagColumn, rootNodes);
                        continue;
                    }

                    AppendLiteral(buffer, source[index], ref textLine, ref textColumn);
                    Advance(1);
                }

                AppendText(CurrentList(rootNodes), buffer, textLine, textColumn);
                if (openBlocks.Count > 0)
                {
                    IfNode open = openBlocks.Peek();
                    throw Syntax(
                        open.Line,
                        open.Column,
                        "the #if block for '" + open.Path + "' is not closed with '{{/if}}'.");
                }

                return new Template(rootNodes, options);
            }

            /// <summary>
            /// Moves the scanner forward by a number of characters, tracking line and column.
            /// </summary>
            /// <param name="count">The number of characters to consume.</param>
            private void Advance(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    if (source[index] == '\n')
                    {
                        line++;
                        column = 1;
                    }
                    else
                    {
                        column++;
                    }

                    index++;
                }
            }

            /// <summary>
            /// Consumes a backslash escape: <c>\{{</c> becomes literal <c>{{</c>, <c>\\</c> becomes literal <c>\</c>,
            /// and any other backslash stays a literal backslash.
            /// </summary>
            /// <param name="buffer">The pending literal text.</param>
            /// <param name="textLine">The 1-based line where the buffered text starts.</param>
            /// <param name="textColumn">The 1-based column where the buffered text starts.</param>
            private void AppendEscape(StringBuilder buffer, ref int textLine, ref int textColumn)
            {
                RecordTextStart(buffer, ref textLine, ref textColumn);
                bool escapedBraces = index + 2 < source.Length && source[index + 1] == '{' && source[index + 2] == '{';
                if (escapedBraces)
                {
                    buffer.Append("{{");
                    Advance(3);
                    return;
                }

                bool escapedBackslash = index + 1 < source.Length && source[index + 1] == '\\';
                buffer.Append('\\');
                Advance(escapedBackslash ? 2 : 1);
            }

            /// <summary>
            /// Appends one literal character to the text buffer.
            /// </summary>
            /// <param name="buffer">The pending literal text.</param>
            /// <param name="character">The character to append.</param>
            /// <param name="textLine">The 1-based line where the buffered text starts.</param>
            /// <param name="textColumn">The 1-based column where the buffered text starts.</param>
            private void AppendLiteral(StringBuilder buffer, char character, ref int textLine, ref int textColumn)
            {
                RecordTextStart(buffer, ref textLine, ref textColumn);
                buffer.Append(character);
            }

            /// <summary>
            /// Flushes buffered literal text into a text node when the buffer is not empty.
            /// </summary>
            /// <param name="target">The node list that receives the node.</param>
            /// <param name="buffer">The pending literal text.</param>
            /// <param name="startLine">The 1-based line where the buffered text starts.</param>
            /// <param name="startColumn">The 1-based column where the buffered text starts.</param>
            private static void AppendText(List<TemplateNode> target, StringBuilder buffer, int startLine, int startColumn)
            {
                if (buffer.Length == 0)
                {
                    return;
                }

                target.Add(new TextNode(buffer.ToString(), startLine, startColumn));
                buffer.Clear();
            }

            /// <summary>
            /// Gets the node list that receives the next parsed node: the root list or the open block's branch.
            /// </summary>
            /// <param name="rootNodes">The root node list.</param>
            /// <returns>The active node list.</returns>
            private List<TemplateNode> CurrentList(List<TemplateNode> rootNodes)
            {
                if (openBlocks.Count == 0)
                {
                    return rootNodes;
                }

                IfNode open = openBlocks.Peek();
                if (open.InElse)
                {
                    return open.ElseNodes;
                }

                return open.ThenNodes;
            }

            /// <summary>
            /// Finds the index of the <c>}}</c> that closes a tag.
            /// </summary>
            /// <param name="contentStart">The index of the first character after <c>{{</c>.</param>
            /// <returns>The index of the first closing brace, or -1 when the tag is not closed.</returns>
            private int FindTagEnd(int contentStart)
            {
                int cursor = contentStart;
                while (cursor + 1 < source.Length)
                {
                    if (source[cursor] == '}' && source[cursor + 1] == '}')
                    {
                        return cursor;
                    }

                    cursor++;
                }

                return -1;
            }

            /// <summary>
            /// Tells whether a character is an ASCII decimal digit.
            /// </summary>
            /// <param name="character">The character to check.</param>
            /// <returns>True when the character is in '0' to '9'.</returns>
            private static bool IsDigit(char character)
            {
                return character >= '0' && character <= '9';
            }

            /// <summary>
            /// Tells whether a character is an ASCII letter.
            /// </summary>
            /// <param name="character">The character to check.</param>
            /// <returns>True when the character is in 'A' to 'Z' or 'a' to 'z'.</returns>
            private static bool IsLetter(char character)
            {
                return character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z';
            }

            /// <summary>
            /// Tells whether the scanner sits at the start of a <c>{{</c> tag.
            /// </summary>
            /// <returns>True when the next two characters are <c>{{</c>.</returns>
            private bool IsTagStart()
            {
                return source[index] == '{' && index + 1 < source.Length && source[index + 1] == '{';
            }

            /// <summary>
            /// Tells whether one path segment matches <c>[A-Za-z_][A-Za-z0-9_]*</c>.
            /// </summary>
            /// <param name="segment">The segment to check.</param>
            /// <returns>True when the segment is valid.</returns>
            private static bool IsValidSegment(string segment)
            {
                if (segment.Length == 0)
                {
                    return false;
                }

                if (!IsLetter(segment[0]) && segment[0] != '_')
                {
                    return false;
                }

                for (int i = 1; i < segment.Length; i++)
                {
                    char character = segment[i];
                    if (!IsLetter(character) && !IsDigit(character) && character != '_')
                    {
                        return false;
                    }
                }

                return true;
            }

            /// <summary>
            /// Splits and validates a dotted variable path.
            /// </summary>
            /// <param name="path">The path text, already trimmed.</param>
            /// <param name="tagLine">The 1-based line of the tag.</param>
            /// <param name="tagColumn">The 1-based column of the tag.</param>
            /// <returns>The path segments in order.</returns>
            /// <exception cref="TemplateSyntaxException">The path is empty or a segment is not a valid name.</exception>
            private static IReadOnlyList<string> ParsePath(string path, int tagLine, int tagColumn)
            {
                if (path.Length == 0)
                {
                    throw Syntax(tagLine, tagColumn, "the tag has no variable path.");
                }

                string[] parts = path.Split('.');
                List<string> segments = new List<string>(parts.Length);
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i];
                    if (!IsValidSegment(part))
                    {
                        throw Syntax(
                            tagLine,
                            tagColumn,
                            "the variable path '" + path + "' is invalid: each segment must match [A-Za-z_][A-Za-z0-9_]* and be joined by dots.");
                    }

                    segments.Add(part);
                }

                return segments.AsReadOnly();
            }

            /// <summary>
            /// Handles an <c>{{else}}</c> tag.
            /// </summary>
            /// <param name="tagLine">The 1-based line of the tag.</param>
            /// <param name="tagColumn">The 1-based column of the tag.</param>
            /// <exception cref="TemplateSyntaxException">There is no open block, or the block already has an else branch.</exception>
            private void ProcessElseTag(int tagLine, int tagColumn)
            {
                if (openBlocks.Count == 0)
                {
                    throw Syntax(tagLine, tagColumn, "the tag '{{else}}' has no open #if block.");
                }

                IfNode open = openBlocks.Peek();
                if (open.InElse)
                {
                    throw Syntax(tagLine, tagColumn, "the tag '{{else}}' repeats an else branch for '" + open.Path + "'.");
                }

                open.InElse = true;
            }

            /// <summary>
            /// Handles an <c>{{/if}}</c> tag.
            /// </summary>
            /// <param name="tagLine">The 1-based line of the tag.</param>
            /// <param name="tagColumn">The 1-based column of the tag.</param>
            /// <exception cref="TemplateSyntaxException">There is no open block.</exception>
            private void ProcessEndIfTag(int tagLine, int tagColumn)
            {
                if (openBlocks.Count == 0)
                {
                    throw Syntax(tagLine, tagColumn, "the tag '{{/if}}' has no open #if block.");
                }

                openBlocks.Pop();
            }

            /// <summary>
            /// Handles an <c>{{#if path}}</c> tag and opens the block.
            /// </summary>
            /// <param name="tag">The tag text, trimmed.</param>
            /// <param name="tagLine">The 1-based line of the tag.</param>
            /// <param name="tagColumn">The 1-based column of the tag.</param>
            /// <param name="rootNodes">The root node list.</param>
            /// <exception cref="TemplateSyntaxException">The directive is unsupported, the path is invalid or the depth is too large.</exception>
            private void ProcessIfTag(string tag, int tagLine, int tagColumn, List<TemplateNode> rootNodes)
            {
                bool startsWithIf = tag.Length >= 3 && string.Equals(tag.Substring(0, 3), "#if", StringComparison.Ordinal);
                bool hasPathSeparator = tag.Length > 3 && char.IsWhiteSpace(tag[3]);
                if (!startsWithIf || !hasPathSeparator)
                {
                    throw Syntax(tagLine, tagColumn, "the directive '{{" + tag + "}}' is not supported; use {{#if path}}, {{else}} or {{/if}}.");
                }

                string conditionPath = tag.Substring(3).Trim();
                IReadOnlyList<string> conditionSegments = ParsePath(conditionPath, tagLine, tagColumn);
                int depth = openBlocks.Count + 1;
                if (depth > options.MaxNestingDepth)
                {
                    throw Syntax(
                        tagLine,
                        tagColumn,
                        "the #if block for '" + conditionPath + "' has depth " + depth + ", above the limit of " + options.MaxNestingDepth + ".");
                }

                IfNode node = new IfNode(conditionPath, conditionSegments, tagLine, tagColumn);
                CurrentList(rootNodes).Add(node);
                openBlocks.Push(node);
            }

            /// <summary>
            /// Handles one tag: a variable, an <c>#if</c>, an <c>else</c> or a <c>/if</c>.
            /// </summary>
            /// <param name="tag">The tag text between <c>{{</c> and <c>}}</c>, trimmed.</param>
            /// <param name="tagLine">The 1-based line of the tag.</param>
            /// <param name="tagColumn">The 1-based column of the tag.</param>
            /// <param name="rootNodes">The root node list.</param>
            /// <exception cref="TemplateSyntaxException">The tag is empty, unknown or misplaced.</exception>
            private void ProcessTag(string tag, int tagLine, int tagColumn, List<TemplateNode> rootNodes)
            {
                if (tag.Length == 0)
                {
                    throw Syntax(tagLine, tagColumn, "the tag '{{}}' is empty.");
                }

                if (tag[0] == '#')
                {
                    ProcessIfTag(tag, tagLine, tagColumn, rootNodes);
                    return;
                }

                if (string.Equals(tag, "else", StringComparison.Ordinal))
                {
                    ProcessElseTag(tagLine, tagColumn);
                    return;
                }

                if (string.Equals(tag, "/if", StringComparison.Ordinal))
                {
                    ProcessEndIfTag(tagLine, tagColumn);
                    return;
                }

                IReadOnlyList<string> segments = ParsePath(tag, tagLine, tagColumn);
                CurrentList(rootNodes).Add(new VariableNode(tag, segments, tagLine, tagColumn));
            }

            /// <summary>
            /// Reads a tag up to and including its closing <c>}}</c> and moves the scanner past it.
            /// </summary>
            /// <param name="tagLine">The 1-based line of the opening braces.</param>
            /// <param name="tagColumn">The 1-based column of the opening braces.</param>
            /// <returns>The trimmed tag text.</returns>
            /// <exception cref="TemplateSyntaxException">The tag is not closed.</exception>
            private string ReadTag(int tagLine, int tagColumn)
            {
                int tagEnd = FindTagEnd(index + 2);
                if (tagEnd < 0)
                {
                    throw Syntax(tagLine, tagColumn, "the tag starting with '{{' is not closed with '}}'.");
                }

                string tag = source.Substring(index + 2, tagEnd - index - 2);
                Advance(tagEnd + 2 - index);
                return tag.Trim();
            }

            /// <summary>
            /// Records where buffered literal text starts when the buffer is empty.
            /// </summary>
            /// <param name="buffer">The pending literal text.</param>
            /// <param name="textLine">The 1-based line where the buffered text starts.</param>
            /// <param name="textColumn">The 1-based column where the buffered text starts.</param>
            private void RecordTextStart(StringBuilder buffer, ref int textLine, ref int textColumn)
            {
                if (buffer.Length == 0)
                {
                    textLine = line;
                    textColumn = column;
                }
            }

            /// <summary>
            /// Builds a syntax error with the 1-based position and the plain-language detail.
            /// </summary>
            /// <param name="errorLine">The 1-based line.</param>
            /// <param name="errorColumn">The 1-based column.</param>
            /// <param name="detail">What is wrong.</param>
            /// <returns>The exception to throw.</returns>
            private static TemplateSyntaxException Syntax(int errorLine, int errorColumn, string detail)
            {
                return new TemplateSyntaxException(
                    "Template syntax error at line " + errorLine + ", column " + errorColumn + ": " + detail,
                    errorLine,
                    errorColumn);
            }
        }
    }
}
