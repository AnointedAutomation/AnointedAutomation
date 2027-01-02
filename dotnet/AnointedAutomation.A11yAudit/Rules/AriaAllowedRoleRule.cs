// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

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
}
