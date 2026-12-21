// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The plain-language report of one site, as content and not as text: a verdict, the counts by impact, the top five
    /// fixes, the problems per page, the pages that have none and what the tool cannot check. The renderers
    /// (<see cref="A11yReportRenderer"/>) turn this one model into HTML, Markdown or plain text, so the three formats
    /// cannot disagree. Every member is a finished sentence or a finished string, already safe to show a person.
    /// </summary>
    public sealed class A11yReport
    {
        private readonly List<CannotCheckItem> _cannotCheck;
        private readonly List<string> _cleanPages;
        private readonly List<ImpactCount> _counts;
        private readonly List<PageSection> _pages;
        private readonly List<TopFix> _topFixes;

        /// <summary>Creates a report with the detailed and clean pages grouped together.</summary>
        public A11yReport(string siteUrl, string verdict, DateOnly generatedOn, IReadOnlyList<ImpactCount> counts,
            IReadOnlyList<TopFix> topFixes, (IReadOnlyList<PageSection> Detailed, IReadOnlyList<string> Clean) pages,
            IReadOnlyList<CannotCheckItem> cannotCheck)
            : this(siteUrl, verdict, generatedOn, counts, topFixes, pages.Detailed, pages.Clean, cannotCheck)
        {
        }

        /// <summary>Creates a report.</summary>
        /// <param name="siteUrl">The site the report is about. Not null or blank.</param>
        /// <param name="verdict">The one-paragraph verdict. Not null or blank.</param>
        /// <param name="generatedOn">The date the report says it was checked on. Injected, never read from the clock.</param>
        /// <param name="counts">The failed counts by impact, most severe first. Not null; may be empty.</param>
        /// <param name="topFixes">Up to five fixes, best first. Not null; may be empty.</param>
        /// <param name="pages">The pages with findings, in crawl order. Not null; may be empty.</param>
        /// <param name="cleanPages">The URLs of the pages with no findings, in crawl order. Not null; may be empty.</param>
        /// <param name="cannotCheck">What the tool cannot check, in report order. Not null; may be empty.</param>
        /// <exception cref="ArgumentException">
        /// The site URL or the verdict is blank, or a list is null.
        /// </exception>
        [System.Text.Json.Serialization.JsonConstructor]
        public A11yReport(
            string siteUrl,
            string verdict,
            DateOnly generatedOn,
            IReadOnlyList<ImpactCount> counts,
            IReadOnlyList<TopFix> topFixes,
            IReadOnlyList<PageSection> pages,
            IReadOnlyList<string> cleanPages,
            IReadOnlyList<CannotCheckItem> cannotCheck)
        {
            if (string.IsNullOrWhiteSpace(siteUrl))
            {
                throw new ArgumentException("A report needs the site URL.", nameof(siteUrl));
            }
            if (string.IsNullOrWhiteSpace(verdict))
            {
                throw new ArgumentException("A report needs a verdict sentence.", nameof(verdict));
            }
            if (counts == null)
            {
                throw new ArgumentException("A report needs a counts list; use an empty one for none.", nameof(counts));
            }
            if (topFixes == null)
            {
                throw new ArgumentException("A report needs a top fixes list; use an empty one for none.", nameof(topFixes));
            }
            if (pages == null)
            {
                throw new ArgumentException("A report needs a page list; use an empty one for none.", nameof(pages));
            }
            if (cleanPages == null)
            {
                throw new ArgumentException("A report needs a clean page list; use an empty one for none.", nameof(cleanPages));
            }
            if (cannotCheck == null)
            {
                throw new ArgumentException("A report needs a cannot-check list; use an empty one for none.", nameof(cannotCheck));
            }

            SiteUrl = siteUrl;
            Verdict = verdict;
            this.generatedOn = generatedOn;
            _counts = new List<ImpactCount>(counts);
            _topFixes = new List<TopFix>(topFixes);
            _pages = new List<PageSection>(pages);
            _cleanPages = new List<string>(cleanPages);
            _cannotCheck = new List<CannotCheckItem>(cannotCheck);
        }

        /// <summary>What the tool cannot check, in report order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<CannotCheckItem> CannotCheck { get { return _cannotCheck.AsReadOnly(); } }

        /// <summary>The URLs of the pages with no findings at all, in crawl order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<string> CleanPages { get { return _cleanPages.AsReadOnly(); } }

        /// <summary>The failed counts by impact, most severe first, each with its plain word.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<ImpactCount> Counts { get { return _counts.AsReadOnly(); } }

        /// <summary>The date the report says it was checked on, as the caller injected it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateOnly generatedOn { get; }

        /// <summary>The pages with findings, in crawl order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<PageSection> Pages { get { return _pages.AsReadOnly(); } }

        /// <summary>The site the report is about.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string SiteUrl { get; }

        /// <summary>Up to five fixes, best first, ranked by how many people are hit and how easy the fix is.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<TopFix> TopFixes { get { return _topFixes.AsReadOnly(); } }

        /// <summary>The one-paragraph verdict a person reads first.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Verdict { get; }

        /// <summary>One thing the tool could not check, in a sentence a person can act on.</summary>
        public sealed class CannotCheckItem
        {
            /// <summary>Creates a cannot-check item.</summary>
            /// <param name="text">The one sentence. Not null or blank.</param>
            /// <exception cref="ArgumentException">The text is blank.</exception>
            public CannotCheckItem(string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new ArgumentException("A cannot-check item needs its sentence.", nameof(text));
                }

                Text = text;
            }

            /// <summary>The one sentence that says what was not checked.</summary>
            public string Text { get; }
        }

        /// <summary>One impact and its count, with the word the report shows, for example <c>Urgent</c> and <c>3</c>.</summary>
        public sealed class ImpactCount
        {
            /// <summary>Creates one impact count.</summary>
            /// <param name="word">The plain word for the impact, for example <c>Urgent</c>. Not null or blank.</param>
            /// <param name="count">How many failed findings have that impact. Not negative.</param>
            /// <exception cref="ArgumentException">The word is blank or the count is negative.</exception>
            public ImpactCount(string word, int count)
            {
                if (string.IsNullOrWhiteSpace(word))
                {
                    throw new ArgumentException("An impact count needs its plain word.", nameof(word));
                }
                if (count < 0)
                {
                    throw new ArgumentException("An impact count cannot be negative.", nameof(count));
                }

                Word = word;
                this.count = count;
            }

            /// <summary>How many failed findings have that impact.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public int count { get; }

            /// <summary>The plain word for the impact, for example <c>Urgent</c>.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Word { get; }
        }

        /// <summary>One page of the report and the problems on it.</summary>
        public sealed class PageSection
        {
            private readonly List<ReportItem> _items;

            /// <summary>Creates a page section.</summary>
            /// <param name="url">The page URL. Not null or blank.</param>
            /// <param name="items">
            /// The failed findings on the page, in document order. Not null; empty when the page has only items a person
            /// must check.
            /// </param>
            /// <exception cref="ArgumentException">The URL is blank or the items are null.</exception>
            public PageSection(string url, IReadOnlyList<ReportItem> items)
            {
                if (string.IsNullOrWhiteSpace(url))
                {
                    throw new ArgumentException("A page section needs the page URL.", nameof(url));
                }
                if (items == null)
                {
                    throw new ArgumentException("A page section needs an items list; use an empty one for none.", nameof(items));
                }

                Url = url;
                _items = new List<ReportItem>(items);
            }

            /// <summary>The failed findings on the page, in document order.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public IReadOnlyList<ReportItem> Items { get { return _items.AsReadOnly(); } }

            /// <summary>The page URL.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Url { get; }
        }

        /// <summary>One problem on one page, in the words a content owner reads, then the line for the developer.</summary>
        public sealed class ReportItem
        {
            /// <summary>Creates a report item.</summary>
            /// <param name="whatIsWrong">What is wrong, in everyday language. Not null or blank.</param>
            /// <param name="where">The exact place on the page. Not null or blank.</param>
            /// <param name="whoItAffects">The one person the problem hurts. Not null or blank.</param>
            /// <param name="howToFix">The fix steps for a common CMS. Not null or blank.</param>
            /// <param name="developerLine">The rule id, WCAG criterion and selector for a developer. Not null or blank.</param>
            /// <exception cref="ArgumentException">A string is null or blank.</exception>
            public ReportItem(
                string whatIsWrong,
                string where,
                string whoItAffects,
                string howToFix,
                string developerLine)
            {
                if (string.IsNullOrWhiteSpace(whatIsWrong))
                {
                    throw new ArgumentException("A report item needs the statement of the problem.", nameof(whatIsWrong));
                }
                if (string.IsNullOrWhiteSpace(where))
                {
                    throw new ArgumentException("A report item needs the place on the page.", nameof(where));
                }
                if (string.IsNullOrWhiteSpace(whoItAffects))
                {
                    throw new ArgumentException("A report item needs who the problem affects.", nameof(whoItAffects));
                }
                if (string.IsNullOrWhiteSpace(howToFix))
                {
                    throw new ArgumentException("A report item needs the fix steps.", nameof(howToFix));
                }
                if (string.IsNullOrWhiteSpace(developerLine))
                {
                    throw new ArgumentException("A report item needs the developer line.", nameof(developerLine));
                }

                WhatIsWrong = whatIsWrong;
                Where = where;
                WhoItAffects = whoItAffects;
                HowToFix = howToFix;
                DeveloperLine = developerLine;
            }

            /// <summary>The rule id, WCAG criterion and selector for a developer.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public string DeveloperLine { get; }

            /// <summary>The fix steps for a common CMS.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string HowToFix { get; }

            /// <summary>What is wrong, in everyday language.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string WhatIsWrong { get; }

            /// <summary>The exact place on the page.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Where { get; }

            /// <summary>The one person the problem hurts.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string WhoItAffects { get; }
        }

        /// <summary>One of the top five fixes: the rule, what is wrong, how many places and how to fix it.</summary>
        public sealed class TopFix
        {
            /// <summary>Creates a top fix.</summary>
            /// <param name="ruleId">The rule id the group of findings shares. Not null or blank.</param>
            /// <param name="whatIsWrong">The plain-language statement of the problem. Not null or blank.</param>
            /// <param name="occurrences">How many places have it. At least 1.</param>
            /// <param name="howToFix">The plain-language fix steps. Not null or blank.</param>
            /// <exception cref="ArgumentException">A string is blank or the count is below 1.</exception>
            public TopFix(string ruleId, string whatIsWrong, int occurrences, string howToFix)
            {
                if (string.IsNullOrWhiteSpace(ruleId))
                {
                    throw new ArgumentException("A top fix needs its rule id.", nameof(ruleId));
                }
                if (string.IsNullOrWhiteSpace(whatIsWrong))
                {
                    throw new ArgumentException("A top fix needs the statement of the problem.", nameof(whatIsWrong));
                }
                if (occurrences < 1)
                {
                    throw new ArgumentException("A top fix covers at least one place.", nameof(occurrences));
                }
                if (string.IsNullOrWhiteSpace(howToFix))
                {
                    throw new ArgumentException("A top fix needs the fix steps.", nameof(howToFix));
                }

                RuleId = ruleId;
                WhatIsWrong = whatIsWrong;
                this.occurrences = occurrences;
                HowToFix = howToFix;
            }

            /// <summary>The plain-language fix steps.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string HowToFix { get; }

            /// <summary>How many places on the site have it.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public int occurrences { get; }

            /// <summary>The rule id the grouped findings share.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string RuleId { get; }

            /// <summary>The plain-language statement of the problem.</summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string WhatIsWrong { get; }
        }
    }
}
