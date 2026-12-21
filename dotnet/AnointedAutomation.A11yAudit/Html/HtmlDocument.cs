// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit.Html
{
    /// <summary>
    /// A parsed page: the root <c>html</c> element and every element in document order. The parser tolerates invalid
    /// HTML, so a rule can always read a tree; the supported subset is in the package README.
    /// </summary>
    public sealed class HtmlDocument
    {
        private readonly List<HtmlElement> _allElements;

        /// <summary>Creates a document; only the parser calls this.</summary>
        /// <param name="root">The root <c>html</c> element.</param>
        /// <param name="allElements">Every element in document order, root first.</param>
        internal HtmlDocument(HtmlElement root, List<HtmlElement> allElements)
        {
            Root = root;
            _allElements = allElements;
        }

        /// <summary>Every element of the page in document order, root first. A template subtree is absent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<HtmlElement> AllElements { get { return _allElements.AsReadOnly(); } }

        /// <summary>The root <c>html</c> element, synthesized when the source has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public HtmlElement Root { get; }

        /// <summary>Finds the first element in document order with the given id.</summary>
        /// <param name="id">The id to match, compared ordinal.</param>
        /// <returns>The element, or null when no element has that id.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is null or blank.</exception>
        public HtmlElement? GetElementById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An id lookup needs an id.", nameof(id));
            }

            for (int i = 0; i < _allElements.Count; i++)
            {
                string? elementId = _allElements[i].GetAttribute("id");
                if (elementId != null && string.Equals(elementId, id, StringComparison.Ordinal))
                {
                    return _allElements[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Parses HTML into a tree. Null input throws; any other input parses, because the parser is tolerant of invalid
        /// markup.
        /// </summary>
        /// <param name="html">The page HTML.</param>
        /// <returns>The parsed page.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="html"/> is null.</exception>
        public static HtmlDocument Parse(string html)
        {
            if (html == null)
            {
                throw new ArgumentNullException(nameof(html));
            }

            HtmlTokenizer tokenizer = new HtmlTokenizer(html);
            HtmlTreeBuilder builder = new HtmlTreeBuilder();
            return builder.Build(tokenizer);
        }
    }
}
