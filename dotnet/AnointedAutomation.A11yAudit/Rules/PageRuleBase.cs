// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>
    /// The base of every page rule: it holds the rule's id, criteria, level, impact and help, so a rule class only
    /// writes <see cref="Evaluate"/> and cannot forget to declare a criterion.
    /// </summary>
    internal abstract class PageRuleBase : IA11yRule
    {
        /// <summary>Creates a page rule.</summary>
        /// <param name="id">The stable kebab-case id.</param>
        /// <param name="criteria">The WCAG 2.2 success criteria.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="impact">How much a failure blocks a person.</param>
        /// <param name="help">Plain-language explanation and fix.</param>
        /// <param name="helpUrl">The W3C Understanding page.</param>
        protected PageRuleBase(
            string id,
            IReadOnlyList<string> criteria,
            A11yLevel level,
            A11yImpact impact,
            string help,
            string helpUrl)
        {
            Rule = new A11yRule(id, criteria, level, impact, help, helpUrl);
        }

        /// <summary>The rule's metadata.</summary>
        public A11yRule Rule { get; }

        /// <summary>Evaluates the rule on one page.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page URL and truncation flag.</param>
        /// <returns>One finding per failing element, in document order.</returns>
        public abstract IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context);

        /// <summary>Finds every element of a tag, skipping hidden ones.</summary>
        /// <param name="document">The page to read.</param>
        /// <param name="tagName">The lower-case tag name.</param>
        /// <returns>The visible elements, in document order.</returns>
        protected static List<HtmlElement> Elements(HtmlDocument document, string tagName)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            List<HtmlElement> found = new List<HtmlElement>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (string.Equals(element.TagName, tagName, StringComparison.Ordinal) && !RuleSupport.IsHidden(element))
                {
                    found.Add(element);
                }
            }

            return found;
        }
    }
}
