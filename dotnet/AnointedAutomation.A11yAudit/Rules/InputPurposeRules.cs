// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.3.5: an autocomplete value must be a sequence of HTML autofill tokens.</summary>
    internal sealed class AutocompleteValidRule : PageRuleBase
    {
        /// <summary>The contact tokens a tel or an email field may carry.</summary>
        private static readonly HashSet<string> ContactTokens = new HashSet<string>(StringComparer.Ordinal)
        {
            "home", "work", "mobile", "fax", "pager"
        };

        /// <summary>Creates the rule.</summary>
        internal AutocompleteValidRule()
            : base(
                "autocomplete-valid",
                new[] { "1.3.5" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Use an HTML autofill name for the field, for example email, name or postal-code.",
                "https://www.w3.org/WAI/WCAG22/Understanding/identify-input-purpose")
        {
        }

        /// <summary>Reports every field whose autocomplete value is not a valid token sequence.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per bad autocomplete value.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsField(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                string? autocomplete = element.GetAttribute("autocomplete");
                if (autocomplete == null || IsValid(autocomplete))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The autocomplete value \"" + autocomplete.Trim() + "\" is not an HTML autofill name, so a browser cannot fill the field for the person. Use a name such as email, name or postal-code."));
            }

            return findings;
        }

        /// <summary>Reads the autofill field name at the end of a token sequence, or null when the sequence is invalid.</summary>
        /// <param name="trimmed">The lower-cased, trimmed value.</param>
        /// <returns>The field name, or null when the sequence is not a valid autofill token sequence.</returns>
        private static string? FieldName(string trimmed)
        {
            string[] parts = trimmed.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return null;
            }

            int index = 0;
            if (parts[index].StartsWith("section-", StringComparison.Ordinal) && parts[index].Length > "section-".Length)
            {
                index++;
            }
            if (index < parts.Length
                && (string.Equals(parts[index], "shipping", StringComparison.Ordinal)
                    || string.Equals(parts[index], "billing", StringComparison.Ordinal)))
            {
                index++;
            }
            index = SkipContactToken(parts, index);
            if (index < 0)
            {
                return null;
            }
            if (index != parts.Length - 1)
            {
                return null;
            }

            return parts[index];
        }

        /// <summary>Tells whether a field name belongs to the phone or email family, the only fields a contact token may precede.</summary>
        /// <param name="field">The field name.</param>
        /// <returns>True for a phone or email field.</returns>
        private static bool IsContactField(string field)
        {
            for (int i = 0; i < AriaTables.ContactFieldNames.Count; i++)
            {
                if (string.Equals(AriaTables.ContactFieldNames[i], field, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether an element is a form control that can carry an autofill name.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input, a select or a textarea.</returns>
        private static bool IsField(HtmlElement element)
        {
            return string.Equals(element.TagName, "input", StringComparison.Ordinal)
                || string.Equals(element.TagName, "select", StringComparison.Ordinal)
                || string.Equals(element.TagName, "textarea", StringComparison.Ordinal);
        }

        /// <summary>
        /// Tells whether a value is on, off, or a field name with the optional section, shipping or billing and contact
        /// tokens in front of it.
        /// </summary>
        /// <param name="value">The attribute value.</param>
        /// <returns>True when the value is a valid sequence.</returns>
        private static bool IsValid(string value)
        {
            string trimmed = value.Trim().ToLowerInvariant();
            if (string.Equals(trimmed, "on", StringComparison.Ordinal)
                || string.Equals(trimmed, "off", StringComparison.Ordinal))
            {
                return true;
            }

            string? field = FieldName(trimmed);
            if (field == null)
            {
                return false;
            }

            for (int i = 0; i < AriaTables.AutofillFieldNames.Count; i++)
            {
                if (string.Equals(AriaTables.AutofillFieldNames[i], field, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Advances past an optional contact token and the contact field it must precede.</summary>
        /// <param name="parts">The tokens of the value.</param>
        /// <param name="index">The position of the possible contact token.</param>
        /// <returns>The position after the contact token and field, or -1 when the sequence is invalid.</returns>
        private static int SkipContactToken(string[] parts, int index)
        {
            if (index < parts.Length && ContactTokens.Contains(parts[index]))
            {
                if (index + 1 >= parts.Length || !IsContactField(parts[index + 1]))
                {
                    return -1;
                }
                index++;
            }

            return index;
        }
    }

    /// <summary>WCAG 2.5.3: the words a person sees must be part of the name the page gives the control.</summary>
    internal sealed class LabelContentNameMismatchRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LabelContentNameMismatchRule()
            : base(
                "label-content-name-mismatch",
                new[] { "2.5.3" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Make the aria-label start with the words the control shows, so a command by voice works.",
                "https://www.w3.org/WAI/WCAG22/Understanding/label-in-name")
        {
        }

        /// <summary>Reports every named link or button whose visible words are missing from its name.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per control whose visible text is not in its name.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsNamedControl(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (!element.HasAttribute("aria-label") && !element.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                string visible = Normalize(element.TextContent());
                if (visible.Length == 0)
                {
                    continue;
                }

                AccessibleNameResult name = AccessibleName.Compute(document, element);
                if (Normalize(name.Name).Contains(visible, StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The name \"" + name.Name + "\" does not hold the words \"" + element.TextContent()
                    + "\" that the control shows, so a person who speaks the label cannot start it. Start the name with those words."));
            }

            return findings;
        }

        /// <summary>Tells whether an element is a link or a button, by tag or by role.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link or a button.</returns>
        private static bool IsNamedControl(HtmlElement element)
        {
            if (string.Equals(element.TagName, "a", StringComparison.Ordinal)
                || string.Equals(element.TagName, "button", StringComparison.Ordinal))
            {
                return true;
            }

            string role = AccessibleName.RoleOf(element);
            return string.Equals(role, "link", StringComparison.Ordinal)
                || string.Equals(role, "button", StringComparison.Ordinal);
        }

        /// <summary>Lower-cases the text, drops punctuation and collapses whitespace, so two names compare by their words.</summary>
        /// <param name="value">The text.</param>
        /// <returns>The normalized text.</returns>
        private static string Normalize(string value)
        {
            StringBuilder text = new StringBuilder(value.Length);
            bool pendingSpace = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingSpace && text.Length > 0)
                    {
                        text.Append(' ');
                    }
                    pendingSpace = false;
                    text.Append(char.ToLowerInvariant(c));
                }
                else if (char.IsWhiteSpace(c))
                {
                    pendingSpace = true;
                }
            }

            return text.ToString();
        }
    }
}
