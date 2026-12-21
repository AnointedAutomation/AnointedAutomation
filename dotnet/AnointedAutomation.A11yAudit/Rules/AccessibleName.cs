// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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

        /// <summary>True when the element or a label it names looks like a template, so a person must check it.</summary>
        internal bool dynamic { get; }

        /// <summary>The name, or an empty string when the element has none.</summary>
        internal string Name { get; }
    }

    /// <summary>
    /// The one accessible-name computation of the package: the static part of the Accessible Name and Description
    /// Calculation, in the order the algorithm gives the sources. A name that only a script could produce is reported
    /// as dynamic, so a rule asks for a review instead of failing the page. Every rule names an element through this
    /// class, so two rules cannot disagree about the name of the same element.
    /// </summary>
    internal static class AccessibleName
    {
        /// <summary>
        /// One lookup table per document: its ids and the labels that name a control. The tables are built once, so a
        /// form with a thousand fields costs one pass over the page, not one pass per field.
        /// </summary>
        private static readonly ConditionalWeakTable<HtmlDocument, DocumentIndex> Indexes =
            new ConditionalWeakTable<HtmlDocument, DocumentIndex>();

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

            DocumentIndex index = IndexOf(document);
            bool dynamic = IsTemplate(element);

            string? nameFromLabelledBy = TryGetNameFromLabelledBy(index, element, ref dynamic);
            if (nameFromLabelledBy != null)
            {
                return new AccessibleNameResult(nameFromLabelledBy, dynamic);
            }

            string? nameFromAriaLabel = TryGetNameFromAriaLabel(element);
            if (nameFromAriaLabel != null)
            {
                return new AccessibleNameResult(nameFromAriaLabel, dynamic);
            }

            string native = NativeName(index, element);
            if (native.Length > 0)
            {
                return new AccessibleNameResult(native, dynamic);
            }

            if (!IsFormControl(element))
            {
                string text = element.TextContent();
                if (text.Length > 0)
                {
                    return new AccessibleNameResult(text, dynamic);
                }
            }

            string imageAlt = ChildImageAlt(element);
            if (imageAlt.Length > 0)
            {
                return new AccessibleNameResult(imageAlt, dynamic);
            }

            string? nameFromTitle = TryGetNameFromTitle(element);
            if (nameFromTitle != null)
            {
                return new AccessibleNameResult(nameFromTitle, dynamic);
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

        /// <summary>Builds the id, label and script lookup of a document in one pass.</summary>
        /// <param name="document">The page to index.</param>
        /// <returns>The document index.</returns>
        private static DocumentIndex BuildIndex(HtmlDocument document)
        {
            DocumentIndex index = new DocumentIndex();
            IReadOnlyList<HtmlElement> elements = document.AllElements;
            for (int i = 0; i < elements.Count; i++)
            {
                HtmlElement element = elements[i];
                ProcessScriptElement(element, index);
                ProcessIdAttribute(element, index);
                ProcessLabelElement(element, index);
            }

            return index;
        }

        /// <summary>Reads the alt text of a nested image, so an image link is named by its alt.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The alt text of the first nested image, or an empty string.</returns>
        private static string ChildImageAlt(HtmlElement element)
        {
            for (int i = 0; i < element.Children.Count; i++)
            {
                HtmlElement child = element.Children[i];
                if (string.Equals(child.TagName, "img", StringComparison.Ordinal))
                {
                    string alt = AttributeText(child, "alt");
                    if (alt.Length > 0)
                    {
                        return alt;
                    }
                }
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

        /// <summary>Returns the lookup table of a document, building it on first use.</summary>
        /// <param name="document">The page to index.</param>
        /// <returns>The document index.</returns>
        private static DocumentIndex IndexOf(HtmlDocument document)
        {
            return Indexes.GetValue(document, BuildIndex);
        }

        /// <summary>Reads the name an input takes from its type, or null when it gets its name from a label.</summary>
        /// <param name="element">The input element.</param>
        /// <returns>The alt text for an image input, the value for a button-like input, or null for any other type.</returns>
        private static string? InputName(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            string kind = type == null ? "text" : type.Trim().ToLowerInvariant();

            if (string.Equals(kind, "image", StringComparison.Ordinal))
            {
                return AttributeText(element, "alt");
            }
            if (IsButtonLikeInput(kind))
            {
                return AttributeText(element, "value");
            }

            return null;
        }

        /// <summary>Tells whether an input type is button-like and uses the value attribute for its name.</summary>
        /// <param name="kind">The lower-case input type.</param>
        /// <returns>True for submit, reset and button inputs.</returns>
        private static bool IsButtonLikeInput(string kind)
        {
            return string.Equals(kind, "submit", StringComparison.Ordinal)
                || string.Equals(kind, "reset", StringComparison.Ordinal)
                || string.Equals(kind, "button", StringComparison.Ordinal);
        }

        /// <summary>Tells whether an element is a form control, whose own content is not its name.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input, a select, a textarea, a meter, a progress and an output.</returns>
        private static bool IsFormControl(HtmlElement element)
        {
            return IsFormControl(element.TagName);
        }

        /// <summary>Tells whether a tag is a form control that gets its name from a label.</summary>
        /// <param name="tag">The lower-case tag name.</param>
        /// <returns>True for input, select, textarea, meter, progress and output.</returns>
        private static bool IsFormControl(string tag)
        {
            return string.Equals(tag, "input", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "meter", StringComparison.Ordinal)
                || string.Equals(tag, "progress", StringComparison.Ordinal)
                || string.Equals(tag, "output", StringComparison.Ordinal);
        }

        /// <summary>Tells whether a tag is an img or area element that uses alt for its name.</summary>
        /// <param name="tag">The lower-case tag name.</param>
        /// <returns>True for img and area.</returns>
        private static bool IsImageOrArea(string tag)
        {
            return string.Equals(tag, "img", StringComparison.Ordinal)
                || string.Equals(tag, "area", StringComparison.Ordinal);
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

        /// <summary>Reads the text a <c>label</c> gives a form control: one whose <c>for</c> names its id, else the wrapping one.</summary>
        /// <param name="index">The document index.</param>
        /// <param name="control">The control.</param>
        /// <returns>The label text, or an empty string.</returns>
        private static string LabelName(DocumentIndex index, HtmlElement control)
        {
            string? id = control.GetAttribute("id");
            if (id != null && id.Length > 0)
            {
                HtmlElement? label = index.FindLabelFor(id);
                if (label != null)
                {
                    string labelText = label.TextContent();
                    if (labelText.Length > 0)
                    {
                        return labelText;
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

        /// <summary>Reads the name a native HTML attribute gives an element.</summary>
        /// <param name="index">The document index, for label lookups.</param>
        /// <param name="element">The element to name.</param>
        /// <returns>The name, or an empty string.</returns>
        private static string NativeName(DocumentIndex index, HtmlElement element)
        {
            string tag = element.TagName;

            if (IsImageOrArea(tag))
            {
                return AttributeText(element, "alt");
            }

            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                string? inputName = InputName(element);
                if (inputName != null)
                {
                    return inputName;
                }
                return LabelName(index, element);
            }

            if (IsFormControl(tag))
            {
                return LabelName(index, element);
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

        /// <summary>Records the id of an element when it is the first element with that id.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="index">The document index.</param>
        private static void ProcessIdAttribute(HtmlElement element, DocumentIndex index)
        {
            string? id = element.GetAttribute("id");
            if (id != null && id.Length > 0 && !index.ById.ContainsKey(id))
            {
                index.ById.Add(id, element);
            }
        }

        /// <summary>Records the first label that names an id through its <c>for</c> attribute.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="index">The document index.</param>
        private static void ProcessLabelElement(HtmlElement element, DocumentIndex index)
        {
            if (!string.Equals(element.TagName, "label", StringComparison.Ordinal))
            {
                return;
            }

            string? target = element.GetAttribute("for");
            if (target == null)
            {
                return;
            }

            string trimmed = target.Trim();
            if (trimmed.Length > 0 && !index.LabelsByFor.ContainsKey(trimmed))
            {
                index.LabelsByFor.Add(trimmed, element);
            }
        }

        /// <summary>Records that the page has a script element.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="index">The document index.</param>
        private static void ProcessScriptElement(HtmlElement element, DocumentIndex index)
        {
            if (string.Equals(element.TagName, "script", StringComparison.Ordinal))
            {
                index.hasScript = true;
            }
        }

        /// <summary>Tries to get the name from <c>aria-label</c>.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The trimmed name, or null when not present or empty.</returns>
        private static string? TryGetNameFromAriaLabel(HtmlElement element)
        {
            string? ariaLabel = element.GetAttribute("aria-label");
            if (ariaLabel != null && ariaLabel.Trim().Length > 0)
            {
                return ariaLabel.Trim();
            }
            return null;
        }

        /// <summary>Tries to get the name from <c>aria-labelledby</c>.</summary>
        /// <param name="index">The document index.</param>
        /// <param name="element">The element to name.</param>
        /// <param name="dynamic">Set to true when a referenced part may come from a template.</param>
        /// <returns>The joined name, or null when not present or empty.</returns>
        private static string? TryGetNameFromLabelledBy(DocumentIndex index, HtmlElement element, ref bool dynamic)
        {
            string? labelledBy = element.GetAttribute("aria-labelledby");
            if (labelledBy == null || labelledBy.Trim().Length == 0)
            {
                return null;
            }

            bool missing = false;
            string[] ids = labelledBy.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> parts = new List<string>(ids.Length);
            for (int i = 0; i < ids.Length; i++)
            {
                HtmlElement? target = index.Find(ids[i]);
                if (target == null)
                {
                    missing = true;
                    continue;
                }
                if (IsTemplate(target))
                {
                    dynamic = true;
                }
                string partText = target.TextContent();
                if (partText.Length > 0)
                {
                    parts.Add(partText);
                }
            }

            string named = string.Join(" ", parts);
            if (named.Length > 0)
            {
                return named;
            }
            if (missing && index.hasScript)
            {
                dynamic = true;
            }
            return null;
        }

        /// <summary>Tries to get the name from the <c>title</c> attribute.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>The trimmed name, or null when not present or empty.</returns>
        private static string? TryGetNameFromTitle(HtmlElement element)
        {
            string? title = element.GetAttribute("title");
            if (title != null && title.Trim().Length > 0)
            {
                return title.Trim();
            }
            return null;
        }

        /// <summary>The ids, the for-labels and the script flag of one document, read once.</summary>
        private sealed class DocumentIndex
        {
            /// <summary>The first element of every id, in document order.</summary>
            internal readonly Dictionary<string, HtmlElement> ById =
                new Dictionary<string, HtmlElement>(StringComparer.Ordinal);

            /// <summary>The first label of every <c>for</c> value, in document order.</summary>
            internal readonly Dictionary<string, HtmlElement> LabelsByFor =
                new Dictionary<string, HtmlElement>(StringComparer.Ordinal);

            /// <summary>True when the page has a <c>script</c> element.</summary>
            internal bool hasScript;

            /// <summary>Finds an element by id.</summary>
            /// <param name="id">The id to look up.</param>
            /// <returns>The element, or null when no element has that id.</returns>
            internal HtmlElement? Find(string id)
            {
                if (ById.ContainsKey(id))
                {
                    return ById[id];
                }

                return null;
            }

            /// <summary>Finds the label whose <c>for</c> names a control id.</summary>
            /// <param name="id">The control id.</param>
            /// <returns>The label, or null when no label names that id.</returns>
            internal HtmlElement? FindLabelFor(string id)
            {
                if (LabelsByFor.ContainsKey(id))
                {
                    return LabelsByFor[id];
                }

                return null;
            }
        }
    }
}
