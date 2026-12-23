// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace AnointedAutomation.A11yAudit.Html
{
    /// <summary>
    /// One element of a parsed page: its tag, attributes, children and decoded text, plus where its start tag sits in the
    /// source. A rule reads this tree; it never changes it. Children of a <c>&lt;template&gt;</c> element never appear,
    /// because the whole template subtree is dropped at parse time.
    /// </summary>
    public sealed class HtmlElement
    {
        private readonly List<KeyValuePair<string, string>> _attributes = new List<KeyValuePair<string, string>>();
        private readonly ReadOnlyCollection<KeyValuePair<string, string>> _attributesView;
        private readonly List<HtmlElement> _children = new List<HtmlElement>();
        private readonly ReadOnlyCollection<HtmlElement> _childrenView;
        private readonly StringBuilder _ownText = new StringBuilder();

        /// <summary>Creates an element; only the parser calls this.</summary>
        /// <param name="tagName">The lower-case tag name.</param>
        /// <param name="parent">The parent element, or null for the document root.</param>
        /// <param name="line">The 1-based line of the start tag.</param>
        /// <param name="column">The 1-based column of the start tag.</param>
        /// <param name="sourceIndex">The 0-based index of the start tag's <c>&lt;</c> in the source.</param>
        /// <param name="startTagSource">The raw source of the start tag, or an empty string for a synthesized element.</param>
        internal HtmlElement(
            string tagName,
            HtmlElement? parent,
            int line,
            int column,
            int sourceIndex,
            string startTagSource)
        {
            TagName = tagName;
            Parent = parent;
            this.line = line;
            this.column = column;
            this.sourceIndex = sourceIndex;
            StartTagSource = startTagSource;
            _childrenView = _children.AsReadOnly();
            _attributesView = _attributes.AsReadOnly();
        }

        /// <summary>
        /// The attributes in source order. Names are lower case, except inside <c>&lt;svg&gt;</c> and
        /// <c>&lt;math&gt;</c> where the source case is kept (<c>viewBox</c>); a repeated name keeps its first value.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<KeyValuePair<string, string>> Attributes { get { return _attributesView; } }

        /// <summary>The child elements in document order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<HtmlElement> Children { get { return _childrenView; } }

        /// <summary>The 1-based column of the start tag's <c>&lt;</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public int column { get; }

        /// <summary>The 1-based line of the start tag's <c>&lt;</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int line { get; }

        /// <summary>The decoded text directly inside this element, before whitespace collapsing.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string OwnText { get { return _ownText.ToString(); } }

        /// <summary>The parent element, or null for the document root.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public HtmlElement? Parent { get; internal set; }

        /// <summary>
        /// The selector path of the element: the tag of every ancestor from <c>html</c> down, then this element, each
        /// with its <c>#id</c> when it has one and its 1-based <c>:nth-of-type(n)</c> among same-tag siblings, joined by
        /// <c> &gt; </c>. It is stable and needs no browser.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public string Path
        {
            get
            {
                List<string> segments = new List<string>();
                HtmlElement? element = this;
                while (element != null)
                {
                    segments.Add(element.Segment());
                    element = element.Parent;
                }

                segments.Reverse();
                return string.Join(" > ", segments);
            }
        }

        /// <summary>The 0-based index of the start tag's <c>&lt;</c> in the source, or 0 for a synthesized element.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int sourceIndex { get; }

        /// <summary>The raw source of the start tag, or an empty string for a synthesized element.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string StartTagSource { get; }

        /// <summary>The lower-case tag name, for example <c>img</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string TagName { get; }

        /// <summary>Reads one attribute value.</summary>
        /// <param name="name">The attribute name, compared ignoring case.</param>
        /// <returns>The decoded value, or null when the element has no such attribute.</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or blank.</exception>
        public string? GetAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An attribute lookup needs a name.", nameof(name));
            }

            for (int i = 0; i < _attributes.Count; i++)
            {
                if (string.Equals(_attributes[i].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return _attributes[i].Value;
                }
            }

            return null;
        }

        /// <summary>Tells whether the element has an attribute, whatever its value.</summary>
        /// <param name="name">The attribute name, compared ignoring case.</param>
        /// <returns>True when the attribute is present.</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or blank.</exception>
        public bool HasAttribute(string name)
        {
            string? value = GetAttribute(name);
            return value != null;
        }

        /// <summary>
        /// The decoded text of the whole subtree, whitespace runs collapsed to one space and the ends trimmed, so a
        /// label reads as one line whatever the source formatting.
        /// </summary>
        /// <returns>The readable text.</returns>
        public string TextContent()
        {
            StringBuilder text = new StringBuilder();
            bool pendingSpace = false;
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(this);
            while (stack.Count > 0)
            {
                HtmlElement element = stack.Pop();
                if (element._ownText.Length > 0)
                {
                    AppendCollapsed(text, element._ownText.ToString(), ref pendingSpace);
                }

                for (int i = element._children.Count - 1; i >= 0; i--)
                {
                    stack.Push(element._children[i]);
                }
            }

            return text.ToString();
        }

        /// <summary>Adds one attribute when the element does not already have that name.</summary>
        /// <param name="name">The attribute name, already in its stored case.</param>
        /// <param name="value">The decoded value.</param>
        internal void AddAttribute(string name, string value)
        {
            for (int i = 0; i < _attributes.Count; i++)
            {
                if (string.Equals(_attributes[i].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            _attributes.Add(new KeyValuePair<string, string>(name, value));
        }

        /// <summary>Appends one element to the children list; only the parser calls this.</summary>
        /// <param name="child">The child element.</param>
        internal void AddChild(HtmlElement child)
        {
            _children.Add(child);
        }

        /// <summary>Appends decoded text directly inside this element; only the parser calls this.</summary>
        /// <param name="text">The decoded text.</param>
        internal void AppendText(string text)
        {
            _ownText.Append(text);
        }

        /// <summary>Removes one child; used when a synthesized element adopts the top-level content.</summary>
        /// <param name="child">The child to remove.</param>
        internal void RemoveChild(HtmlElement child)
        {
            _children.Remove(child);
        }

        /// <summary>Removes several children in one pass; used when a synthesized element adopts the top-level content.</summary>
        /// <param name="children">The children to remove.</param>
        internal void RemoveChildren(IReadOnlyList<HtmlElement> children)
        {
            if (children.Count == 0)
            {
                return;
            }

            HashSet<HtmlElement> set = new HashSet<HtmlElement>(children);
            _children.RemoveAll(child => set.Contains(child));
        }

        /// <summary>Appends text with every whitespace run turned into one space and no leading space.</summary>
        /// <param name="text">The builder so far.</param>
        /// <param name="value">The text to append.</param>
        /// <param name="pendingSpace">Whether a space is waiting for the next non-space character.</param>
        private static void AppendCollapsed(StringBuilder text, string value, ref bool pendingSpace)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\f')
                {
                    if (text.Length > 0)
                    {
                        pendingSpace = true;
                    }
                    continue;
                }

                if (pendingSpace)
                {
                    text.Append(' ');
                    pendingSpace = false;
                }
                text.Append(c);
            }
        }

        /// <summary>Counts same-tag siblings up to and including this element, 1-based.</summary>
        /// <returns>The sibling index, 1-based.</returns>
        private int NthOfType()
        {
            HtmlElement? parent = Parent;
            if (parent == null)
            {
                return 1;
            }

            int index = 0;
            for (int i = 0; i < parent._children.Count; i++)
            {
                HtmlElement child = parent._children[i];
                if (string.Equals(child.TagName, TagName, StringComparison.Ordinal))
                {
                    index++;
                }
                if (ReferenceEquals(child, this))
                {
                    return index;
                }
            }

            return index;
        }

        /// <summary>Renders this element as one selector path segment.</summary>
        /// <returns>For example <c>img#logo:nth-of-type(2)</c>.</returns>
        private string Segment()
        {
            StringBuilder segment = new StringBuilder(TagName.Length + 16);
            segment.Append(TagName);
            string? id = GetAttribute("id");
            if (id != null)
            {
                segment.Append('#');
                segment.Append(id);
            }

            segment.Append(":nth-of-type(");
            segment.Append(NthOfType().ToString(System.Globalization.CultureInfo.InvariantCulture));
            segment.Append(')');
            return segment.ToString();
        }
    }
}
