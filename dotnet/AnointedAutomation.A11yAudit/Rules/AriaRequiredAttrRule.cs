// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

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
}
