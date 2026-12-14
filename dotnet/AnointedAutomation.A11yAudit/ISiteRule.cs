// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One rule that compares pages of a site, such as a help link that must be in the same place on every page. A site
    /// rule reads the parsed documents, never the network; <see cref="A11yEngine.EvaluateSite"/> runs every registered
    /// site rule.
    /// </summary>
    public interface ISiteRule
    {
        /// <summary>The rule's id, WCAG criteria, level, impact, help text and help URL.</summary>
        A11yRule Rule { get; }

        /// <summary>Evaluates the rule over a whole site.</summary>
        /// <param name="pages">Every audited page, in crawl order, with its parsed document.</param>
        /// <returns>One finding per affected page or element. Never null; empty when the rule passes.</returns>
        IReadOnlyList<A11yFinding> Evaluate(IReadOnlyList<(PageContext Context, HtmlDocument Document)> pages);
    }
}
