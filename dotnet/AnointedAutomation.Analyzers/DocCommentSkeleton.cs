// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Writes the XML doc comment layout of one declaration, for the AA0008 and AA0010 code fixes and for tools that
    /// write doc comments. Which tags a declaration needs, and which are wrong, comes from
    /// <see cref="DocCommentInspector"/>.
    /// </summary>
    public static class DocCommentSkeleton
    {
        private const string Exterior = "///";
        private const string ReturnsKey = "returns";
        private const string SummaryKey = "summary";

        /// <summary>
        /// Builds the <c>///</c> lines of a complete doc comment. Every line is indented like the declaration and ends
        /// with a line break, so the result goes in front of the indentation of the declaration's first line.
        /// </summary>
        /// <param name="declaration">The declaration, a node for which <see cref="DocCommentInspector.IsDocumentable"/> is true.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <param name="texts">The XML content of the elements, keyed like <see cref="DocCommentInspector.RequiredTags"/>. It is written as is, so the caller escapes plain text. An absent key writes an empty element.</param>
        /// <returns>The doc comment.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static SyntaxTriviaList Build(SyntaxNode declaration, ISymbol symbol, IReadOnlyDictionary<string, string> texts)
        {
            if (declaration == null)
            {
                throw new ArgumentNullException(nameof(declaration));
            }

            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            SourceText source = declaration.SyntaxTree.GetText();
            string indent = Indent(source, declaration.SpanStart);
            string lineBreak = LineBreak(source, declaration.SpanStart);
            IEnumerable<string> lines = DocCommentInspector.RequiredTags(declaration, symbol)
                .SelectMany(key => Element(key, texts))
                .Select(line => Line(indent + Exterior, line) + lineBreak);
            return SyntaxFactory.ParseLeadingTrivia(string.Concat(lines));
        }

        /// <summary>Creates the change that puts whole comment lines in front of a declaration.</summary>
        /// <param name="declaration">The declaration.</param>
        /// <param name="comment">The indented lines, each ending with a line break, as <see cref="Build"/> writes them.</param>
        /// <returns>The change. A declaration that shares its line with other code is moved to its own line.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static TextChange Insertion(SyntaxNode declaration, string comment)
        {
            if (declaration == null)
            {
                throw new ArgumentNullException(nameof(declaration));
            }

            if (comment == null)
            {
                throw new ArgumentNullException(nameof(comment));
            }

            SourceText source = declaration.SyntaxTree.GetText();
            TextLine line = source.Lines.GetLineFromPosition(declaration.SpanStart);
            if (string.IsNullOrWhiteSpace(source.ToString(TextSpan.FromBounds(line.Start, declaration.SpanStart))))
            {
                return new TextChange(new TextSpan(line.Start, 0), comment);
            }

            string moved = LineBreak(source, declaration.SpanStart) + comment + Indent(source, declaration.SpanStart);
            return new TextChange(new TextSpan(declaration.SpanStart, 0), moved);
        }

        /// <summary>
        /// Repairs the tag set of an existing doc comment: adds the missing <c>param</c>, <c>typeparam</c> and
        /// <c>returns</c> elements in declaration order, removes the stale and unexpected ones, and removes an
        /// <c>inheritdoc</c> with nothing to inherit, adding a blank summary when there is none. Existing text is never
        /// edited.
        /// </summary>
        /// <param name="declaration">The declaration, a node for which <see cref="DocCommentInspector.IsDocumentable"/> is true.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The declaration as parsed from the repaired source, or <paramref name="declaration"/> itself when there is nothing to repair.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static SyntaxNode Repair(SyntaxNode declaration, ISymbol symbol)
        {
            if (declaration == null)
            {
                throw new ArgumentNullException(nameof(declaration));
            }

            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            IReadOnlyList<DocCommentElement>? elements = DocComment.Read(declaration);
            if (elements == null)
            {
                return declaration;
            }

            ImmutableArray<DocCommentFinding> findings = DocCommentInspector.Inspect(declaration, symbol);
            SourceText source = declaration.SyntaxTree.GetText();
            List<TextSpan> removed = findings.Where(IsRemoval).Select(finding => finding.Location.SourceSpan).ToList();
            List<DocCommentElement> kept = elements.Where(element => !removed.Contains(element.Location.SourceSpan)).ToList();
            List<TextChange> changes = Additions(declaration, symbol, findings, kept);

            // An addition that already overwrites a removed element removes it.
            List<TextSpan> overwritten = changes.Select(change => change.Span).ToList();
            changes.AddRange(removed.Where(span => !overwritten.Contains(span)).Select(span => Removal(source, span)));
            if (changes.Count == 0)
            {
                return declaration;
            }

            SourceText repaired = source.WithChanges(changes.OrderBy(change => change.Span.Start).ThenBy(change => change.Span.Length));

            // Every change is in front of the declaration, so it moves by exactly what the text grew or shrank.
            int start = declaration.SpanStart + repaired.Length - source.Length;
            return declaration.SyntaxTree.WithChangedText(repaired).GetRoot().DescendantNodes()
                .First(node => node.RawKind == declaration.RawKind && node.SpanStart == start);
        }

        /// <summary>Creates the changes that write the missing elements next to the ones in declaration order.</summary>
        private static List<TextChange> Additions(
            SyntaxNode declaration,
            ISymbol symbol,
            ImmutableArray<DocCommentFinding> findings,
            List<DocCommentElement> kept)
        {
            HashSet<string> missing = MissingKeys(findings, kept);
            ImmutableArray<string> order = DocCommentInspector.RequiredTags(declaration, symbol);
            SourceText source = declaration.SyntaxTree.GetText();
            string lineBreak = LineBreak(source, declaration.SpanStart);
            string indent = Indent(source, declaration.SpanStart) + Exterior;
            SortedDictionary<int, string> insertions = new SortedDictionary<int, string>();
            List<string> unanchored = new List<string>();

            for (int index = 0; index < order.Length; index++)
            {
                if (!missing.Contains(order[index]))
                {
                    continue;
                }

                List<string> lines = Element(order[index], ImmutableDictionary<string, string>.Empty);
                DocCommentElement? previous = kept.LastOrDefault(element => IsBetween(order.IndexOf(Key(element)), 0, index));
                DocCommentElement? next = kept.FirstOrDefault(element => IsBetween(order.IndexOf(Key(element)), index + 1, order.Length));
                if (previous != null)
                {
                    int end = previous.Location.SourceSpan.End;
                    Append(insertions, end, After(ExteriorOf(source, previous.Location.SourceSpan.Start), lines, lineBreak));
                }
                else if (next != null)
                {
                    int start = next.Location.SourceSpan.Start;
                    Append(insertions, start, Before(ExteriorOf(source, start), lines, lineBreak));
                }
                else
                {
                    unanchored.AddRange(lines);
                }
            }

            List<TextChange> changes = insertions.Select(pair => new TextChange(new TextSpan(pair.Key, 0), pair.Value)).ToList();
            if (unanchored.Count == 0)
            {
                return changes;
            }

            // Writing over an orphan inheritdoc keeps the new elements inside its comment, whatever that comment's style.
            DocCommentFinding? orphan = findings.FirstOrDefault(finding => finding.kind == DocCommentFindingKind.OrphanInheritDoc);
            if (orphan == null)
            {
                changes.Add(Insertion(declaration, string.Concat(unanchored.Select(line => Line(indent, line) + lineBreak))));
            }
            else
            {
                TextSpan place = orphan.Location.SourceSpan;
                changes.Add(new TextChange(place, InPlace(ExteriorOf(source, place.Start), unanchored, lineBreak)));
            }

            return changes;
        }

        /// <summary>Writes an element that follows another one. Without an exterior it stays on the same line.</summary>
        private static string After(string? exterior, List<string> lines, string lineBreak)
        {
            if (exterior == null)
            {
                return string.Concat(lines);
            }

            return string.Concat(lines.Select(line => lineBreak + Line(exterior, line)));
        }

        /// <summary>Adds text to what is already inserted at a position.</summary>
        private static void Append(SortedDictionary<int, string> insertions, int position, string text)
        {
            if (insertions.ContainsKey(position))
            {
                insertions[position] += text;
                return;
            }

            insertions.Add(position, text);
        }

        /// <summary>Writes an element that goes in front of another one. Without an exterior it stays on the same line.</summary>
        private static string Before(string? exterior, List<string> lines, string lineBreak)
        {
            if (exterior == null)
            {
                return string.Concat(lines);
            }

            return InPlace(exterior, lines, lineBreak) + lineBreak + exterior + " ";
        }

        /// <summary>Gets the lines of the element a <see cref="DocCommentInspector.RequiredTags"/> key names.</summary>
        private static List<string> Element(string key, IReadOnlyDictionary<string, string> texts)
        {
            string text = string.Empty;
            if (texts.ContainsKey(key))
            {
                text = texts[key];
            }

            string[] parts = key.Split(':');
            string open = parts.Length == 1 ? "<" + parts[0] + ">" : "<" + parts[0] + " name=\"" + parts[1] + "\">";
            string close = "</" + parts[0] + ">";
            string[] breaks = { "\r\n", "\n" };
            if (!string.Equals(key, SummaryKey, StringComparison.Ordinal))
            {
                return (open + text + close).Split(breaks, StringSplitOptions.None).ToList();
            }

            List<string> lines = new List<string> { open };
            lines.AddRange(text.Split(breaks, StringSplitOptions.None));
            lines.Add(close);
            return lines;
        }

        /// <summary>Gets the line start up to the <c>///</c> or <c>*</c> in front of a position, or null when other text is there.</summary>
        private static string? ExteriorOf(SourceText source, int position)
        {
            string prefix = source.ToString(TextSpan.FromBounds(source.Lines.GetLineFromPosition(position).Start, position));
            string marker = prefix.Trim();
            bool isExterior = string.Equals(marker, Exterior, StringComparison.Ordinal) || string.Equals(marker, "*", StringComparison.Ordinal);
            return isExterior ? prefix.TrimEnd() : null;
        }

        /// <summary>Writes elements at a position inside a comment line. Without an exterior they stay on that line.</summary>
        private static string InPlace(string? exterior, List<string> lines, string lineBreak)
        {
            if (exterior == null)
            {
                return string.Concat(lines);
            }

            return lines[0] + string.Concat(lines.Skip(1).Select(line => lineBreak + Line(exterior, line)));
        }

        /// <summary>Gets the leading whitespace of the line a position is on.</summary>
        private static string Indent(SourceText source, int position)
        {
            string line = source.Lines.GetLineFromPosition(position).ToString();
            return line.Substring(0, line.Length - line.TrimStart().Length);
        }

        /// <summary>Tells whether a value is at or after the start and before the end.</summary>
        private static bool IsBetween(int value, int start, int end) => value >= start && value < end;

        /// <summary>Tells whether a finding is repaired by removing its element.</summary>
        private static bool IsRemoval(DocCommentFinding finding)
        {
            switch (finding.kind)
            {
                case DocCommentFindingKind.StaleParam:
                case DocCommentFindingKind.StaleTypeParam:
                case DocCommentFindingKind.UnexpectedReturns:
                case DocCommentFindingKind.OrphanInheritDoc:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Gets the <see cref="DocCommentInspector.RequiredTags"/> key of an element.</summary>
        private static string Key(DocCommentElement element)
        {
            return element.Name.Length == 0 ? element.Tag : element.Tag + ":" + element.Name;
        }

        /// <summary>Writes one comment line, with no trailing space when it has no content.</summary>
        private static string Line(string exterior, string content)
        {
            return content.Length == 0 ? exterior : exterior + " " + content;
        }

        /// <summary>Gets the line break of the declaration's line; a file without one gets a line feed.</summary>
        private static string LineBreak(SourceText source, int position)
        {
            TextLine line = source.Lines.GetLineFromPosition(position);
            if (line.EndIncludingLineBreak == line.End)
            {
                line = source.Lines[0];
            }

            string lineBreak = source.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak));
            return lineBreak.Length == 0 ? "\n" : lineBreak;
        }

        /// <summary>Gets the keys of the elements a repair has to add.</summary>
        private static HashSet<string> MissingKeys(ImmutableArray<DocCommentFinding> findings, List<DocCommentElement> kept)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (DocCommentFinding finding in findings)
            {
                switch (finding.kind)
                {
                    case DocCommentFindingKind.MissingParam:
                        keys.Add("param:" + finding.TagName);
                        break;
                    case DocCommentFindingKind.MissingTypeParam:
                        keys.Add("typeparam:" + finding.TagName);
                        break;
                    case DocCommentFindingKind.MissingReturns:
                        keys.Add(ReturnsKey);
                        break;
                    case DocCommentFindingKind.OrphanInheritDoc:
                        if (!kept.Any(element => string.Equals(element.Tag, SummaryKey, StringComparison.Ordinal)))
                        {
                            keys.Add(SummaryKey);
                        }

                        break;
                }
            }

            return keys;
        }

        /// <summary>
        /// Removes an element: its whole lines when nothing but the comment exterior shares them, else only the element.
        /// </summary>
        private static TextChange Removal(SourceText source, TextSpan element)
        {
            TextLine first = source.Lines.GetLineFromPosition(element.Start);
            TextLine last = source.Lines.GetLineFromPosition(element.End);
            bool alone = ExteriorOf(source, element.Start) != null
                && string.IsNullOrWhiteSpace(source.ToString(TextSpan.FromBounds(element.End, last.End)));
            TextSpan span = alone ? TextSpan.FromBounds(first.Start, last.EndIncludingLineBreak) : element;
            return new TextChange(span, string.Empty);
        }
    }
}
