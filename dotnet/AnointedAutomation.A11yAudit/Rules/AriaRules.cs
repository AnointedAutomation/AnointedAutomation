// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 4.1.2: every <c>aria-*</c> attribute must be a real WAI-ARIA 1.2 state or property.</summary>
    internal sealed class AriaValidAttrRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaValidAttrRule()
            : base(
                "aria-valid-attr",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Remove the invented aria- attribute, or use the real WAI-ARIA name.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every attribute that starts with <c>aria-</c> and is not in WAI-ARIA 1.2.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unknown attribute.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                IReadOnlyList<KeyValuePair<string, string>> attributes = element.Attributes;
                for (int a = 0; a < attributes.Count; a++)
                {
                    string name = attributes[a].Key.ToLowerInvariant();
                    if (!name.StartsWith("aria-", StringComparison.Ordinal) || AriaTables.IsKnownAttribute(name))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "The attribute \"" + name + "\" is not a WAI-ARIA 1.2 attribute, so a screen reader ignores it. Remove it or use the real name."));
                }
            }

            return findings;
        }
    }

    /// <summary>WCAG 4.1.2: a WAI-ARIA value must be one its type allows, and an id it names must exist.</summary>
    internal sealed class AriaValidAttrValueRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaValidAttrValueRule()
            : base(
                "aria-valid-attr-value",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Use a value the attribute allows, and make each id it names exist on the page.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every known WAI-ARIA attribute whose value breaks its type.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per bad value.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                IReadOnlyList<KeyValuePair<string, string>> attributes = element.Attributes;
                for (int a = 0; a < attributes.Count; a++)
                {
                    string name = attributes[a].Key.ToLowerInvariant();
                    if (!name.StartsWith("aria-", StringComparison.Ordinal) || !AriaTables.IsKnownAttribute(name))
                    {
                        continue;
                    }

                    string value = attributes[a].Value;
                    AriaValueKind kind = AriaTables.KindOf(name);
                    if (IsValid(kind, name, value, document))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "The value \"" + value.Trim() + "\" is not allowed for " + name + ". A screen reader misreads the element, so use a value its type allows."));
                }
            }

            return findings;
        }

        /// <summary>Tells whether a value shape accepts a boolean-style token.</summary>
        /// <param name="kind">The value shape.</param>
        /// <returns>True for boolean, tristate and boolean/undefined shapes.</returns>
        private static bool IsBooleanKind(AriaValueKind kind)
        {
            return kind == AriaValueKind.Boolean || kind == AriaValueKind.Tristate || kind == AriaValueKind.BooleanUndefined;
        }

        /// <summary>Tells whether a value is one the boolean, tristate or true/false/undefined attributes allow.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="value">The trimmed value.</param>
        /// <returns>True when the value is allowed.</returns>
        private static bool IsBooleanValue(AriaValueKind kind, string value)
        {
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (kind == AriaValueKind.Tristate)
            {
                return string.Equals(value, "mixed", StringComparison.OrdinalIgnoreCase);
            }
            if (kind == AriaValueKind.BooleanUndefined)
            {
                return string.Equals(value, "undefined", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>Tells whether every id of a space-separated list exists on the page.</summary>
        /// <param name="value">The trimmed list.</param>
        /// <param name="document">The page.</param>
        /// <returns>True when at least one id is listed and each one resolves.</returns>
        private static bool IsIdList(string value, HtmlDocument document)
        {
            string[] ids = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < ids.Length; i++)
            {
                if (document.GetElementById(ids[i]) == null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether a value is one token the attribute allows.</summary>
        /// <param name="value">The trimmed value.</param>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when the token is listed.</returns>
        private static bool IsToken(string value, string name)
        {
            IReadOnlyList<string> tokens = AriaTables.TokensOf(name);
            for (int i = 0; i < tokens.Count; i++)
            {
                if (string.Equals(tokens[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether every token in a space-separated list is one the attribute allows.</summary>
        /// <param name="value">The trimmed list.</param>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when at least one token is listed and each one is allowed.</returns>
        private static bool IsTokenList(string value, string name)
        {
            string[] parts = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                if (!IsToken(parts[i], name))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether a value fits the shape WAI-ARIA 1.2 gives the attribute.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="value">The attribute value.</param>
        /// <param name="document">The page, for id lookups.</param>
        /// <returns>True when the value is valid.</returns>
        private static bool IsValid(AriaValueKind kind, string name, string value, HtmlDocument document)
        {
            string trimmed = value.Trim();
            if (kind == AriaValueKind.String)
            {
                return true;
            }
            if (trimmed.Length == 0)
            {
                return false;
            }

            return ValidateByKind(kind, name, trimmed, document);
        }

        /// <summary>Tells whether a value names one element by id on the page.</summary>
        /// <param name="trimmed">The trimmed id value.</param>
        /// <param name="document">The page, for id lookup.</param>
        /// <returns>True when the value is one id and resolves to an element.</returns>
        private static bool IsValidIdReference(string trimmed, HtmlDocument document)
        {
            return trimmed.IndexOf(' ') < 0 && document.GetElementById(trimmed) != null;
        }

        /// <summary>Tells whether a value is a whole number.</summary>
        /// <param name="trimmed">The trimmed value.</param>
        /// <returns>True when the value parses as an invariant integer.</returns>
        private static bool IsValidInteger(string trimmed)
        {
            return int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
        }

        /// <summary>Tells whether a value is a decimal number.</summary>
        /// <param name="trimmed">The trimmed value.</param>
        /// <returns>True when the value parses as an invariant floating-point number.</returns>
        private static bool IsValidNumber(string trimmed)
        {
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        /// <summary>Checks a non-empty trimmed value against the shape WAI-ARIA 1.2 gives the attribute.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="trimmed">The trimmed value.</param>
        /// <param name="document">The page, for id lookups.</param>
        /// <returns>True when the value is valid for the shape.</returns>
        private static bool ValidateByKind(AriaValueKind kind, string name, string trimmed, HtmlDocument document)
        {
            if (IsBooleanKind(kind))
            {
                return IsBooleanValue(kind, trimmed);
            }
            if (kind == AriaValueKind.IdReference)
            {
                return IsValidIdReference(trimmed, document);
            }
            if (kind == AriaValueKind.IdReferenceList)
            {
                return IsIdList(trimmed, document);
            }
            if (kind == AriaValueKind.Integer)
            {
                return IsValidInteger(trimmed);
            }
            if (kind == AriaValueKind.Number)
            {
                return IsValidNumber(trimmed);
            }
            if (kind == AriaValueKind.Token)
            {
                return IsToken(trimmed, name);
            }
            if (kind == AriaValueKind.TokenList)
            {
                return IsTokenList(trimmed, name);
            }

            return false;
        }
    }

    /// <summary>WCAG 4.1.2: a role must carry the attributes WAI-ARIA 1.2 requires of it.</summary>
    internal sealed class AriaRequiredAttrRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaRequiredAttrRule()
            : base(
                "aria-required-attr",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Add the attributes the role requires, or remove the role.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every element with a role that misses an attribute the role requires.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per element with a missing required attribute.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                string role = AccessibleName.RoleOf(element);
                if (role.Length == 0 || IsNativeCheckbox(element, role))
                {
                    continue;
                }

                IReadOnlyList<string> required = AriaTables.RequiredOf(role);
                for (int r = 0; r < required.Count; r++)
                {
                    if (element.HasAttribute(required[r]))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "The role \"" + role + "\" needs " + required[r] + ", and it is missing, so a screen reader cannot read the element. Add it or remove the role."));
                }
            }

            return findings;
        }

        /// <summary>Tells whether the element is a native checkbox that already carries its state.</summary>
        /// <param name="element">The element to read.</param>
        /// <param name="role">The role it names.</param>
        /// <returns>True for <c>input type="checkbox"</c> with a checkbox role.</returns>
        private static bool IsNativeCheckbox(HtmlElement element, string role)
        {
            if (!string.Equals(element.TagName, "input", StringComparison.Ordinal)
                || !string.Equals(role, "checkbox", StringComparison.Ordinal))
            {
                return false;
            }

            string? type = element.GetAttribute("type");
            return type != null && string.Equals(type.Trim(), "checkbox", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>WCAG 4.1.2: an explicit role must be one ARIA in HTML allows for the element.</summary>
    internal sealed class AriaAllowedRoleRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaAllowedRoleRule()
            : base(
                "aria-allowed-role",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Remove the role, or use one the element may take.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every explicit role that ARIA in HTML forbids for its element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per role that the element may not take.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                string role = AccessibleName.RoleOf(element);
                if (role.Length == 0)
                {
                    continue;
                }

                IReadOnlyList<string>? allowed = AriaTables.AllowedRoles(element);
                if (allowed == null || Contains(allowed, role))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The role \"" + role + "\" is not allowed on <" + element.TagName + ">, so a screen reader may ignore it. Remove the role or use one the element may take."));
            }

            return findings;
        }

        /// <summary>Tells whether a list of role names holds one, ignoring case.</summary>
        /// <param name="roles">The allowed roles.</param>
        /// <param name="role">The role to find.</param>
        /// <returns>True when the list holds it.</returns>
        private static bool Contains(IReadOnlyList<string> roles, string role)
        {
            for (int i = 0; i < roles.Count; i++)
            {
                if (string.Equals(roles[i], role, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>WCAG 4.1.2: a hidden subtree must not hold anything the keyboard can still reach.</summary>
    internal sealed class AriaHiddenFocusableRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaHiddenFocusableRule()
            : base(
                "aria-hidden-focusable",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove aria-hidden from the part that holds controls a keyboard can reach, or take the controls out of the tab order.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every focusable element inside an <c>aria-hidden="true"</c> subtree.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per focusable element a person can still tab to.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!InsideAriaHidden(element) || !IsReachable(element))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This control is inside a part of the page marked aria-hidden=\"true\", but a keyboard can still reach it, so focus disappears for a screen reader user. Remove aria-hidden or take the control out of the tab order."));
            }

            return findings;
        }

        /// <summary>Tells whether the element removes itself from the tab order with a negative tabindex.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when tabindex is a negative whole number.</returns>
        private static bool HasNegativeTabIndex(HtmlElement element)
        {
            string? tabindex = element.GetAttribute("tabindex");
            if (tabindex == null)
            {
                return false;
            }
            int value;
            return int.TryParse(tabindex.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value < 0;
        }

        /// <summary>Tells whether the element carries a tabindex attribute.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when tabindex is present.</returns>
        private static bool HasTabIndex(HtmlElement element)
        {
            return element.GetAttribute("tabindex") != null;
        }

        /// <summary>Tells whether the element or an ancestor sets <c>aria-hidden="true"</c>.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when the subtree is hidden from assistive technology.</returns>
        private static bool InsideAriaHidden(HtmlElement element)
        {
            HtmlElement? current = element;
            while (current != null)
            {
                string? ariaHidden = current.GetAttribute("aria-hidden");
                if (ariaHidden != null && string.Equals(ariaHidden.Trim(), "true", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                current = current.Parent;
            }

            return false;
        }

        /// <summary>Tells whether the element is explicitly disabled.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when disabled is present.</returns>
        private static bool IsExplicitlyDisabled(HtmlElement element)
        {
            return element.HasAttribute("disabled");
        }

        /// <summary>Tells whether the element is a hidden input.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input whose type is hidden.</returns>
        private static bool IsHiddenInput(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            return type != null
                && string.Equals(element.TagName, "input", StringComparison.Ordinal)
                && string.Equals(type.Trim(), "hidden", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tells whether the element's tag is focusable without a tabindex.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for native controls, links with href, and summary.</returns>
        private static bool IsNativelyFocusable(HtmlElement element)
        {
            string tag = element.TagName;
            if (string.Equals(tag, "button", StringComparison.Ordinal)
                || string.Equals(tag, "input", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "summary", StringComparison.Ordinal))
            {
                return true;
            }
            if (string.Equals(tag, "a", StringComparison.Ordinal) || string.Equals(tag, "area", StringComparison.Ordinal))
            {
                return element.HasAttribute("href");
            }
            return false;
        }

        /// <summary>Tells whether a keyboard can still focus the element.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a control that is neither disabled nor taken out of the tab order.</returns>
        private static bool IsReachable(HtmlElement element)
        {
            if (IsExplicitlyDisabled(element))
            {
                return false;
            }

            if (HasNegativeTabIndex(element))
            {
                return false;
            }

            if (!HasTabIndex(element) && !IsNativelyFocusable(element))
            {
                return false;
            }

            if (IsHiddenInput(element))
            {
                return false;
            }

            return true;
        }
    }
}
