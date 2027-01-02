// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 4.1.2: an id that two elements share breaks every reference to it, so a label or an aria-labelledby
    /// reaches the first element only. The rule reports a shared id when another element points at it.
    /// </summary>
    internal sealed class DuplicateIdRule : PageRuleBase
    {
        /// <summary>The attributes whose value names other elements by id.</summary>
        private static readonly string[] ReferenceAttributes =
        {
            "for", "aria-labelledby", "aria-describedby", "aria-controls", "headers"
        };

        /// <summary>Creates the rule.</summary>
        internal DuplicateIdRule()
            : base(
                "duplicate-id",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give every id a unique value, because a label and an aria-labelledby point at one element.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every element whose id is shared and referenced by another element's attribute.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per element with a referenced, repeated id.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                string? id = document.AllElements[i].GetAttribute("id");
                if (id == null || id.Trim().Length == 0)
                {
                    continue;
                }

                int count;
                counts.TryGetValue(id, out count);
                counts[id] = count + 1;
            }

            HashSet<string> referenced = ReferencedIds(document);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? id = element.GetAttribute("id");
                if (id == null || id.Trim().Length == 0 || counts[id] < 2 || !referenced.Contains(id))
                {
                    continue;
                }

                int uses;
                counts.TryGetValue(id, out uses);
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The id \"" + id + "\" is used " + uses
                    + " times on this page and another element points at it, so the reference reaches the first one only."));
            }

            return findings;
        }

        /// <summary>Collects every id another element names through a reference attribute.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>The referenced ids.</returns>
        private static HashSet<string> ReferencedIds(HtmlDocument document)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                for (int a = 0; a < ReferenceAttributes.Length; a++)
                {
                    string? value = element.GetAttribute(ReferenceAttributes[a]);
                    if (value == null)
                    {
                        continue;
                    }

                    string[] parts = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int p = 0; p < parts.Length; p++)
                    {
                        ids.Add(parts[p]);
                    }
                }
            }

            return ids;
        }
    }
}
