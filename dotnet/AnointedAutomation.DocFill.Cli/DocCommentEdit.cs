// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Works out the change that writes one proposal: a whole comment where there is none, otherwise only the missing
    /// and blank tags of the comment that is there.
    /// </summary>
    internal static class DocCommentEdit
    {
        /// <summary>
        /// Builds the change against the text the member was scanned from.
        /// </summary>
        /// <param name="proposal">The proposal.</param>
        /// <returns>The change, or null when there is nothing it can write.</returns>
        public static TextChange? For(DocProposal proposal)
        {
            SyntaxNode node = proposal.Item.Declaration.Node;
            ISymbol symbol = proposal.Item.Declaration.Symbol;
            if (DocCommentInspector.Inspect(node, symbol).Any(finding => finding.kind == DocCommentFindingKind.Missing))
            {
                string comment = DocCommentSkeleton.Build(node, symbol, DocText.Escaped(proposal.Tags)).ToFullString();
                return DocCommentSkeleton.Insertion(node, comment);
            }

            // Repair adds the missing tags as blank elements; everything it changes is in front of the declaration.
            SyntaxNode repaired = DocCommentSkeleton.Repair(node, symbol);
            TextSpan head = TextSpan.FromBounds(node.FullSpan.Start, node.SpanStart);
            string before = node.SyntaxTree.GetText().ToString(head);
            string after = Fill(
                repaired.SyntaxTree.GetText().ToString(TextSpan.FromBounds(head.Start, repaired.SpanStart)),
                proposal.Tags);
            if (string.Equals(before, after, StringComparison.Ordinal))
            {
                return null;
            }

            return new TextChange(head, after);
        }

        /// <summary>Writes one element with its text, continuing the comment on new lines like the element's own.</summary>
        /// <param name="source">The text in front of the declaration.</param>
        /// <param name="start">Where the element starts.</param>
        /// <param name="key">The tag key.</param>
        /// <param name="text">The plain text.</param>
        /// <returns>The element.</returns>
        private static string Element(SourceText source, int start, string key, string text)
        {
            string[] parts = key.Split(':');
            string open = parts.Length == 1 ? "<" + parts[0] + ">" : "<" + parts[0] + " name=\"" + parts[1] + "\">";
            string close = "</" + parts[0] + ">";
            IReadOnlyList<string> lines = DocText.Lines(text);
            TextLine line = source.Lines.GetLineFromPosition(start);
            string prefix = source.ToString(TextSpan.FromBounds(line.Start, start));
            string marker = prefix.Trim();
            bool isExterior = string.Equals(marker, "///", StringComparison.Ordinal) || string.Equals(marker, "*", StringComparison.Ordinal);
            if (!isExterior)
            {
                return open + string.Join(" ", lines) + close;
            }

            string lineBreak = source.ToString().Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string next = lineBreak + prefix.TrimEnd() + " ";
            return string.Equals(key, "summary", StringComparison.Ordinal)
                ? open + next + string.Join(next, lines) + next + close
                : open + string.Join(next, lines) + close;
        }

        /// <summary>Gets the tag key of an element without content.</summary>
        /// <param name="node">A top-level node of a doc comment.</param>
        /// <returns>The key, or null when the node is not an empty element.</returns>
        private static string? EmptyKey(XmlNodeSyntax node)
        {
            XmlEmptyElementSyntax? empty = node as XmlEmptyElementSyntax;
            if (empty != null)
            {
                return Key(empty.Name, empty.Attributes);
            }

            XmlElementSyntax? element = node as XmlElementSyntax;
            if (element == null || !element.Content.All(IsWhitespace))
            {
                return null;
            }

            return Key(element.StartTag.Name, element.StartTag.Attributes);
        }

        /// <summary>Puts the proposed text into the empty elements it was asked for. An element with content stays.</summary>
        /// <param name="head">The trivia in front of the declaration.</param>
        /// <param name="tags">Plain text by tag key.</param>
        /// <returns>The filled trivia.</returns>
        private static string Fill(string head, IReadOnlyDictionary<string, string> tags)
        {
            SourceText source = SourceText.From(head);
            List<TextChange> changes = new List<TextChange>();
            IEnumerable<XmlNodeSyntax> nodes = SyntaxFactory.ParseLeadingTrivia(head)
                .Select(trivia => trivia.GetStructure())
                .OfType<DocumentationCommentTriviaSyntax>()
                .SelectMany(comment => comment.Content);
            foreach (XmlNodeSyntax node in nodes)
            {
                string? key = EmptyKey(node);
                string? text;
                if (key != null && tags.TryGetValue(key, out text))
                {
                    changes.Add(new TextChange(node.Span, Element(source, node.SpanStart, key, text)));
                }
            }

            return source.WithChanges(changes).ToString();
        }

        /// <summary>Decides whether a node is only whitespace text.</summary>
        /// <param name="node">The node.</param>
        /// <returns>True when it is.</returns>
        private static bool IsWhitespace(XmlNodeSyntax node)
        {
            XmlTextSyntax? text = node as XmlTextSyntax;
            return text != null && text.TextTokens.All(token => string.IsNullOrWhiteSpace(token.ValueText));
        }

        /// <summary>Builds a tag key like <see cref="DocCommentInspector.RequiredTags"/> does.</summary>
        /// <param name="tag">The element name.</param>
        /// <param name="attributes">The attributes.</param>
        /// <returns>The key.</returns>
        private static string Key(XmlNameSyntax tag, SyntaxList<XmlAttributeSyntax> attributes)
        {
            XmlNameAttributeSyntax? name = attributes.OfType<XmlNameAttributeSyntax>().FirstOrDefault();
            return name == null
                ? tag.LocalName.ValueText
                : tag.LocalName.ValueText + ":" + name.Identifier.Identifier.ValueText;
        }
    }
}
