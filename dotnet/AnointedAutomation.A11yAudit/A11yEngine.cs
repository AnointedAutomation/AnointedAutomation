// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Runs the registered rules on one page or on a whole site and returns the findings in a stable order: document
    /// order, then rule id ordinal. The engine parses the HTML itself and never touches the network, so the same bytes
    /// always give the same findings.
    /// </summary>
    public static class A11yEngine
    {
        /// <summary>Evaluates every page rule on one page.</summary>
        /// <param name="html">The page HTML.</param>
        /// <param name="context">The page URL and whether the body was truncated.</param>
        /// <returns>The findings in document order, then rule id. Empty when the page passes every rule.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="html"/> or <paramref name="context"/> is null.</exception>
        public static IReadOnlyList<A11yFinding> EvaluatePage(string html, PageContext context)
        {
            if (html == null)
            {
                throw new ArgumentNullException(nameof(html));
            }
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            HtmlDocument document = HtmlDocument.Parse(html);
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < RuleRegistry.PageRules.Count; i++)
            {
                IA11yRule rule = RuleRegistry.PageRules[i];
                IReadOnlyList<A11yFinding> ruleFindings = rule.Evaluate(document, context);
                if (ruleFindings == null)
                {
                    throw new InvalidOperationException("The rule '" + rule.Rule.Id + "' returned no findings list.");
                }
                findings.AddRange(ruleFindings);
            }

            return Sorted(findings);
        }

        /// <summary>Evaluates every site rule over a whole site.</summary>
        /// <param name="pages">Every audited page, in crawl order.</param>
        /// <returns>The findings in document order, then rule id. Empty when the site passes every site rule.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pages"/> is null.</exception>
        public static IReadOnlyList<A11yFinding> EvaluateSite(IReadOnlyList<(PageContext Context, string Html)> pages)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            List<(PageContext Context, HtmlDocument Document)> parsed =
                new List<(PageContext Context, HtmlDocument Document)>(pages.Count);
            for (int i = 0; i < pages.Count; i++)
            {
                if (pages[i].Context == null)
                {
                    throw new ArgumentException("A page entry needs a page context.", nameof(pages));
                }
                if (pages[i].Html == null)
                {
                    throw new ArgumentException("A page entry needs its HTML.", nameof(pages));
                }

                parsed.Add((pages[i].Context, HtmlDocument.Parse(pages[i].Html)));
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < RuleRegistry.SiteRules.Count; i++)
            {
                ISiteRule rule = RuleRegistry.SiteRules[i];
                IReadOnlyList<A11yFinding> ruleFindings = rule.Evaluate(parsed.AsReadOnly());
                if (ruleFindings == null)
                {
                    throw new InvalidOperationException("The rule '" + rule.Rule.Id + "' returned no findings list.");
                }
                findings.AddRange(ruleFindings);
            }

            return Sorted(findings);
        }

        /// <summary>
        /// Copies the findings in their stable order: source line, then column, then rule id ordinal, so a report reads
        /// top to bottom of the page and two findings on one element always read in the same order.
        /// </summary>
        /// <param name="findings">The findings to order.</param>
        /// <returns>The ordered findings, read-only.</returns>
        private static IReadOnlyList<A11yFinding> Sorted(List<A11yFinding> findings)
        {
            findings.Sort(CompareFindings);
            return findings.AsReadOnly();
        }

        /// <summary>Orders findings by line, then column, then rule id.</summary>
        /// <param name="left">The first finding.</param>
        /// <param name="right">The second finding.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareFindings(A11yFinding left, A11yFinding right)
        {
            int byLine = left.line.CompareTo(right.line);
            if (byLine != 0)
            {
                return byLine;
            }

            int byColumn = left.column.CompareTo(right.column);
            if (byColumn != 0)
            {
                return byColumn;
            }

            return string.CompareOrdinal(left.RuleId, right.RuleId);
        }
    }
}
