// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One rule that tests a single page. A rule reads the parsed document, never the network, so it is deterministic
    /// and offline; <see cref="A11yEngine.EvaluatePage"/> runs every registered page rule.
    /// </summary>
    public interface IA11yRule
    {
        /// <summary>The rule's id, WCAG criteria, level, impact, help text and help URL.</summary>
        A11yRule Rule { get; }

        /// <summary>Evaluates the rule on one page.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page URL and whether the body was truncated.</param>
        /// <returns>One finding per failing element, in document order. Never null; empty when the rule passes.</returns>
        IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context);
    }
}
