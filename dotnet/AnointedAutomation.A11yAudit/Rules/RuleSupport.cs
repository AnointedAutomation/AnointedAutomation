// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>
    /// The shared reads the native rules use: hidden and ignored elements, accessible names, labels for a form
    /// control, the first heading level and the skip link. Keeping them here means two rules cannot disagree about
    /// what "hidden" or "has a name" means.
    /// </summary>
    internal static class RuleSupport
    {
        /// <summary>The form control types a label is expected for; a hidden, button, submit, reset or image input names itself.</summary>
        private static readonly HashSet<string> LabelledInputTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "text", "search", "email", "url", "tel", "password", "number", "date", "datetime-local", "month",
            "week", "time", "color", "range", "file"
        };

        /// <summary>Tells whether an element is hidden from everyone, so no rule should report it.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when the element or an ancestor is hidden.</returns>
        internal static bool IsHidden(HtmlElement element)
        {
            HtmlElement? current = element;
            while (current != null)
            {
                if (current.HasAttribute("hidden"))
                {
                    return true;
                }

                string? ariaHidden = current.GetAttribute("aria-hidden");
                if (ariaHidden != null && string.Equals(ariaHidden.Trim(), "true", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                string? style = current.GetAttribute("style");
                if (style != null && IsDisplayNone(style))
                {
                    return true;
                }

                current = current.Parent;
            }

            return false;
        }

        /// <summary>
        /// The accessible name of an element from <c>aria-labelledby</c>, <c>aria-label</c>, its own text, a nested
        /// <c>img</c> alt or its <c>title</c>, in that order.
        /// </summary>
        /// <param name="document">The page, for <c>aria-labelledby</c> lookups.</param>
        /// <param name="element">The element to name.</param>
        /// <returns>The name, or an empty string when it has none.</returns>
        internal static string AccessibleName(HtmlDocument document, HtmlElement element)
        {
            string labelledBy = LabelText(document, element.GetAttribute("aria-labelledby"));
            if (labelledBy.Length > 0)
            {
                return labelledBy;
            }

            string? ariaLabel = element.GetAttribute("aria-label");
            if (ariaLabel != null && ariaLabel.Trim().Length > 0)
            {
                return ariaLabel.Trim();
            }

            string text = element.TextContent();
            if (text.Length > 0)
            {
                return text;
            }

            for (int i = 0; i < element.Children.Count; i++)
            {
                HtmlElement child = element.Children[i];
                if (string.Equals(child.TagName, "img", StringComparison.Ordinal))
                {
                    string? alt = child.GetAttribute("alt");
                    if (alt != null && alt.Trim().Length > 0)
                    {
                        return alt.Trim();
                    }
                }
            }

            string? title = element.GetAttribute("title");
            return title == null ? string.Empty : title.Trim();
        }

        /// <summary>
        /// Tells whether a form control has a label: a <c>label</c> whose <c>for</c> names its id, a wrapping
        /// <c>label</c>, <c>aria-label</c>, <c>aria-labelledby</c> or a <c>title</c>.
        /// </summary>
        /// <param name="document">The page, for label lookups.</param>
        /// <param name="control">The <c>input</c>, <c>select</c> or <c>textarea</c>.</param>
        /// <returns>True when the control has a label.</returns>
        internal static bool HasLabel(HtmlDocument document, HtmlElement control)
        {
            string? ariaLabel = control.GetAttribute("aria-label");
            if (ariaLabel != null && ariaLabel.Trim().Length > 0)
            {
                return true;
            }

            if (LabelText(document, control.GetAttribute("aria-labelledby")).Length > 0)
            {
                return true;
            }

            string? title = control.GetAttribute("title");
            if (title != null && title.Trim().Length > 0)
            {
                return true;
            }

            HtmlElement? parent = control.Parent;
            while (parent != null)
            {
                if (string.Equals(parent.TagName, "label", StringComparison.Ordinal))
                {
                    return true;
                }
                parent = parent.Parent;
            }

            string? id = control.GetAttribute("id");
            if (id == null || id.Length == 0)
            {
                return false;
            }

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
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether a form control needs a label: it is an input of a text-like type, a select or a textarea.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when a label is expected.</returns>
        internal static bool NeedsLabel(HtmlElement element)
        {
            if (string.Equals(element.TagName, "select", StringComparison.Ordinal)
                || string.Equals(element.TagName, "textarea", StringComparison.Ordinal))
            {
                return true;
            }

            if (!string.Equals(element.TagName, "input", StringComparison.Ordinal))
            {
                return false;
            }

            string? type = element.GetAttribute("type");
            if (type == null)
            {
                return true;
            }

            return LabelledInputTypes.Contains(type.Trim().ToLowerInvariant());
        }

        /// <summary>The heading level of an <c>h1</c> to <c>h6</c> element.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>1 to 6, or 0 when the element is not a heading.</returns>
        internal static int HeadingLevel(HtmlElement element)
        {
            if (element.TagName.Length != 2 || element.TagName[0] != 'h')
            {
                return 0;
            }

            char level = element.TagName[1];
            return level >= '1' && level <= '6' ? level - '0' : 0;
        }

        /// <summary>The landmark a role names, for the elements HTML gives a landmark role.</summary>
        private static readonly Dictionary<string, string> RoleLandmarks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "banner", "banner" },
            { "complementary", "complementary" },
            { "contentinfo", "contentinfo" },
            { "form", "form" },
            { "main", "main" },
            { "navigation", "navigation" },
            { "region", "region" },
            { "search", "search" }
        };

        /// <summary>
        /// The landmark role of an element: an explicit ARIA landmark role, or the one its tag carries. A <c>form</c>
        /// and a <c>section</c> are landmarks only when a name makes them one, as the ARIA mapping says.
        /// </summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The role name, or an empty string when the element is not a landmark.</returns>
        internal static string LandmarkRole(HtmlElement element)
        {
            string? role = element.GetAttribute("role");
            if (role != null)
            {
                string trimmed = role.Trim();
                string? mapped;
                if (RoleLandmarks.TryGetValue(trimmed, out mapped))
                {
                    return mapped;
                }

                if (trimmed.Length > 0)
                {
                    return string.Empty;
                }
            }

            string tag = element.TagName;
            if (string.Equals(tag, "main", StringComparison.Ordinal))
            {
                return "main";
            }
            if (string.Equals(tag, "nav", StringComparison.Ordinal))
            {
                return "navigation";
            }
            if (string.Equals(tag, "header", StringComparison.Ordinal))
            {
                return "banner";
            }
            if (string.Equals(tag, "footer", StringComparison.Ordinal))
            {
                return "contentinfo";
            }
            if (string.Equals(tag, "aside", StringComparison.Ordinal))
            {
                return "complementary";
            }
            if (string.Equals(tag, "form", StringComparison.Ordinal) || string.Equals(tag, "section", StringComparison.Ordinal))
            {
                return HasName(element) ? (string.Equals(tag, "form", StringComparison.Ordinal) ? "form" : "region") : string.Empty;
            }

            return string.Empty;
        }

        /// <summary>Tells whether an element carries a name a screen reader announces, from a label or a title.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when an aria-label, an aria-labelledby or a title is present and not blank.</returns>
        internal static bool HasName(HtmlElement element)
        {
            string? labelledBy = element.GetAttribute("aria-labelledby");
            if (labelledBy != null && labelledBy.Trim().Length > 0)
            {
                return true;
            }

            string? ariaLabel = element.GetAttribute("aria-label");
            if (ariaLabel != null && ariaLabel.Trim().Length > 0)
            {
                return true;
            }

            string? title = element.GetAttribute("title");
            return title != null && title.Trim().Length > 0;
        }

        /// <summary>Tells whether an element can take the keyboard focus.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link, a button, a form control and an element with a tabindex.</returns>
        internal static bool IsFocusable(HtmlElement element)
        {
            if (element.HasAttribute("tabindex"))
            {
                return true;
            }

            string tag = element.TagName;
            if (string.Equals(tag, "a", StringComparison.Ordinal) || string.Equals(tag, "area", StringComparison.Ordinal))
            {
                return element.HasAttribute("href");
            }

            return string.Equals(tag, "button", StringComparison.Ordinal)
                || string.Equals(tag, "input", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "summary", StringComparison.Ordinal);
        }

        /// <summary>Tells whether an element carries an id or a name with the given value.</summary>
        /// <param name="document">The page to read.</param>
        /// <param name="value">The id or name to look for, compared ordinal.</param>
        /// <returns>True when an element has that id or that name.</returns>
        internal static bool HasIdOrName(HtmlDocument document, string value)
        {
            if (value.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? id = element.GetAttribute("id");
                if (id != null && string.Equals(id, value, StringComparison.Ordinal))
                {
                    return true;
                }

                string? name = element.GetAttribute("name");
                if (name != null && string.Equals(name, value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The element a page-level finding reports: the body, or the root of a page without one.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>The body element when the page has one.</returns>
        internal static HtmlElement BodyOrRoot(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "body", StringComparison.Ordinal))
                {
                    return document.AllElements[i];
                }
            }

            return document.Root;
        }

        /// <summary>Builds a failed finding on one element.</summary>
        /// <param name="rule">The rule that failed.</param>
        /// <param name="document">The page, for element-level lookups.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="element">The element that failed. Its path and position are reported.</param>
        /// <param name="message">The plain-language message, with the fix.</param>
        /// <returns>The finding.</returns>
        internal static A11yFinding Failed(A11yRule rule, HtmlDocument document, PageContext context, HtmlElement element, string message)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return Build(rule, context, element, message, A11yStatus.Failed);
        }

        /// <summary>Builds a needs-review finding on one element, for a check only a person or a browser can finish.</summary>
        /// <param name="rule">The rule that cannot decide.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="element">The element a person should look at.</param>
        /// <param name="message">The plain-language message that says what to check.</param>
        /// <returns>The finding.</returns>
        internal static A11yFinding Review(A11yRule rule, PageContext context, HtmlElement element, string message)
        {
            return Build(rule, context, element, message, A11yStatus.NeedsReview);
        }

        /// <summary>Builds a finding with the element's path, snippet and 1-based position.</summary>
        /// <param name="rule">The rule.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="element">The element the finding is about.</param>
        /// <param name="message">The plain-language message.</param>
        /// <param name="status">Failed or needs review.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Build(A11yRule rule, PageContext context, HtmlElement element, string message, A11yStatus status)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            string snippet = element.StartTagSource.Length > 0 ? element.StartTagSource : "<" + element.TagName + ">";
            return new A11yFinding(
                rule.Id,
                status,
                rule.impact,
                context.PageUrl,
                element.Path,
                snippet,
                message,
                element.line,
                element.column,
                A11ySource.Native);
        }

        /// <summary>Reads the text of the elements an <c>aria-labelledby</c> attribute names.</summary>
        /// <param name="document">The page to read.</param>
        /// <param name="labelledBy">The space-separated ids, or null.</param>
        /// <returns>The joined text, or an empty string.</returns>
        private static string LabelText(HtmlDocument document, string? labelledBy)
        {
            if (labelledBy == null || labelledBy.Trim().Length == 0)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();
            string[] ids = labelledBy.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < ids.Length; i++)
            {
                HtmlElement? target = document.GetElementById(ids[i]);
                if (target == null)
                {
                    continue;
                }

                string text = target.TextContent();
                if (text.Length > 0)
                {
                    parts.Add(text);
                }
            }

            return string.Join(" ", parts);
        }

        /// <summary>Tells whether an inline style hides the element.</summary>
        /// <param name="style">The <c>style</c> attribute value.</param>
        /// <returns>True when it sets <c>display: none</c> or <c>visibility: hidden</c>.</returns>
        private static bool IsDisplayNone(string style)
        {
            string normalized = style.Replace(" ", string.Empty).ToLowerInvariant();
            return normalized.Contains("display:none", StringComparison.Ordinal)
                || normalized.Contains("visibility:hidden", StringComparison.Ordinal);
        }
    }
}
