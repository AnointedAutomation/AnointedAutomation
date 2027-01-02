// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 3.3.7: information a person already gave must not be asked for again. A static audit can only point at two
    /// fields that ask for the same thing, so it asks a person to look.
    /// </summary>
    internal sealed class RedundantEntryRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal RedundantEntryRule()
            : base(
                "redundant-entry",
                new[] { "3.3.7" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Do not ask for the same detail twice in one flow; carry it forward instead.",
                "https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry")
        {
        }

        /// <summary>Reports each form field that repeats an autocomplete token or a name already used in its form.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per repeated field.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement form in Elements(document, "form"))
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                Stack<HtmlElement> stack = new Stack<HtmlElement>();
                stack.Push(form);
                while (stack.Count > 0)
                {
                    HtmlElement element = stack.Pop();
                    if (IsField(element))
                    {
                        string key = FieldKey(document, element);
                        if (key.Length > 0 && !seen.Add(key))
                        {
                            findings.Add(RuleSupport.Review(
                                Rule,
                                context,
                                element,
                                "This form asks for \"" + key
                                + "\" a second time. Check that a person does not have to type it again, or fill it in for them."));
                        }
                    }

                    for (int i = element.Children.Count - 1; i >= 0; i--)
                    {
                        stack.Push(element.Children[i]);
                    }
                }
            }

            return findings;
        }

        /// <summary>Reads the autocomplete token or the accessible name a field repeats.</summary>
        /// <param name="document">The page, for a label lookup.</param>
        /// <param name="element">The field to read.</param>
        /// <returns>The token or the name, or an empty string when the field names neither.</returns>
        private static string FieldKey(HtmlDocument document, HtmlElement element)
        {
            string? autocomplete = element.GetAttribute("autocomplete");
            if (autocomplete != null && autocomplete.Trim().Length > 0)
            {
                return autocomplete.Trim().ToLowerInvariant();
            }

            return AccessibleName.Compute(document, element).Name.ToLowerInvariant();
        }
    }
}
