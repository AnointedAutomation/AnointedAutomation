// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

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
                WcagLinks.Understanding + "consistent-help");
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
