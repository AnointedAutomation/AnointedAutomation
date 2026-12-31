// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Reads the doc comment in front of a declaration. The comment text is parsed here, because a project that does not
    /// generate a documentation file compiles with DocumentationMode.None, where /// is an ordinary comment.
    /// </summary>
    internal static class DocComment
    {
        /// <summary>Reads the doc comment in front of a declaration.</summary>
        /// <param name="declaration">The declaration.</param>
        /// <returns>The top-level elements, or null when there is no doc comment.</returns>
        internal static IReadOnlyList<DocCommentElement>? Read(SyntaxNode declaration)
        {
            List<SyntaxTrivia> comments = declaration.GetLeadingTrivia().Where(IsDocComment).ToList();
            if (comments.Count == 0)
            {
                return null;
            }

            TextSpan span = TextSpan.FromBounds(comments[0].FullSpan.Start, comments[comments.Count - 1].FullSpan.End);
            string text = declaration.SyntaxTree.GetText().ToString(span);
            List<DocCommentElement> elements = new List<DocCommentElement>();
            foreach (SyntaxTrivia trivia in SyntaxFactory.ParseLeadingTrivia(text))
            {
                DocumentationCommentTriviaSyntax? comment = trivia.GetStructure() as DocumentationCommentTriviaSyntax;
                if (comment == null)
                {
                    continue;
                }

                foreach (XmlNodeSyntax node in comment.Content)
                {
                    DocCommentElement? element = Element(node, declaration.SyntaxTree, span.Start);
                    if (element != null)
                    {
                        elements.Add(element);
                    }
                }
            }

            return elements;
        }

        /// <summary>Creates an element from its name and attributes.</summary>
        /// <param name="tag">The element name.</param>
        /// <param name="attributes">The attributes of the element.</param>
        /// <param name="hasContent">Whether the element has content.</param>
        /// <param name="location">Where to report.</param>
        /// <returns>The element.</returns>
        private static DocCommentElement Create(
            XmlNameSyntax tag,
            SyntaxList<XmlAttributeSyntax> attributes,
            bool hasContent,
            Location location)
        {
            XmlNameAttributeSyntax? name = attributes.OfType<XmlNameAttributeSyntax>().FirstOrDefault();
            return new DocCommentElement(
                tag.LocalName.ValueText,
                name == null ? string.Empty : name.Identifier.Identifier.ValueText,
                hasContent,
                attributes.OfType<XmlCrefAttributeSyntax>().Any(),
                location);
        }

        /// <summary>Reads one node of a doc comment.</summary>
        /// <param name="node">The node.</param>
        /// <param name="tree">The tree that holds the declaration.</param>
        /// <param name="offset">Where the doc comment starts in the tree.</param>
        /// <returns>The element, or null when the node is not an element.</returns>
        private static DocCommentElement? Element(XmlNodeSyntax node, SyntaxTree tree, int offset)
        {
            Location location = Location.Create(tree, new TextSpan(offset + node.SpanStart, node.Span.Length));
            XmlElementSyntax? element = node as XmlElementSyntax;
            if (element != null)
            {
                return Create(element.StartTag.Name, element.StartTag.Attributes, element.Content.Any(IsContent), location);
            }

            XmlEmptyElementSyntax? empty = node as XmlEmptyElementSyntax;
            return empty == null ? null : Create(empty.Name, empty.Attributes, false, location);
        }

        /// <summary>
        /// Decides whether a node inside an element counts as content: text that is not whitespace, or a child such as
        /// see or c.
        /// </summary>
        /// <param name="node">The node.</param>
        /// <returns>True when it counts.</returns>
        private static bool IsContent(XmlNodeSyntax node)
        {
            XmlTextSyntax? text = node as XmlTextSyntax;
            if (text != null)
            {
                return text.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText));
            }

            XmlCDataSectionSyntax? data = node as XmlCDataSectionSyntax;
            if (data != null)
            {
                return data.TextTokens.Any(token => !string.IsNullOrWhiteSpace(token.ValueText));
            }

            return !node.IsKind(SyntaxKind.XmlComment);
        }

        /// <summary>Decides whether a trivia is a doc comment in any documentation mode.</summary>
        /// <param name="trivia">The trivia.</param>
        /// <returns>True for a doc comment.</returns>
        private static bool IsDocComment(SyntaxTrivia trivia)
        {
            if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            {
                return true;
            }

            if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
            {
                return StartsDocComment(trivia.ToString(), "///", '/');
            }

            return trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                && trivia.ToString().Length > 4
                && StartsDocComment(trivia.ToString(), "/**", '*');
        }

        /// <summary>Decides whether a comment opens as a doc comment; four slashes or three asterisks do not.</summary>
        /// <param name="comment">The comment text.</param>
        /// <param name="opening">The characters a doc comment opens with.</param>
        /// <param name="repeated">The character that, repeated, makes it an ordinary comment.</param>
        /// <returns>True for a doc comment.</returns>
        private static bool StartsDocComment(string comment, string opening, char repeated)
        {
            return comment.StartsWith(opening, StringComparison.Ordinal)
                && (comment.Length == opening.Length || comment[opening.Length] != repeated);
        }
    }
}
