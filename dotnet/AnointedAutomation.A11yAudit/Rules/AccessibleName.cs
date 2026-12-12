// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>The accessible name of an element, and whether a page template may still fill it in.</summary>
    internal sealed class AccessibleNameResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="name">The name, trimmed and with its whitespace collapsed.</param>
        /// <param name="dynamic">True when the name may come from a template the parser cannot run.</param>
        internal AccessibleNameResult(string name, bool dynamic)
        {
            Name = name;
            this.dynamic = dynamic;
        }

        /// <summary>The name, or an empty string when the element has none.</summary>
        internal string Name { get; }

        /// <summary>True when the element or a label it names looks like a template, so a person must check it.</summary>
        internal bool dynamic { get; }
    }

    /// <summary>
    /// The static part of the accessible-name computation: the sources a parser can read without a browser, in the
    /// order the Accessible Name and Description Computation gives them. A name that only a script could produce is
    /// reported as dynamic, so the rules ask for a review instead of failing the page.
    /// </summary>
    internal static class AccessibleName
    {
        /// <summary>The tags that take their name from their own content, as ARIA in HTML maps them.</summary>
        private static readonly HashSet<string> NamedByContent = new HashSet<string>(StringComparer.Ordinal)
        {
            "a", "button", "h1", "h2", "h3", "h4", "h5", "h6", "summary", "option", "td", "th", "li", "caption",
            "legend", "label", "figcaption"
        };

        /// <summary>The roles that take their name from their own content.</summary>
        private static readonly HashSet<string> ContentRoles = new HashSet<string>(StringComparer.Ordinal)
        {
            "link", "button", "menuitem", "menuitemcheckbox", "menuitemradio", "tab", "heading", "option", "cell",
            "columnheader", "rowheader", "gridcell", "tooltip", "treeitem"
        };

        /// <summary>Computes the accessible name of an element from the documented static subset.</summary>
        /// <param name="document">The page, for <c>aria-labelledby</c> and wrapping label lookups.</param>
        /// <param name="element">The element to name.</param>
        /// <returns>The name and whether a template may still supply it.</returns>
        internal static AccessibleNameResult Compute(HtmlDocument document, HtmlElement element)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            bool dynamic = IsTemplate(element);
            string? labelledBy = element.GetAttribute("aria-labelledby");
            if (labelledBy != null && labelledBy.Trim().Length > 0)
            {
                string named = string.Empty;
                bool missing = false;
                string[] ids = labelledBy.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                List<string> parts = new List<string>(ids.Length);
                for (int i = 0; i < ids.Length; i++)
                {
                    HtmlElement? target = document.GetElementById(ids[i]);
                    if (target == null)
                    {
                        missing = true;
                        continue;
                    }
                    if (IsTemplate(target))
                    {
                        dynamic = true;
                    }
                    string text = target.TextContent();
                    if (text.Length > 0)
                    {
                        parts.Add(text);
                    }
                }

                named = string.Join(" ", parts);
                if (named.Length > 0)
                {
                    return new AccessibleNameResult(named, dynamic);
                }
                if (missing && HasScript(document))
                {
                    dynamic = true;
                }
            }

            string? ariaLabel = element.GetAttribute("aria-label");
            if (ariaLabel != null && ariaLabel.Trim().Length > 0)
            {
                return new AccessibleNameResult(ariaLabel.Trim(), dynamic);
            }

            string native = NativeName(document, element);
            if (native.Length > 0)
            {
                return new AccessibleNameResult(native, dynamic);
            }

            if (NamedByContent.Contains(element.TagName) || ContentRoles.Contains(RoleOf(element)))
            {
                string text = element.TextContent();
                if (text.Length > 0)
                {
                    return new AccessibleNameResult(text, dynamic);
                }
            }

            string? title = element.GetAttribute("title");
            if (title != null && title.Trim().Length > 0)
            {
                return new AccessibleNameResult(title.Trim(), dynamic);
            }

            return new AccessibleNameResult(string.Empty, dynamic);
        }

        /// <summary>The role an element names, lower-cased, or an empty string when it names none.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The first role token.</returns>
        internal static string RoleOf(HtmlElement element)
        {
            string? role = element.GetAttribute("role");
            if (role == null)
            {
                return string.Empty;
            }

            string trimmed = role.Trim();
            int space = trimmed.IndexOf(' ');
            if (space > 0)
            {
                trimmed = trimmed.Substring(0, space);
            }

            return trimmed.ToLowerInvariant();
        }

        /// <summary>Reads the name a native HTML attribute gives an element.</summary>
        /// <param name="document">The page, for label lookups.</param>
        /// <param name="element">The element to name.</param>
        /// <returns>The name, or an empty string.</returns>
        private static string NativeName(HtmlDocument document, HtmlElement element)
        {
            string tag = element.TagName;
            if (string.Equals(tag, "img", StringComparison.Ordinal)
                || string.Equals(tag, "area", StringComparison.Ordinal))
            {
                return AttributeText(element, "alt");
            }
            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                string? type = element.GetAttribute("type");
                string kind = type == null ? "text" : type.Trim().ToLowerInvariant();
                if (string.Equals(kind, "image", StringComparison.Ordinal))
                {
                    return AttributeText(element, "alt");
                }
                if (string.Equals(kind, "submit", StringComparison.Ordinal)
                    || string.Equals(kind, "reset", StringComparison.Ordinal)
                    || string.Equals(kind, "button", StringComparison.Ordinal))
                {
                    return AttributeText(element, "value");
                }
            }
            if (string.Equals(tag, "input", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "meter", StringComparison.Ordinal)
                || string.Equals(tag, "progress", StringComparison.Ordinal)
                || string.Equals(tag, "output", StringComparison.Ordinal))
            {
                return LabelName(document, element);
            }
            if (string.Equals(tag, "svg", StringComparison.Ordinal))
            {
                return ChildText(element, "title");
            }
            if (string.Equals(tag, "table", StringComparison.Ordinal))
            {
                return ChildText(element, "caption");
            }
            if (string.Equals(tag, "fieldset", StringComparison.Ordinal))
            {
                return ChildText(element, "legend");
            }

            return string.Empty;
        }

        /// <summary>Reads the text a <c>label</c> gives a form control: one whose <c>for</c> names its id, else the wrapping one.</summary>
        /// <param name="document">The page to read.</param>
        /// <param name="control">The control.</param>
        /// <returns>The label text, or an empty string.</returns>
        private static string LabelName(HtmlDocument document, HtmlElement control)
        {
            string? id = control.GetAttribute("id");
            if (id != null && id.Length > 0)
            {
                for (int i = 0; i < document.AllElements.Count; i++)
                {
                    HtmlElement element = document.AllElements[i];
                    if (!string.Equals(element.TagName, "label", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string? target = element.GetAttribute("for");
                    if (target != null && string.Equals(target.Trim(), id, StringComparison.Ordinal))
                    {
                        string text = element.TextContent();
                        if (text.Length > 0)
                        {
                            return text;
                        }
                    }
                }
            }

            HtmlElement? parent = control.Parent;
            while (parent != null)
            {
                if (string.Equals(parent.TagName, "label", StringComparison.Ordinal))
                {
                    string text = parent.TextContent();
                    if (text.Length > 0)
                    {
                        return text;
                    }
                }
                parent = parent.Parent;
            }

            return string.Empty;
        }

        /// <summary>Reads the text of the first child with the given tag name.</summary>
        /// <param name="element">The parent.</param>
        /// <param name="tagName">The lower-case child tag name.</param>
        /// <returns>The child's text, or an empty string.</returns>
        private static string ChildText(HtmlElement element, string tagName)
        {
            for (int i = 0; i < element.Children.Count; i++)
            {
                if (string.Equals(element.Children[i].TagName, tagName, StringComparison.Ordinal))
                {
                    return element.Children[i].TextContent();
                }
            }

            return string.Empty;
        }

        /// <summary>Reads an attribute trimmed, or an empty string when it is absent, blank or whitespace only.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="name">The attribute name.</param>
        /// <returns>The trimmed value, or an empty string.</returns>
        private static string AttributeText(HtmlElement element, string name)
        {
            string? value = element.GetAttribute(name);
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        /// <summary>Tells whether an element looks like a page template that a browser would fill in later.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when an attribute holds a template marker or a binding prefix.</returns>
        private static bool IsTemplate(HtmlElement element)
        {
            IReadOnlyList<KeyValuePair<string, string>> attributes = element.Attributes;
            for (int i = 0; i < attributes.Count; i++)
            {
                string name = attributes[i].Key;
                string value = attributes[i].Value;
                if (value.Contains("{{", StringComparison.Ordinal)
                    || value.Contains("${", StringComparison.Ordinal))
                {
                    return true;
                }
                if (name.StartsWith("v-", StringComparison.Ordinal)
                    || name.StartsWith("x-", StringComparison.Ordinal)
                    || name.StartsWith(":", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether the page loads a script, so a missing id may be filled in at run time.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>True when the page has a <c>script</c> element.</returns>
        private static bool HasScript(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "script", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
