// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// The three fixed sites the report tests read: one with no findings, one with a finding of each impact, and one
    /// with only needs-review items. Every value is fixed, so the snapshots and the assertions never depend on a clock,
    /// a network or a culture.
    /// </summary>
    internal static class ReportTestSites
    {
        /// <summary>The injected date every report in these tests says it was checked on.</summary>
        internal static readonly DateOnly GeneratedOn = new DateOnly(2026, 12, 10);

        /// <summary>The site URL every test site uses.</summary>
        internal const string SiteUrl = "https://example.com/";

        /// <summary>Builds a site with two pages and no findings at all.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult Clean()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[0]),
                Page("https://example.com/about", new A11yFinding[0])
            });
        }

        /// <summary>Builds a site with one finding of each impact on one page and a clean second page.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult EachImpact()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Finding("img-alt", A11yImpact.Critical, "html > body > main > img:nth-of-type(1)", "<img src=\"team.jpg\">", "Give the image a short alt text.", 12, null, "Our team"),
                    Finding("form-label", A11yImpact.Serious, "html > body > main > form:nth-of-type(1) > input:nth-of-type(1)", "<input type=\"email\" name=\"email\">", "Give the form field a label.", 20, null, "Sign up"),
                    Finding("heading-order", A11yImpact.Moderate, "html > body > main > h4:nth-of-type(1)", "<h4>Directions</h4>", "Do not skip a heading level.", 30, "Directions", null),
                    Finding("link-in-text-block", A11yImpact.Minor, "html > body > main > p:nth-of-type(2) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 40, "Give", null)
                }),
                Page("https://example.com/about", new A11yFinding[0])
            });
        }

        /// <summary>Builds a site whose only page has two needs-review items and no failure.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult OnlyNeedsReview()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Review("img-alt", A11yImpact.Serious, "html > body > main > img:nth-of-type(1)", "<img src=\"{{ photo }}\">", "Check the alt text of this image.", 12),
                    Review("aria-hidden-focusable", A11yImpact.Moderate, "html > body > div:nth-of-type(1)", "<div aria-hidden=\"true\">", "Check whether this part can be reached with the keyboard.", 18)
                })
            });
        }

        /// <summary>Builds a site with two failed findings that share a score, to prove the tie order by rule id.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult TiedFixes()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Finding("aria-valid-attr", A11yImpact.Serious, "html > body > div:nth-of-type(1)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 10),
                    Finding("aria-valid-attr", A11yImpact.Serious, "html > body > div:nth-of-type(2)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 12),
                    Finding("aria-valid-attr", A11yImpact.Serious, "html > body > div:nth-of-type(3)", "<div aria-bogus=\"1\">", "Fix the attribute name.", 14),
                    Finding("area-alt", A11yImpact.Serious, "html > body > map:nth-of-type(1) > area:nth-of-type(1)", "<area href=\"/a\">", "Give the area an alt text.", 20)
                })
            });
        }

        /// <summary>Builds a site with one minor problem, so the verdict uses its singular form.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult OneMinor()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Finding("link-in-text-block", A11yImpact.Minor, "html > body > main > p:nth-of-type(1) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 8, "Give", null)
                })
            });
        }

        /// <summary>
        /// Builds a site with one finding whose place comes from the element text, one from the heading above it and one
        /// from the snippet alone, so the place test covers all three branches.
        /// </summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult WhereOrder()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Finding("link-in-text-block", A11yImpact.Minor, "html > body > main > p:nth-of-type(1) > a:nth-of-type(1)", "<a href=\"/give\">Give</a>", "Make the link stand out from the text.", 8, "Give", "Ways to give"),
                    Finding("img-alt", A11yImpact.Critical, "html > body > main > img:nth-of-type(1)", "<img src=\"team.jpg\">", "Give the image a short alt text.", 12, null, "Our team"),
                    Finding("form-label", A11yImpact.Serious, "html > body > main > form:nth-of-type(1) > input:nth-of-type(1)", "<input type=\"email\" name=\"email\">", "Give the form field a label.", 20)
                })
            });
        }

        /// <summary>Builds a site whose page snippet carries a script tag, so the escaping test has real user text.</summary>
        /// <returns>The site result.</returns>
        internal static A11ySiteResult ScriptInSnippet()
        {
            return Site(new A11yPageResult[]
            {
                Page("https://example.com/", new A11yFinding[]
                {
                    Finding("link-name", A11yImpact.Serious, "html > body > main > a:nth-of-type(1)", "<a href=\"/x\"><script>alert(1)</script></a>", "Give the link a text.", 9)
                })
            });
        }

        /// <summary>Wraps pages in a site result with no site findings and no skipped pages.</summary>
        /// <param name="pages">The audited pages.</param>
        /// <returns>The site result.</returns>
        private static A11ySiteResult Site(IReadOnlyList<A11yPageResult> pages)
        {
            return new A11ySiteResult(SiteUrl, pages, new A11yFinding[0], 0, 0);
        }

        /// <summary>Builds one page result with a 200 answer and no failure.</summary>
        /// <param name="url">The page URL.</param>
        /// <param name="findings">The findings of the page.</param>
        /// <returns>The page result.</returns>
        private static A11yPageResult Page(string url, IReadOnlyList<A11yFinding> findings)
        {
            return new A11yPageResult(url, url, 200, "text/html", 1024, false, null, findings);
        }

        /// <summary>Builds one failed finding.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="impact">The impact of the finding.</param>
        /// <param name="path">The selector path.</param>
        /// <param name="snippet">The element snippet, not escaped yet.</param>
        /// <param name="message">The rule message.</param>
        /// <param name="line">The 1-based source line.</param>
        /// <param name="elementText">The element's own visible text, or null when it has none.</param>
        /// <param name="headingText">The text of the nearest heading before the element, or null when there is none.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(
            string ruleId,
            A11yImpact impact,
            string path,
            string snippet,
            string message,
            int line,
            string? elementText = null,
            string? headingText = null)
        {
            return new A11yFinding(ruleId, A11yStatus.Failed, impact, SiteUrl, path, snippet, message, line, 1, A11ySource.Native, elementText, headingText);
        }

        /// <summary>Builds one needs-review finding.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="impact">The impact of the finding.</param>
        /// <param name="path">The selector path.</param>
        /// <param name="snippet">The element snippet, not escaped yet.</param>
        /// <param name="message">The rule message.</param>
        /// <param name="line">The 1-based source line.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Review(
            string ruleId,
            A11yImpact impact,
            string path,
            string snippet,
            string message,
            int line)
        {
            return new A11yFinding(ruleId, A11yStatus.NeedsReview, impact, SiteUrl, path, snippet, message, line, 1, A11ySource.Native);
        }
    }
}
