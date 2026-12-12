// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.3.1: the headings must step down one level at a time, so the outline reads in order.</summary>
    internal sealed class HeadingOrderRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal HeadingOrderRule()
            : base(
                "heading-order",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Do not skip a heading level; a page that goes from h2 to h4 should use h3.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every heading that is more than one level below the heading before it.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per skipped level.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            int previous = 0;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                int level = RuleSupport.HeadingLevel(element);
                if (level == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (previous > 0 && level > previous + 1)
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This h" + level + " comes after an h" + previous
                        + ", so it skips a level. Use h" + (previous + 1) + " instead, or move the heading."));
                }
                previous = level;
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.3.1: an empty heading says nothing and confuses the outline, so it fails.</summary>
    internal sealed class EmptyHeadingRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal EmptyHeadingRule()
            : base(
                "empty-heading",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Remove the empty heading, or put text in it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every heading with no text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per empty heading.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.HeadingLevel(element) == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (RuleSupport.AccessibleName(document, element).Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This heading has no text, so a screen reader announces an empty heading. Remove it or add text."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.3.1: the page needs one main landmark, so a screen reader can jump to the content.</summary>
    internal sealed class LandmarkMainRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LandmarkMainRule()
            : base(
                "landmark-main",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Wrap the page content in a <main> element, once per page.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports a page with no <c>main</c> element and no element with role <c>main</c>.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding on the page when the landmark is missing.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (string.Equals(element.TagName, "main", StringComparison.Ordinal))
                {
                    return findings;
                }

                string? role = element.GetAttribute("role");
                if (role != null && string.Equals(role.Trim(), "main", StringComparison.OrdinalIgnoreCase))
                {
                    return findings;
                }
            }

            HtmlElement? body = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "body", StringComparison.Ordinal))
                {
                    body = document.AllElements[i];
                    break;
                }
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                body == null ? document.Root : body,
                "This page has no main landmark. A screen reader user cannot jump past the menu to the content."));
            return findings;
        }
    }

    /// <summary>WCAG 1.3.1: an id must be unique, because a label, a skip link and aria-labelledby all point at one.</summary>
    internal sealed class DuplicateIdRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal DuplicateIdRule()
            : base(
                "duplicate-id",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Give every id a unique value, because labels and skip links point at one element.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every element whose id is used more than once on the page.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per element with a repeated id.</returns>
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

            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? id = element.GetAttribute("id");
                if (id == null || id.Trim().Length == 0 || counts[id] < 2)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The id \"" + id + "\" is used " + counts[id] + " times on this page. A label or a skip link that points at it reaches the first one only."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.3.1: a data table must say whether each header cell heads a row or a column.</summary>
    internal sealed class TableHeaderScopeRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TableHeaderScopeRule()
            : base(
                "table-header-scope",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Add scope=\"col\" or scope=\"row\" to every <th>, so a screen reader can read the table.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every table that has header cells and none of them carries a scope.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per table without a scoped header.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement table in Elements(document, "table"))
            {
                string? role = table.GetAttribute("role");
                if (role != null && string.Equals(role.Trim(), "presentation", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int headers = 0;
                bool scoped = false;
                Stack<HtmlElement> stack = new Stack<HtmlElement>();
                stack.Push(table);
                while (stack.Count > 0)
                {
                    HtmlElement element = stack.Pop();
                    if (string.Equals(element.TagName, "th", StringComparison.Ordinal))
                    {
                        headers++;
                        string? scope = element.GetAttribute("scope");
                        if (scope != null && scope.Trim().Length > 0)
                        {
                            scoped = true;
                        }
                    }

                    for (int i = element.Children.Count - 1; i >= 0; i--)
                    {
                        stack.Push(element.Children[i]);
                    }
                }

                if (headers == 0 || scoped)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    table,
                    "This table has " + headers + " header cells and none says what it heads. Add scope=\"col\" or scope=\"row\"."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 2.4.1: a page with blocks before the content needs a skip link.</summary>
    internal sealed class BypassBlocksRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal BypassBlocksRule()
            : base(
                "bypass-blocks",
                new[] { "2.4.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Add a skip link as the first link on the page, for example <a href=\"#main\">Skip to content</a>, and give the target an id.",
                "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks")
        {
        }

        /// <summary>Reports a page with a navigation block and no in-page skip link before the other links.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding on the first navigation when the skip link is missing.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HtmlElement? navigation = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (string.Equals(element.TagName, "nav", StringComparison.Ordinal))
                {
                    navigation = element;
                    break;
                }
            }

            if (navigation == null || RuleSupport.HasSkipLink(document))
            {
                return findings;
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                navigation,
                "This page has a navigation block and no skip link. Keyboard and screen reader users must tab through every menu item on every page."));
            return findings;
        }
    }

    /// <summary>
    /// WCAG 2.5.8: a target must be at least 24 by 24 CSS pixels. The size comes from layout, so a static audit can
    /// only point at the first target and ask a person to look.
    /// </summary>
    internal sealed class TargetSizeRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TargetSizeRule()
            : base(
                "target-size",
                new[] { "2.5.8" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Make every link and button at least 24 by 24 CSS pixels, with space around it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum")
        {
        }

        /// <summary>Reports one needs-review finding on the first link or button of a page that has one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding, or none when the page has no target.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!string.Equals(element.TagName, "a", StringComparison.Ordinal)
                    && !string.Equals(element.TagName, "button", StringComparison.Ordinal))
                {
                    continue;
                }
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "Check that every link and button is at least 24 by 24 CSS pixels. HTML alone cannot measure the size."));
                return findings;
            }

            return findings;
        }
    }

    /// <summary>WCAG 3.3.7: a field that asks for the same detail again must be filled in for the person.</summary>
    internal sealed class RedundantEntryRule : PageRuleBase
    {
        /// <summary>The words that mark a field as personal detail a person gives twice, in a name or an id.</summary>
        private static readonly string[] PersonalWords = { "name", "email", "phone", "tel", "address" };

        /// <summary>Creates the rule.</summary>
        internal RedundantEntryRule()
            : base(
                "redundant-entry",
                new[] { "3.3.7" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Add an autocomplete token to fields that ask for a name, email, phone or address, so the browser fills them in.",
                "https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry")
        {
        }

        /// <summary>Reports one needs-review finding on each personal-detail field without an autocomplete token.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per such field.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement input in Elements(document, "input"))
            {
                string? autocomplete = input.GetAttribute("autocomplete");
                if (autocomplete != null && autocomplete.Trim().Length > 0)
                {
                    continue;
                }

                string? name = input.GetAttribute("name");
                string? id = input.GetAttribute("id");
                if (!HasPersonalWord(name) && !HasPersonalWord(id))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    input,
                    "This field asks for a personal detail and has no autocomplete token. Check whether a person must type it again, and add autocomplete such as \"name\" or \"email\"."));
            }

            return findings;
        }

        /// <summary>Tells whether a value contains one of the personal-detail words.</summary>
        /// <param name="value">The name or id, or null.</param>
        /// <returns>True when it names a personal detail.</returns>
        private static bool HasPersonalWord(string? value)
        {
            if (value == null)
            {
                return false;
            }

            string lowered = value.ToLowerInvariant();
            for (int i = 0; i < PersonalWords.Length; i++)
            {
                if (lowered.Contains(PersonalWords[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>WCAG 3.3.8: a password field must let a password manager fill it in.</summary>
    internal sealed class AccessibleAuthenticationRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AccessibleAuthenticationRule()
            : base(
                "accessible-authentication",
                new[] { "3.3.8" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Let the browser fill in the password: use autocomplete=\"current-password\" or \"new-password\".",
                "https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum")
        {
        }

        /// <summary>Reports one needs-review finding on each password field that blocks autofill.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per blocked password field.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement input in Elements(document, "input"))
            {
                string? type = input.GetAttribute("type");
                if (type == null || !string.Equals(type.Trim(), "password", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? autocomplete = input.GetAttribute("autocomplete");
                string value = autocomplete == null ? string.Empty : autocomplete.Trim();
                bool blocksAutofill = value.Length == 0
                    || string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
                if (!blocksAutofill)
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    input,
                    "This password field has no autocomplete token, so a password manager may not fill it. Use autocomplete=\"current-password\" or \"new-password\"."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 3.2.6: a help link that is on one page must be in the same place on the others.</summary>
    internal sealed class ConsistentHelpSiteRule : ISiteRule
    {
        /// <summary>The words that mark a link as a help link.</summary>
        private static readonly string[] HelpWords = { "help", "contact", "support", "faq" };

        /// <summary>Creates the rule.</summary>
        internal ConsistentHelpSiteRule()
        {
            Rule = new A11yRule(
                "consistent-help",
                new[] { "3.2.6" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Put the help or contact link in the same place, in the same order, on every page.",
                "https://www.w3.org/WAI/WCAG22/Understanding/consistent-help");
        }

        /// <summary>The rule's metadata.</summary>
        public A11yRule Rule { get; }

        /// <summary>Reports the pages that lack a help link when other pages of the site have one.</summary>
        /// <param name="pages">Every audited page with its parsed document.</param>
        /// <returns>One finding per page without a help link.</returns>
        public IReadOnlyList<A11yFinding> Evaluate(IReadOnlyList<(PageContext Context, HtmlDocument Document)> pages)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            bool anyHelp = false;
            List<HtmlElement> firstLinks = new List<HtmlElement>();
            for (int i = 0; i < pages.Count; i++)
            {
                HtmlElement? help = FindHelpLink(pages[i].Document);
                if (help == null)
                {
                    firstLinks.Add(FirstLinkOrRoot(pages[i].Document));
                    continue;
                }

                anyHelp = true;
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            if (!anyHelp)
            {
                return findings;
            }

            int index = 0;
            for (int i = 0; i < pages.Count; i++)
            {
                if (FindHelpLink(pages[i].Document) != null)
                {
                    continue;
                }

                HtmlElement target = firstLinks[index];
                index++;
                findings.Add(RuleSupport.Failed(
                    Rule,
                    pages[i].Document,
                    pages[i].Context,
                    target,
                    "Other pages of this site offer a help or contact link and this page does not. Add the same help link in the same place."));
            }

            return findings;
        }

        /// <summary>Finds the first link whose text names help, contact, support or an FAQ.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>The help link, or null when the page has none.</returns>
        private static HtmlElement? FindHelpLink(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!string.Equals(element.TagName, "a", StringComparison.Ordinal) || !element.HasAttribute("href"))
                {
                    continue;
                }

                string label = element.TextContent().ToLowerInvariant();
                string? aria = element.GetAttribute("aria-label");
                if (aria != null)
                {
                    label += " " + aria.ToLowerInvariant();
                }

                for (int w = 0; w < HelpWords.Length; w++)
                {
                    if (label.Contains(HelpWords[w], StringComparison.Ordinal))
                    {
                        return element;
                    }
                }
            }

            return null;
        }

        /// <summary>The first link of a page, or its root when it has none, so a finding has a place to report.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>The element to report.</returns>
        private static HtmlElement FirstLinkOrRoot(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "a", StringComparison.Ordinal))
                {
                    return document.AllElements[i];
                }
            }

            return document.Root;
        }
    }
}
