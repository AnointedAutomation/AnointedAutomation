// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Turns one site result into the plain-language report a content owner can act on: a verdict, the counts by
    /// impact in plain words, the top five fixes ranked by how many people are hit and how easy the fix is, then each
    /// page with what is wrong, where, who it hurts and how to fix it in a CMS, and what the tool could not check.
    /// It reads the site result only, so the same site and date always give the same report.
    /// </summary>
    public static class A11yReportBuilder
    {

        /// <summary>The prefix of the one line that lists the pages with no findings.</summary>
        internal const string CleanPagesPrefix = "No problems found on: ";

        /// <summary>The sentence a page with only needs-review items shows.</summary>
        internal const string NeedsReviewOnlyPage = "No problem we can test for on this page. A person should also look at the items under What this tool cannot check.";

        /// <summary>The label before the place of a finding.</summary>
        internal const string WhereLabel = "Where: ";
        /// <summary>The plain word for each impact, most severe first.</summary>
        private static readonly A11yImpact[] ImpactOrder = new A11yImpact[]
        {
            A11yImpact.Critical,
            A11yImpact.Serious,
            A11yImpact.Moderate,
            A11yImpact.Minor
        };

        /// <summary>The plain word of each impact.</summary>
        private static readonly string[] ImpactWords = new string[]
        {
            "Urgent",
            "Important",
            "Should fix",
            "Nice to fix"
        };

        /// <summary>Builds the report for one site.</summary>
        /// <param name="site">The audited site. Not null.</param>
        /// <param name="generatedOn">The date the report says it was checked on. The caller supplies it, so a test is deterministic.</param>
        /// <returns>The report content, which the renderers format.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static A11yReport Build(A11ySiteResult site, DateOnly generatedOn)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            List<A11yReport.ImpactCount> counts = CountByImpact(site);
            List<A11yReport.TopFix> topFixes = TopFixes(site);
            List<string> cleanPages = new List<string>();
            List<A11yReport.PageSection> pages = PageSections(site, cleanPages);

            return new A11yReport(
                site.SiteUrl,
                Verdict(site),
                generatedOn,
                counts.AsReadOnly(),
                topFixes.AsReadOnly(),
                pages.AsReadOnly(),
                new A11yReport.Remainder(cleanPages.AsReadOnly(), CannotCheck(site).AsReadOnly()));
        }

        /// <summary>
        /// Lists every fixed sentence the report uses, so the reading-level test scores the templates as well as the
        /// per-rule text. A sentence with a value in it is listed with a sample value.
        /// </summary>
        /// <returns>The fixed sentences, in report order.</returns>
        internal static IReadOnlyList<string> TemplateSentences()
        {
            return Array.AsReadOnly(new string[]
            {
                "We checked 12 pages and found no problems we can test for. A person should still check the items listed under What this tool cannot check.",
                "Your site has 12 problems that make it hard for some visitors to use; 3 are urgent.",
                "Your site has 1 problem that makes it hard for some visitors to use; 1 is urgent.",
                "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.",
                "Your site has 12 problems that make it hard for some visitors to use; none of them are urgent.",
                "4 more need a person to look at them.",
                "1 more needs a person to look at it.",
                NeedsReviewOnlyPage,
                "3 places need a person to check them.",
                "1 place needs a person to check it.",
                "We could not read this page.",
                "Part of this page was too long to read.",
                "We did not check 3 pages because the site is large.",
                "We did not check 1 page because the site is large.",
                "We did not check 3 pages because the robot rule file says no.",
                "We did not check 1 page because the robot rule file says no.",
                "Colors and contrast: we cannot see the page, so a person must check each text color against its background.",
                "Keyboard use: we cannot send key presses, so a person must tab through each page.",
                "Focus and motion: a browser is needed to see where the focus goes and how things move.",
                "Video and audio: a person must check the captions and the transcripts."
            });
        }

        /// <summary>Adds the findings of one status to the groups.</summary>
        /// <param name="findings">The findings to read.</param>
        /// <param name="status">The status to keep.</param>
        /// <param name="groups">The groups in first-seen order.</param>
        /// <param name="byId">The groups by rule id.</param>
        private static void Add(
            IReadOnlyList<A11yFinding> findings,
            A11yStatus status,
            List<FixGroup> groups,
            Dictionary<string, FixGroup> byId)
        {
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                if (finding.status != status)
                {
                    continue;
                }

                FixGroup? group;
                if (byId.TryGetValue(finding.RuleId, out group))
                {
                    group.AddFinding(finding);
                    continue;
                }

                FixGroup created = new FixGroup(finding);
                byId.Add(finding.RuleId, created);
                groups.Add(created);
            }
        }

        /// <summary>
        /// Builds the "What this tool cannot check" list: the needs-review findings grouped by rule, the pages the crawl
        /// could not read or cut short, the pages it left out, then the checks that always need a person or a browser.
        /// </summary>
        /// <param name="site">The audited site.</param>
        /// <returns>The items, in report order.</returns>
        private static List<A11yReport.CannotCheckItem> CannotCheck(A11ySiteResult site)
        {
            List<A11yReport.CannotCheckItem> items = new List<A11yReport.CannotCheckItem>();

            List<FixGroup> review = GroupNeedsReview(site);
            review.Sort(CompareGroups);
            for (int i = 0; i < review.Count; i++)
            {
                RulePlainText.PlainText text = RulePlainText.Get(review[i].RuleId, review[i].Message);
                string count = review[i].occurrences == 1
                    ? "1 place needs a person to check it: "
                    : review[i].occurrences + " places need a person to check them: ";
                items.Add(new A11yReport.CannotCheckItem(count + text.WhatIsWrong));
            }

            for (int i = 0; i < site.Pages.Count; i++)
            {
                A11yPageResult page = site.Pages[i];
                if (!string.IsNullOrWhiteSpace(page.Failure))
                {
                    items.Add(new A11yReport.CannotCheckItem("We could not read this page. " + page.Url));
                }
                else if (page.truncated)
                {
                    items.Add(new A11yReport.CannotCheckItem("Part of this page was too long to read. " + page.Url));
                }
            }

            if (site.pagesSkippedByCap == 1)
            {
                items.Add(new A11yReport.CannotCheckItem("We did not check 1 page because the site is large."));
            }
            else if (site.pagesSkippedByCap > 1)
            {
                items.Add(new A11yReport.CannotCheckItem(
                    "We did not check " + site.pagesSkippedByCap + " pages because the site is large."));
            }

            if (site.pagesSkippedByRobots == 1)
            {
                items.Add(new A11yReport.CannotCheckItem("We did not check 1 page because the robot rule file says no."));
            }
            else if (site.pagesSkippedByRobots > 1)
            {
                items.Add(new A11yReport.CannotCheckItem(
                    "We did not check " + site.pagesSkippedByRobots + " pages because the robot rule file says no."));
            }

            // Criteria that no static check can decide: they need a person or a browser. #853's WcagCoverage will supply
            // these rows with their criterion numbers when it lands; until then the plain sentences stand on their own.
            items.Add(new A11yReport.CannotCheckItem(
                "Colors and contrast: we cannot see the page, so a person must check each text color against its background."));
            items.Add(new A11yReport.CannotCheckItem(
                "Keyboard use: we cannot send key presses, so a person must tab through each page."));
            items.Add(new A11yReport.CannotCheckItem(
                "Focus and motion: a browser is needed to see where the focus goes and how things move."));
            items.Add(new A11yReport.CannotCheckItem(
                "Video and audio: a person must check the captions and the transcripts."));

            return items;
        }

        /// <summary>Orders the groups by score, highest first, then by rule id ordinal.</summary>
        /// <param name="left">The first group.</param>
        /// <param name="right">The second group.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareGroups(FixGroup left, FixGroup right)
        {
            int byScore = right.Score.CompareTo(left.Score);
            if (byScore != 0)
            {
                return byScore;
            }

            return string.CompareOrdinal(left.RuleId, right.RuleId);
        }

        /// <summary>Collapses every whitespace run of a text to one space and trims the ends.</summary>
        /// <param name="text">The text to condense. Not null.</param>
        /// <returns>The one-line text.</returns>
        private static string Condense(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder(text.Length);
            bool pendingSpace = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\f')
                {
                    if (builder.Length > 0)
                    {
                        pendingSpace = true;
                    }
                    continue;
                }

                if (pendingSpace)
                {
                    builder.Append(' ');
                    pendingSpace = false;
                }
                builder.Append(c);
            }

            return builder.ToString();
        }

        /// <summary>Counts the failed findings by impact, most severe first, with the plain word of each impact.</summary>
        /// <param name="site">The audited site.</param>
        /// <returns>Four counts, one per impact, zeros included, so the table never changes shape.</returns>
        private static List<A11yReport.ImpactCount> CountByImpact(A11ySiteResult site)
        {
            List<A11yReport.ImpactCount> counts = new List<A11yReport.ImpactCount>(ImpactOrder.Length);
            for (int i = 0; i < ImpactOrder.Length; i++)
            {
                int count;
                if (!site.FailedByImpact.TryGetValue(ImpactOrder[i], out count))
                {
                    count = 0;
                }

                counts.Add(new A11yReport.ImpactCount(ImpactWords[i], count));
            }

            return counts;
        }

        /// <summary>
        /// Writes the technical line of a finding: the rule id, its WCAG criteria and level, and the selector path. A
        /// rule the registry does not hold (an imported result) gets the id and the selector alone.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <returns>The developer line, without its label.</returns>
        private static string DeveloperLine(A11yFinding finding)
        {
            A11yRule? rule = FindRule(finding.RuleId);
            if (rule == null)
            {
                return finding.RuleId + ", " + finding.Path;
            }

            return finding.RuleId + ", WCAG " + string.Join(", ", rule.Criteria) + " (" + rule.level + "), " + finding.Path;
        }

        /// <summary>Counts every failed finding on the site.</summary>
        /// <param name="site">The audited site.</param>
        /// <returns>The count.</returns>
        private static int FailedCount(A11ySiteResult site)
        {
            int total = 0;
            for (int i = 0; i < ImpactOrder.Length; i++)
            {
                total += FailedWithImpact(site, ImpactOrder[i]);
            }

            return total;
        }

        /// <summary>Counts the failed findings of one impact.</summary>
        /// <param name="site">The audited site.</param>
        /// <param name="impact">The impact to count.</param>
        /// <returns>The count, or 0 when the impact has none.</returns>
        private static int FailedWithImpact(A11ySiteResult site, A11yImpact impact)
        {
            int count;
            if (!site.FailedByImpact.TryGetValue(impact, out count))
            {
                return 0;
            }

            return count;
        }

        /// <summary>Finds a registered rule, or null when the id is not a native rule.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The rule, or null.</returns>
        private static A11yRule? FindRule(string ruleId)
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Id, ruleId, StringComparison.Ordinal))
                {
                    return rules[i];
                }
            }

            return null;
        }

        /// <summary>Groups the failed findings by rule id, over the pages and the site findings.</summary>
        /// <param name="site">The audited site.</param>
        /// <returns>One group per rule id, in first-seen order.</returns>
        private static List<FixGroup> GroupFailed(A11ySiteResult site)
        {
            List<FixGroup> groups = new List<FixGroup>();
            Dictionary<string, FixGroup> byId = new Dictionary<string, FixGroup>(StringComparer.Ordinal);

            for (int i = 0; i < site.Pages.Count; i++)
            {
                Add(site.Pages[i].Findings, A11yStatus.Failed, groups, byId);
            }
            Add(site.SiteFindings, A11yStatus.Failed, groups, byId);

            return groups;
        }

        /// <summary>Groups the needs-review findings by rule id, over the pages and the site findings.</summary>
        /// <param name="site">The audited site.</param>
        /// <returns>One group per rule id, in first-seen order.</returns>
        private static List<FixGroup> GroupNeedsReview(A11ySiteResult site)
        {
            List<FixGroup> groups = new List<FixGroup>();
            Dictionary<string, FixGroup> byId = new Dictionary<string, FixGroup>(StringComparer.Ordinal);

            for (int i = 0; i < site.Pages.Count; i++)
            {
                Add(site.Pages[i].Findings, A11yStatus.NeedsReview, groups, byId);
            }
            Add(site.SiteFindings, A11yStatus.NeedsReview, groups, byId);

            return groups;
        }

        /// <summary>Builds the page sections, in crawl order, and collects the pages with no findings at all.</summary>
        /// <param name="site">The audited site.</param>
        /// <param name="cleanPages">Receives the URLs of the pages with no findings and no failure.</param>
        /// <returns>The pages that have a finding, in crawl order.</returns>
        private static List<A11yReport.PageSection> PageSections(A11ySiteResult site, List<string> cleanPages)
        {
            List<A11yReport.PageSection> sections = new List<A11yReport.PageSection>();
            for (int i = 0; i < site.Pages.Count; i++)
            {
                A11yPageResult page = site.Pages[i];
                if (!string.IsNullOrWhiteSpace(page.Failure))
                {
                    continue;
                }

                List<A11yReport.ReportItem> items = new List<A11yReport.ReportItem>();
                bool needsReview = false;
                for (int f = 0; f < page.Findings.Count; f++)
                {
                    A11yFinding finding = page.Findings[f];
                    if (finding.status == A11yStatus.Failed)
                    {
                        items.Add(ReportItem(finding));
                    }
                    else if (finding.status == A11yStatus.NeedsReview)
                    {
                        needsReview = true;
                    }
                }

                if (items.Count == 0 && !needsReview)
                {
                    cleanPages.Add(page.Url);
                    continue;
                }

                sections.Add(new A11yReport.PageSection(page.Url, items.AsReadOnly()));
            }

            return sections;
        }

        /// <summary>Writes the page count of the verdict in words a person reads.</summary>
        /// <param name="pages">The page count.</param>
        /// <returns><c>1 page</c> or <c>3 pages</c>.</returns>
        private static string PageWord(int pages)
        {
            return pages == 1 ? "1 page" : pages + " pages";
        }

        /// <summary>Turns one failed finding into the words a content owner reads, then the developer line.</summary>
        /// <param name="finding">The failed finding.</param>
        /// <returns>The report item.</returns>
        private static A11yReport.ReportItem ReportItem(A11yFinding finding)
        {
            RulePlainText.PlainText text = RulePlainText.Get(finding.RuleId, finding.Message);
            return new A11yReport.ReportItem(
                text.WhatIsWrong,
                Where(finding),
                text.WhyItMatters,
                text.HowToFix,
                DeveloperLine(finding));
        }

        /// <summary>Writes the top five fixes, best first.</summary>
        /// <param name="site">The audited site.</param>
        /// <returns>Up to five fixes; empty when nothing failed.</returns>
        private static List<A11yReport.TopFix> TopFixes(A11ySiteResult site)
        {
            List<FixGroup> groups = GroupFailed(site);
            groups.Sort(CompareGroups);

            List<A11yReport.TopFix> fixes = new List<A11yReport.TopFix>();
            int take = groups.Count < 5 ? groups.Count : 5;
            for (int i = 0; i < take; i++)
            {
                RulePlainText.PlainText text = RulePlainText.Get(groups[i].RuleId, groups[i].Message);
                fixes.Add(new A11yReport.TopFix(groups[i].RuleId, text.WhatIsWrong, groups[i].occurrences, text.HowToFix));
            }

            return fixes;
        }

        /// <summary>
        /// Writes the one-paragraph verdict: how many problems make the site hard to use, how many are urgent, and how
        /// many items a person still has to look at.
        /// </summary>
        /// <param name="site">The audited site.</param>
        /// <returns>The verdict, one or two sentences.</returns>
        private static string Verdict(A11ySiteResult site)
        {
            int failed = FailedCount(site);
            int urgent = FailedWithImpact(site, A11yImpact.Critical) + FailedWithImpact(site, A11yImpact.Serious);

            string verdict;
            if (failed == 0)
            {
                verdict = "We checked " + PageWord(site.pagesAudited)
                    + " and found no problems we can test for. A person should still check the items listed under What this tool cannot check.";
            }
            else if (failed == 1)
            {
                verdict = urgent == 1
                    ? "Your site has 1 problem that makes it hard for some visitors to use; 1 is urgent."
                    : "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.";
            }
            else if (urgent == 0)
            {
                verdict = "Your site has " + failed
                    + " problems that make it hard for some visitors to use; none of them are urgent.";
            }
            else
            {
                verdict = "Your site has " + failed + " problems that make it hard for some visitors to use; "
                    + urgent + (urgent == 1 ? " is urgent." : " are urgent.");
            }

            int needsReview = site.needsReviewCount;
            if (needsReview == 1)
            {
                verdict = verdict + " 1 more needs a person to look at it.";
            }
            else if (needsReview > 1)
            {
                verdict = verdict + " " + needsReview + " more need a person to look at them.";
            }

            return verdict;
        }

        /// <summary>
        /// Writes the place of a finding the way a content owner finds it: the element's own words first, then the words of
        /// the heading above it, and only the element's HTML when the page gives no words.
        /// </summary>
        /// <param name="finding">The failed finding.</param>
        /// <returns>The place, with its label.</returns>
        private static string Where(A11yFinding finding)
        {
            if (!string.IsNullOrWhiteSpace(finding.ElementText))
            {
                return WhereLabel + Condense(finding.ElementText);
            }

            if (!string.IsNullOrWhiteSpace(finding.HeadingText))
            {
                return WhereLabel + Condense(finding.HeadingText);
            }

            return WhereLabel + Condense(WebUtility.HtmlDecode(finding.Snippet));
        }

        /// <summary>Groups the findings of one rule and scores the group for the top fixes.</summary>
        private sealed class FixGroup
        {
            private A11yImpact _impact;

            /// <summary>Creates a group from its first finding.</summary>
            /// <param name="finding">The first finding of the group.</param>
            internal FixGroup(A11yFinding finding)
            {
                RuleId = finding.RuleId;
                Message = finding.Message;
                _impact = finding.impact;
                occurrences = 1;
            }

            /// <summary>The message of the first finding, the fallback text when the rule has no plain-language row.</summary>
            internal string Message { get; }

            /// <summary>How many findings the group holds.</summary>
            internal int occurrences { get; private set; }

            /// <summary>The rule id the group shares.</summary>
            internal string RuleId { get; }

            /// <summary>
            /// The rank of the group: the impact weight (Critical 4, Serious 3, Moderate 2, Minor 1) times the number of
            /// places, divided by the ease number (Easy 1, Medium 2, Hard 3), so many easy fixes come first.
            /// </summary>
            internal double Score
            {
                get
                {
                    RulePlainText.PlainText text = RulePlainText.Get(RuleId, Message);
                    return (double)(ImpactWeight(_impact) * occurrences) / (int)text.ease;
                }
            }

            /// <summary>Adds one more finding, keeping the most severe impact of the group.</summary>
            /// <param name="finding">The finding to add.</param>
            internal void AddFinding(A11yFinding finding)
            {
                occurrences++;
                if (finding.impact > _impact)
                {
                    _impact = finding.impact;
                }
            }

            /// <summary>The weight of an impact in the score.</summary>
            /// <param name="impact">The impact.</param>
            /// <returns>4, 3, 2 or 1.</returns>
            private static int ImpactWeight(A11yImpact impact)
            {
                switch (impact)
                {
                    case A11yImpact.Critical:
                        return 4;
                    case A11yImpact.Serious:
                        return 3;
                    case A11yImpact.Moderate:
                        return 2;
                    default:
                        return 1;
                }
            }
        }
    }
}
