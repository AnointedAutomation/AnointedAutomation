// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>The page counts of one multi-page audit.</summary>
    public sealed class PageAuditCounts
    {
        /// <summary>Creates the counts.</summary>
        /// <param name="pagesAudited">How many pages were audited.</param>
        /// <param name="pagesSkippedByCap">How many page URLs the page cap left out.</param>
        /// <param name="pagesFailed">How many pages did not end with a 200 answer.</param>
        /// <param name="errorCount">How many page findings are errors.</param>
        /// <param name="warningCount">How many page findings are warnings.</param>
        /// <param name="infoCount">How many page findings are info.</param>
        public PageAuditCounts(int pagesAudited, int pagesSkippedByCap, int pagesFailed, int errorCount, int warningCount, int infoCount)
        {
            PagesAudited = pagesAudited;
            PagesSkippedByCap = pagesSkippedByCap;
            PagesFailed = pagesFailed;
            ErrorCount = errorCount;
            WarningCount = warningCount;
            InfoCount = infoCount;
        }

        /// <summary>How many page findings are errors.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int ErrorCount { get; }

        /// <summary>How many page findings are info.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int InfoCount { get; }

        /// <summary>How many pages were audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int PagesAudited { get; }

        /// <summary>How many pages did not end with a 200 answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int PagesFailed { get; }

        /// <summary>How many page URLs the page cap left out.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int PagesSkippedByCap { get; }

        /// <summary>How many page findings are warnings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int WarningCount { get; }
    }

    /// <summary>
    /// What one multi-page run adds up to: the page counts, the severity totals of the page findings, the most common
    /// page finding codes, the weakest pages and the findings that concern several pages at once.
    /// </summary>
    public sealed class PageAuditSummary
    {
        /// <summary>Creates a summary.</summary>
        /// <param name="counts">The page and finding counts.</param>
        /// <param name="topFindingCodes">The most common page finding codes, at most 10.</param>
        /// <param name="worstPages">The pages with the lowest scores, at most 5.</param>
        /// <param name="pageScoreAverage">The average page score rounded to 1 decimal, or null with no pages.</param>
        /// <param name="pageScoreMin">The lowest page score, or null with no pages.</param>
        /// <param name="crossPageFindings">The findings that concern several pages at once.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="counts"/>, <paramref name="topFindingCodes"/>, <paramref name="worstPages"/> or <paramref name="crossPageFindings"/> is null.
        /// </exception>
        public PageAuditSummary(
            PageAuditCounts counts,
            IReadOnlyList<PageFindingCount> topFindingCodes,
            IReadOnlyList<PageScore> worstPages,
            double? pageScoreAverage,
            int? pageScoreMin,
            IReadOnlyList<SeoFinding> crossPageFindings)
        {
            if (counts == null)
            {
                throw new ArgumentNullException(nameof(counts));
            }
            if (topFindingCodes == null)
            {
                throw new ArgumentNullException(nameof(topFindingCodes));
            }
            if (worstPages == null)
            {
                throw new ArgumentNullException(nameof(worstPages));
            }
            if (crossPageFindings == null)
            {
                throw new ArgumentNullException(nameof(crossPageFindings));
            }
            PagesAudited = counts.PagesAudited;
            PagesSkippedByCap = counts.PagesSkippedByCap;
            PagesFailed = counts.PagesFailed;
            ErrorCount = counts.ErrorCount;
            WarningCount = counts.WarningCount;
            InfoCount = counts.InfoCount;
            TopFindingCodes = topFindingCodes;
            WorstPages = worstPages;
            PageScoreAverage = pageScoreAverage;
            PageScoreMin = pageScoreMin;
            CrossPageFindings = crossPageFindings;
        }

        /// <summary>The duplicate and hreflang findings that concern several pages at once.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public IReadOnlyList<SeoFinding> CrossPageFindings { get; }

        /// <summary>How many page findings are errors.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int ErrorCount { get; }

        /// <summary>How many page findings are info.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int InfoCount { get; }

        /// <summary>How many pages were audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int PagesAudited { get; }

        /// <summary>The average page score rounded to 1 decimal, or null when no page was audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public double? PageScoreAverage { get; }

        /// <summary>The lowest page score, or null when no page was audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public int? PageScoreMin { get; }

        /// <summary>How many pages did not end with a 200 answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int PagesFailed { get; }

        /// <summary>How many page URLs the page cap left out.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int PagesSkippedByCap { get; }

        /// <summary>The most common page finding codes, at most 10, by count descending then code ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<PageFindingCount> TopFindingCodes { get; }

        /// <summary>How many page findings are warnings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int WarningCount { get; }

        /// <summary>The pages with the lowest scores, at most 5, by score ascending then URL ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<PageScore> WorstPages { get; }
    }

    /// <summary>One page finding code and how often it appeared.</summary>
    public sealed class PageFindingCount
    {
        /// <summary>Creates a count.</summary>
        /// <param name="code">The finding code.</param>
        /// <param name="count">How many page findings carry it.</param>
        public PageFindingCount(string code, int count)
        {
            Code = code;
            Count = count;
        }

        /// <summary>The finding code.</summary>
        public string Code { get; }

        /// <summary>How many page findings carry it.</summary>
        public int Count { get; }
    }

    /// <summary>One page and its score.</summary>
    public sealed class PageScore
    {
        /// <summary>Creates a page score.</summary>
        /// <param name="url">The page URL.</param>
        /// <param name="score">The page score.</param>
        public PageScore(string url, int score)
        {
            Url = url;
            Score = score;
        }

        /// <summary>The page score.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Score { get; }

        /// <summary>The page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}
