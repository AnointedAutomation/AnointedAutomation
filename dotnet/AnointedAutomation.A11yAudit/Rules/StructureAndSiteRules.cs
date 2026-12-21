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

    /// <summary>WCAG 1.3.1 and 2.4.6: a page needs a top-level heading that says what the page is.</summary>
    internal sealed class PageHasHeadingOneRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal PageHasHeadingOneRule()
            : base(
                "page-has-heading-one",
                new[] { "1.3.1", "2.4.6" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Give the page one visible h1 that names it, and use the other heading levels below it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/headings-and-labels")
        {
        }

        /// <summary>Reports a page with no visible <c>h1</c> and no element that carries a level-1 heading role.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding on the page when the first-level heading is missing.</returns>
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

                if (RuleSupport.HeadingLevel(element) == 1)
                {
                    return findings;
                }

                string? role = element.GetAttribute("role");
                if (role == null || !string.Equals(role.Trim(), "heading", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? ariaLevel = element.GetAttribute("aria-level");
                if (ariaLevel != null && string.Equals(ariaLevel.Trim(), "1", StringComparison.Ordinal))
                {
                    return findings;
                }
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                RuleSupport.BodyOrRoot(document),
                "This page has no visible h1, so a screen reader user does not hear what the page is about first. Add one h1 that names the page."));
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
                new[] { "1.3.1", "2.4.6" },
                A11yLevel.AA,
                A11yImpact.Minor,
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
                if (AccessibleName.Compute(document, element).Name.Length > 0)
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

    /// <summary>WCAG 1.3.1: the page needs exactly one main landmark, so a screen reader can jump to the content.</summary>
    internal sealed class LandmarkOneMainRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LandmarkOneMainRule()
            : base(
                "landmark-one-main",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Wrap the page content in one <main> element, and remove any other main landmark.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports a page with no main landmark, and one finding per extra main landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the count is not one.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            List<HtmlElement> mains = new List<HtmlElement>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    mains.Add(element);
                }
            }

            if (mains.Count == 1)
            {
                return findings;
            }

            if (mains.Count == 0)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    RuleSupport.BodyOrRoot(document),
                    "This page has no main landmark. A screen reader user cannot jump past the menu to the content."));
                return findings;
            }

            for (int i = 0; i < mains.Count; i++)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    mains[i],
                    "This page has " + mains.Count
                    + " main landmarks. A screen reader user cannot tell which one holds the content. Keep one."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.3.1: two landmarks of one kind need different names, so a screen reader can tell them apart.</summary>
    internal sealed class LandmarkUniqueRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LandmarkUniqueRule()
            : base(
                "landmark-unique",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Give each landmark of the same kind its own name, for example aria-label=\"Main menu\" and \"Footer menu\".",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports each landmark whose kind and name pair was already used by an earlier landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per landmark that repeats a kind and name pair.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string role = RuleSupport.LandmarkRole(element);
                if (role.Length == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                string key = role + "|" + AccessibleName.Compute(document, element).Name.ToLowerInvariant();
                if (seen.Add(key))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This page has two " + role
                    + " landmarks with the same name, so a screen reader cannot tell them apart. Give each one its own name."));
            }

            return findings;
        }
    }

    /// <summary>
    /// WCAG 1.3.1: the content belongs in landmarks, so a screen reader can move between the parts of the page. HTML
    /// cannot know whether a loose paragraph is meant as content, so the rule asks a person to look.
    /// </summary>
    internal sealed class RegionRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal RegionRule()
            : base(
                "region",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Put every part of the page inside a landmark such as header, nav, main, aside or footer.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports the first text of the page that sits outside every landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding, or none when all text sits in a landmark.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (element.OwnText.Trim().Length == 0 || !IsOutsideLandmarks(element))
                {
                    continue;
                }

                if (RuleSupport.IsHidden(element) || !IsTextElement(element) || IsSkipLink(element))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This text sits outside every landmark. Check that it belongs to a landmark such as main or footer, and move it if it does not."));
                return findings;
            }

            return findings;
        }

        /// <summary>Tells whether the element is outside every landmark of the page.</summary>
        /// <param name="element">The element to test.</param>
        /// <returns>True when neither the element nor an ancestor is a landmark.</returns>
        private static bool IsOutsideLandmarks(HtmlElement element)
        {
            HtmlElement? current = element;
            while (current != null)
            {
                if (string.Equals(current.TagName, "body", StringComparison.Ordinal)
                    || string.Equals(current.TagName, "html", StringComparison.Ordinal))
                {
                    return true;
                }

                if (RuleSupport.LandmarkRole(current).Length > 0)
                {
                    return false;
                }

                current = current.Parent;
            }

            return false;
        }

        /// <summary>Tells whether the element is an in-page link, which is the way past the blocks and not content.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link whose href starts with a hash.</returns>
        private static bool IsSkipLink(HtmlElement element)
        {
            if (!string.Equals(element.TagName, "a", StringComparison.Ordinal))
            {
                return false;
            }

            string? href = element.GetAttribute("href");
            if (href == null)
            {
                return false;
            }

            string target = href.Trim();
            return target.Length > 1 && target[0] == '#';
        }

        /// <summary>Tells whether the element's own text is read as page text.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>False for a script, a style, the page title and the head metadata.</returns>
        private static bool IsTextElement(HtmlElement element)
        {
            return !string.Equals(element.TagName, "script", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "style", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "title", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "head", StringComparison.Ordinal)
                && !string.Equals(element.TagName, "noscript", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// WCAG 2.4.1: a keyboard user must be able to skip the blocks that repeat on every page. A page without a main
    /// landmark needs an in-page link near the start of the tab order.
    /// </summary>
    internal sealed class BypassRule : PageRuleBase
    {
        /// <summary>How many focusable elements a skip link may sit behind and still count.</summary>
        private const int FocusableSearchLimit = 3;

        /// <summary>Creates the rule.</summary>
        internal BypassRule()
            : base(
                "bypass",
                new[] { "2.4.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Add a skip link as one of the first links on the page, for example <a href=\"#main\">Skip to content</a>, and give the target an id.",
                "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks")
        {
        }

        /// <summary>Reports a page with no main landmark and no working in-page link in its first three focusable elements.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the page offers no way past the blocks.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            if (HasWorkingSkipLink(document) || HasMainLandmark(document))
            {
                return findings;
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                RuleSupport.BodyOrRoot(document),
                "This page has no main landmark and no working skip link, so a keyboard user must tab through every menu item to reach the content."));
            return findings;
        }

        /// <summary>Tells whether the page has a main landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <returns>True when a main landmark is present and visible.</returns>
        private static bool HasMainLandmark(HtmlDocument document)
        {
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether the first focusable elements offer a working skip link or a main landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <returns>True when the page offers a way past repeated blocks.</returns>
        private static bool HasWorkingSkipLink(HtmlDocument document)
        {
            int focusable = 0;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!RuleSupport.IsFocusable(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    return true;
                }

                focusable++;
                if (focusable > FocusableSearchLimit)
                {
                    break;
                }

                if (IsWorkingSkipLink(document, element))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether an element is an in-page link whose target exists.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="element">The element to read.</param>
        /// <returns>True when the href names an id or name on the page.</returns>
        private static bool IsWorkingSkipLink(HtmlDocument document, HtmlElement element)
        {
            string? href = element.GetAttribute("href");
            if (href == null)
            {
                return false;
            }

            string target = href.Trim();
            return target.Length > 1 && target[0] == '#' && RuleSupport.HasIdOrName(document, target.Substring(1));
        }
    }

    /// <summary>WCAG 2.4.1: a link that points inside the page must reach an element that exists.</summary>
    internal sealed class SkipLinkTargetRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal SkipLinkTargetRule()
            : base(
                "skip-link-target",
                new[] { "2.4.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Point the in-page link at an id that exists, for example href=\"#main\" on an element with id=\"main\".",
                "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks")
        {
        }

        /// <summary>Reports every in-page link whose target id no element carries.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per broken in-page link.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                string? href = link.GetAttribute("href");
                if (href == null)
                {
                    continue;
                }

                string target = href.Trim();
                if (target.Length < 2 || target[0] != '#')
                {
                    continue;
                }

                string id = target.Substring(1);
                if (RuleSupport.HasIdOrName(document, id))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This link points at \"" + target + "\", but no element on the page has that id, so the link does nothing."));
            }

            return findings;
        }
    }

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

    /// <summary>WCAG 3.2.6: a help mechanism that one page offers must be on the other pages too.</summary>
    internal sealed class ConsistentHelpSiteRule : ISiteRule
    {
        /// <summary>The words and href prefixes that mark a help mechanism.</summary>
        private static readonly string[] HelpWords = { "help", "contact", "support", "faq", "mailto:", "tel:" };

        /// <summary>Creates the rule.</summary>
        internal ConsistentHelpSiteRule()
        {
            Rule = new A11yRule(
                "consistent-help",
                new[] { "3.2.6" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Put the help or contact link in the same place, in the same order, on every page.",
                Uri.UriSchemeHttps + "://www.w3.org/WAI/WCAG22/Understanding/consistent-help");
        }

        /// <summary>The rule's metadata.</summary>
        public A11yRule Rule { get; }

        /// <summary>Reports the pages that lack a help mechanism when another page has one.</summary>
        /// <param name="pages">Every audited page with its parsed document.</param>
        /// <returns>One finding per page without help, or one needs-review finding for a site with no help at all.</returns>
        public IReadOnlyList<A11yFinding> Evaluate(IReadOnlyList<(PageContext Context, HtmlDocument Document)> pages)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            if (pages.Count == 0)
            {
                return findings;
            }

            int withHelp = 0;
            for (int i = 0; i < pages.Count; i++)
            {
                if (FindHelpMechanism(pages[i].Document) != null)
                {
                    withHelp++;
                }
            }

            if (withHelp == 0)
            {
                findings.Add(RuleSupport.Review(
                    Rule,
                    pages[0].Context,
                    FirstLinkOrRoot(pages[0].Document),
                    "No page of this site offers a help or contact link. WCAG 3.2.6 applies when a site does, so check whether one is needed."));
                return findings;
            }

            if (pages.Count == 1)
            {
                findings.Add(RuleSupport.Review(
                    Rule,
                    pages[0].Context,
                    FirstLinkOrRoot(pages[0].Document),
                    "The site has one page, so the same help on every page cannot be checked. Add the help link to the shared template."));
                return findings;
            }

            for (int i = 0; i < pages.Count; i++)
            {
                if (FindHelpMechanism(pages[i].Document) != null)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    pages[i].Document,
                    pages[i].Context,
                    FirstLinkOrRoot(pages[i].Document),
                    "Other pages of this site offer a help or contact link and this page does not. Add the same help link in the same place."));
            }

            return findings;
        }

        /// <summary>Finds the first link whose name or href names a help mechanism.</summary>
        /// <param name="document">The page to read.</param>
        /// <returns>The help link, or null when the page has none.</returns>
        private static HtmlElement? FindHelpMechanism(HtmlDocument document)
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

                string? href = element.GetAttribute("href");
                if (href != null)
                {
                    label += " " + href.Trim().ToLowerInvariant();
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
