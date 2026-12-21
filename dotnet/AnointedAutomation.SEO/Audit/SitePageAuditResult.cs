// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>
    /// The answer to a multi-page audit: the site-wide findings and score, one entry per audited page, and a summary
    /// with the page totals, the weakest pages and the findings that concern several pages.
    /// </summary>
    public sealed class SitePageAuditResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="url">The site URL that was audited.</param>
        /// <param name="report">The site-wide findings, scored the same way as a single-page audit.</param>
        /// <param name="pages">The audited pages, in source order.</param>
        /// <param name="summary">The run summary.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="url"/>, <paramref name="report"/>, <paramref name="pages"/> or <paramref name="summary"/> is null.
        /// </exception>
        public SitePageAuditResult(string url, SeoReport report, IReadOnlyList<PageAuditEntry> pages, PageAuditSummary summary)
        {
            if (url == null)
            {
                throw new ArgumentNullException(nameof(url));
            }
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }
            Url = url;
            Report = report;
            Pages = pages;
            Summary = summary;
        }

        /// <summary>The site-wide findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<SeoFinding> Findings { get { return Report.Findings; } }

        /// <summary>The audited pages, in sitemap or list order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<PageAuditEntry> Pages { get; }

        /// <summary>The site-wide findings, scored the same way as a single-page audit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public SeoReport Report { get; }

        /// <summary>The site-wide score.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int Score { get { return Report.Score; } }

        /// <summary>The run summary.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public PageAuditSummary Summary { get; }

        /// <summary>The site URL that was audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }

        /// <summary>
        /// Renders the result as JSON with the site report, the pages and the summary. The field names and order are the
        /// same in the .NET and npm packages.
        /// </summary>
        /// <returns>The JSON document.</returns>
        public string ToJson()
        {
            List<object> siteFindings = FindingsJson(Report.Findings);
            List<object> pages = new List<object>();
            for (int i = 0; i < Pages.Count; i++)
            {
                PageAuditEntry page = Pages[i];
                pages.Add(new
                {
                    url = page.Url,
                    finalUrl = page.FinalUrl,
                    statusCode = page.StatusCode,
                    redirectCount = page.RedirectCount,
                    score = page.Score,
                    findings = FindingsJson(page.Findings),
                });
            }

            List<object> topCodes = new List<object>();
            for (int i = 0; i < Summary.TopFindingCodes.Count; i++)
            {
                topCodes.Add(new { code = Summary.TopFindingCodes[i].Code, count = Summary.TopFindingCodes[i].Count });
            }
            List<object> worst = new List<object>();
            for (int i = 0; i < Summary.WorstPages.Count; i++)
            {
                worst.Add(new { url = Summary.WorstPages[i].Url, score = Summary.WorstPages[i].Score });
            }

            return JsonSerializer.Serialize(new
            {
                url = Url,
                score = Report.Score,
                findings = siteFindings,
                pages,
                summary = new
                {
                    pagesAudited = Summary.PagesAudited,
                    pagesSkippedByCap = Summary.PagesSkippedByCap,
                    pagesFailed = Summary.PagesFailed,
                    findingsBySeverity = new
                    {
                        error = Summary.ErrorCount,
                        warning = Summary.WarningCount,
                        info = Summary.InfoCount,
                    },
                    topFindingCodes = topCodes,
                    worstPages = worst,
                    pageScoreAverage = Summary.PageScoreAverage,
                    pageScoreMin = Summary.PageScoreMin,
                    crossPageFindings = FindingsJson(Summary.CrossPageFindings),
                },
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>
        /// Renders the site-wide report, then a Pages section with one line and its findings per page, then the summary.
        /// </summary>
        /// <returns>The readable report.</returns>
        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("SEO audit " + Url + ": " + Report.Score + "/100 (" + (Report.Passed ? "passed" : "failed") + ")");
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                text.AppendLine(Report.Findings[i].ToString());
            }

            text.AppendLine("Pages:");
            for (int i = 0; i < Pages.Count; i++)
            {
                PageAuditEntry page = Pages[i];
                text.AppendLine("  " + page.Score + " " + StatusText(page.StatusCode) + " " + page.Url + " "
                    + SeverityCounts(page.Findings));
                for (int j = 0; j < page.Findings.Count; j++)
                {
                    text.AppendLine("    " + page.Findings[j].ToString());
                }
            }

            text.AppendLine("Summary:");
            text.AppendLine("  Pages audited: " + Summary.PagesAudited + " (skipped by cap: " + Summary.PagesSkippedByCap
                + ", failed: " + Summary.PagesFailed + ")");
            text.AppendLine("  Findings: " + Summary.ErrorCount + " errors, " + Summary.WarningCount + " warnings, "
                + Summary.InfoCount + " info");
            text.AppendLine("  Page score average: " + AverageText() + ", minimum: "
                + (Summary.PageScoreMin == null ? "none" : Summary.PageScoreMin.Value.ToString(CultureInfo.InvariantCulture)));
            text.AppendLine("  Worst pages:");
            for (int i = 0; i < Summary.WorstPages.Count; i++)
            {
                text.AppendLine("    " + Summary.WorstPages[i].Score + " " + Summary.WorstPages[i].Url);
            }
            text.AppendLine("  Top findings:");
            for (int i = 0; i < Summary.TopFindingCodes.Count; i++)
            {
                text.AppendLine("    " + Summary.TopFindingCodes[i].Count + " " + Summary.TopFindingCodes[i].Code);
            }
            text.AppendLine("  Cross-page findings:");
            for (int i = 0; i < Summary.CrossPageFindings.Count; i++)
            {
                text.AppendLine("    " + Summary.CrossPageFindings[i].ToString());
            }
            return text.ToString();
        }

        private string AverageText()
        {
            if (Summary.PageScoreAverage == null)
            {
                return "none";
            }
            return Summary.PageScoreAverage.Value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static List<object> FindingsJson(IReadOnlyList<SeoFinding> findings)
        {
            List<object> json = new List<object>();
            for (int i = 0; i < findings.Count; i++)
            {
                SeoFinding finding = findings[i];
                json.Add(new
                {
                    code = finding.Code,
                    severity = finding.Severity.ToString().ToLowerInvariant(),
                    message = finding.Message,
                    page = finding.Page,
                });
            }
            return json;
        }

        private static string SeverityCounts(IReadOnlyList<SeoFinding> findings)
        {
            int errors = 0;
            int warnings = 0;
            int info = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                switch (findings[i].Severity)
                {
                    case SeoSeverity.Error:
                        errors++;
                        break;
                    case SeoSeverity.Warning:
                        warnings++;
                        break;
                    case SeoSeverity.Info:
                        info++;
                        break;
                }
            }
            return errors.ToString(CultureInfo.InvariantCulture) + "/"
                + warnings.ToString(CultureInfo.InvariantCulture) + "/"
                + info.ToString(CultureInfo.InvariantCulture);
        }

        private static string StatusText(int? statusCode)
        {
            return statusCode == null ? "0" : statusCode.Value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
