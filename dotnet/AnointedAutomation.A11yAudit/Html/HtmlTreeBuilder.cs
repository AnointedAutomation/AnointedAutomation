// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit.Html
{
    /// <summary>
    /// Turns the tokens of <see cref="HtmlTokenizer"/> into the tree of <see cref="HtmlDocument"/>. It tolerates invalid
    /// HTML: an unmatched end tag is ignored, unclosed elements close at the end of the input, a paragraph closes at a
    /// block start, list and table cells close an open sibling of the same group, and a missing <c>html</c>, <c>head</c>
    /// or <c>body</c> is synthesized. A template subtree is dropped whole.
    /// </summary>
    internal sealed class HtmlTreeBuilder
    {
        /// <summary>The elements that never take children.</summary>
        private static readonly HashSet<string> VoidTags = new HashSet<string>(StringComparer.Ordinal)
        {
            "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr"
        };

        /// <summary>The start tags that close an open paragraph.</summary>
        private static readonly HashSet<string> BlockTags = new HashSet<string>(StringComparer.Ordinal)
        {
            "address", "article", "aside", "blockquote", "div", "dl", "fieldset", "footer", "form", "h1", "h2", "h3",
            "h4", "h5", "h6", "header", "hr", "main", "nav", "ol", "p", "pre", "section", "table", "ul"
        };

        /// <summary>The elements that close an open sibling of their own group when a start tag repeats the group.</summary>
        private static readonly Dictionary<string, string> SiblingGroups = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "li", "li" },
            { "option", "option" },
            { "tr", "tr" },
            { "td", "cell" },
            { "th", "cell" },
            { "dt", "term" },
            { "dd", "term" }
        };

        /// <summary>The head-only elements a synthesized head adopts from the top level.</summary>
        private static readonly HashSet<string> HeadTags = new HashSet<string>(StringComparer.Ordinal)
        {
            "base", "link", "meta", "style", "title"
        };

        private readonly List<HtmlElement> _allElements = new List<HtmlElement>();
        private readonly List<HtmlElement> _openElements = new List<HtmlElement>();
        private HtmlElement _root;
        private bool _rootFromSource;
        private int _templateDepth;

        /// <summary>Creates a builder with a synthesized root that the source's own <c>&lt;html&gt;</c> may replace.</summary>
        internal HtmlTreeBuilder()
        {
            _root = new HtmlElement("html", null, 1, 1, 0, string.Empty);
        }

        /// <summary>Reads every token and returns the finished document.</summary>
        /// <param name="tokenizer">The tokenizer over the same source.</param>
        /// <returns>The parsed page.</returns>
        internal HtmlDocument Build(HtmlTokenizer tokenizer)
        {
            _allElements.Add(_root);
            _openElements.Add(_root);

            while (true)
            {
                HtmlToken token = tokenizer.Next();
                if (token.Kind == HtmlTokenKind.EndOfFile)
                {
                    break;
                }

                Handle(token);
            }

            SynthesizeMissingElements();
            return new HtmlDocument(_root, _allElements);
        }

        /// <summary>Applies one token to the open elements and the tree.</summary>
        /// <param name="token">The token.</param>
        private void Handle(HtmlToken token)
        {
            if (token.Kind == HtmlTokenKind.Text)
            {
                if (_templateDepth == 0)
                {
                    Current().AppendText(token.Text);
                }
                return;
            }

            if (_templateDepth > 0)
            {
                if (token.Kind == HtmlTokenKind.StartTag && string.Equals(token.Name, "template", StringComparison.Ordinal))
                {
                    _templateDepth++;
                }
                else if (token.Kind == HtmlTokenKind.EndTag && string.Equals(token.Name, "template", StringComparison.Ordinal))
                {
                    _templateDepth--;
                }
                return;
            }

            if (token.Kind == HtmlTokenKind.EndTag)
            {
                CloseElement(token.Name);
                return;
            }

            OpenElement(token);
        }

        /// <summary>Opens one element from a start tag.</summary>
        /// <param name="token">The start tag token.</param>
        private void OpenElement(HtmlToken token)
        {
            if (HandleElementOpen(token))
            {
                return;
            }

            bool foreign = IsForeign(token);
            HtmlElement parent = Current();
            HtmlElement element = new HtmlElement(
                token.Name,
                parent,
                token.Line,
                token.Column,
                token.SourceIndex,
                token.StartTagSource);
            AddAttributes(element, token, foreign);

            parent.AddChild(element);
            _allElements.Add(element);

            if (!VoidTags.Contains(token.Name) && !token.SelfClosing)
            {
                _openElements.Add(element);
            }
        }

        /// <summary>Applies the special handling of template, html and closing-context start tags.</summary>
        /// <param name="token">The start tag token.</param>
        /// <returns>True when the token was fully handled and no element is created.</returns>
        private bool HandleElementOpen(HtmlToken token)
        {
            if (string.Equals(token.Name, "template", StringComparison.Ordinal))
            {
                _templateDepth = 1;
                return true;
            }

            if (string.Equals(token.Name, "html", StringComparison.Ordinal))
            {
                if (!_rootFromSource)
                {
                    AdoptRoot(token);
                }
                return true;
            }

            if (string.Equals(token.Name, "body", StringComparison.Ordinal))
            {
                CloseOpenElement("head");
            }

            if (BlockTags.Contains(token.Name))
            {
                CloseOpenParagraph();
            }

            string? group;
            if (SiblingGroups.TryGetValue(token.Name, out group))
            {
                CloseOpenSibling(group);
            }

            return false;
        }

        /// <summary>Tells whether a start tag creates or sits inside an SVG or MathML element.</summary>
        /// <param name="token">The start tag token.</param>
        /// <returns>True when the tag names svg or math, or an svg or math element is open.</returns>
        private bool IsForeign(HtmlToken token)
        {
            return string.Equals(token.Name, "svg", StringComparison.Ordinal)
                || string.Equals(token.Name, "math", StringComparison.Ordinal)
                || InsideForeignElement();
        }

        /// <summary>Adds the attributes of a start tag to an element, lower-casing names outside foreign content.</summary>
        /// <param name="element">The element that receives the attributes.</param>
        /// <param name="token">The start tag token.</param>
        /// <param name="foreign">True to keep attribute name case.</param>
        private static void AddAttributes(HtmlElement element, HtmlToken token, bool foreign)
        {
            for (int i = 0; i < token.Attributes.Count; i++)
            {
                string name = token.Attributes[i].Key;
                if (!foreign)
                {
                    name = name.ToLowerInvariant();
                }
                element.AddAttribute(name, token.Attributes[i].Value);
            }
        }

        /// <summary>Closes the nearest open element with a tag, and every element opened after it; an unmatched end tag is ignored.</summary>
        /// <param name="tagName">The lower-case end tag name.</param>
        private void CloseElement(string tagName)
        {
            if (string.Equals(tagName, "html", StringComparison.Ordinal))
            {
                return;
            }

            for (int i = _openElements.Count - 1; i >= 1; i--)
            {
                if (string.Equals(_openElements[i].TagName, tagName, StringComparison.Ordinal))
                {
                    PopThrough(i);
                    return;
                }
            }
        }

        /// <summary>Closes the nearest open element with a tag, when one is open.</summary>
        /// <param name="tagName">The lower-case tag name.</param>
        private void CloseOpenElement(string tagName)
        {
            for (int i = _openElements.Count - 1; i >= 1; i--)
            {
                if (string.Equals(_openElements[i].TagName, tagName, StringComparison.Ordinal))
                {
                    PopThrough(i);
                    return;
                }
            }
        }

        /// <summary>Closes an open paragraph when a block start tag follows it, as browsers do.</summary>
        private void CloseOpenParagraph()
        {
            for (int i = _openElements.Count - 1; i >= 1; i--)
            {
                string tag = _openElements[i].TagName;
                if (string.Equals(tag, "p", StringComparison.Ordinal))
                {
                    PopThrough(i);
                    return;
                }
                if (BlockTags.Contains(tag))
                {
                    return;
                }
            }
        }

        /// <summary>Closes the nearest open element of one sibling group, and everything opened after it.</summary>
        /// <param name="group">The sibling group, for example <c>cell</c>.</param>
        private void CloseOpenSibling(string group)
        {
            for (int i = _openElements.Count - 1; i >= 1; i--)
            {
                string tag = _openElements[i].TagName;
                string? openGroup;
                if (SiblingGroups.TryGetValue(tag, out openGroup) && string.Equals(openGroup, group, StringComparison.Ordinal))
                {
                    PopThrough(i);
                    return;
                }
                if (BlockTags.Contains(tag))
                {
                    return;
                }
            }
        }

        /// <summary>Populates the root <c>html</c> element from the source's own start tag.</summary>
        /// <param name="token">The html start tag.</param>
        private void AdoptRoot(HtmlToken token)
        {
            // A doctype and the whitespace around it put only text before <html>, so they do not stop the adoption; real
            // content does, because replacing the root would lose it.
            if (_allElements.Count > 1 || _root.OwnText.Trim().Length > 0)
            {
                _rootFromSource = true;
                return;
            }

            string leadingText = _root.OwnText;
            _root = new HtmlElement("html", null, token.Line, token.Column, token.SourceIndex, token.StartTagSource);
            _root.AppendText(leadingText);
            for (int i = 0; i < token.Attributes.Count; i++)
            {
                _root.AddAttribute(token.Attributes[i].Key.ToLowerInvariant(), token.Attributes[i].Value);
            }

            _allElements.Clear();
            _allElements.Add(_root);
            _openElements.Clear();
            _openElements.Add(_root);
            _rootFromSource = true;
        }

        /// <summary>
        /// Adds a head or body element when the source has none, so every rule can count on <c>html &gt; head</c> and
        /// <c>html &gt; body</c>; head-only elements at the top level move into the head, the rest into the body.
        /// </summary>
        private void SynthesizeMissingElements()
        {
            HtmlElement? head = FindDirectChild(_root, "head");
            if (head == null)
            {
                head = new HtmlElement("head", _root, 1, 1, 0, string.Empty);
                _root.AddChild(head);
                _allElements.Insert(1, head);
                AdoptTopLevelChildren(head, true);
            }

            HtmlElement? body = FindDirectChild(_root, "body");
            if (body == null)
            {
                body = new HtmlElement("body", _root, 1, 1, 0, string.Empty);
                _root.AddChild(body);
                int at = _allElements.IndexOf(head) + 1;
                _allElements.Insert(at, body);
                AdoptTopLevelChildren(body, false);
            }
        }

        /// <summary>Moves the top-level elements of the root into a synthesized head or body.</summary>
        /// <param name="target">The synthesized element.</param>
        /// <param name="headOnly">True to move only head-only elements; false to move every element but the head.</param>
        private void AdoptTopLevelChildren(HtmlElement target, bool headOnly)
        {
            // One pass over the children: removing one at a time is quadratic on a page with many top-level elements.
            List<HtmlElement> children = new List<HtmlElement>(_root.Children);
            List<HtmlElement> moved = new List<HtmlElement>();
            for (int i = 0; i < children.Count; i++)
            {
                HtmlElement child = children[i];
                bool isHead = HeadTags.Contains(child.TagName);
                if (ReferenceEquals(child, target)
                    || string.Equals(child.TagName, "head", StringComparison.Ordinal)
                    || (headOnly ? !isHead : isHead))
                {
                    continue;
                }

                moved.Add(child);
            }

            for (int i = 0; i < moved.Count; i++)
            {
                _root.RemoveChild(moved[i]);
                moved[i].Parent = target;
                target.AddChild(moved[i]);
            }
        }

        /// <summary>Finds a direct child of an element by tag.</summary>
        /// <param name="parent">The parent element.</param>
        /// <param name="tagName">The lower-case tag name.</param>
        /// <returns>The child, or null when there is none.</returns>
        private static HtmlElement? FindDirectChild(HtmlElement parent, string tagName)
        {
            for (int i = 0; i < parent.Children.Count; i++)
            {
                if (string.Equals(parent.Children[i].TagName, tagName, StringComparison.Ordinal))
                {
                    return parent.Children[i];
                }
            }

            return null;
        }

        /// <summary>Tells whether the open elements include an <c>svg</c> or <c>math</c> element.</summary>
        /// <returns>True inside a foreign element.</returns>
        private bool InsideForeignElement()
        {
            for (int i = 0; i < _openElements.Count; i++)
            {
                string tag = _openElements[i].TagName;
                if (string.Equals(tag, "svg", StringComparison.Ordinal) || string.Equals(tag, "math", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Removes the elements from an index to the top of the open list.</summary>
        /// <param name="index">The index of the element to keep open no longer.</param>
        private void PopThrough(int index)
        {
            _openElements.RemoveRange(index, _openElements.Count - index);
        }

        /// <summary>The element new content goes into.</summary>
        /// <returns>The innermost open element.</returns>
        private HtmlElement Current()
        {
            return _openElements[_openElements.Count - 1];
        }
    }
}
