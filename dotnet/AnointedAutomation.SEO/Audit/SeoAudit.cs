// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Crawling;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>One resource the audit fetched, and what came back.</summary>
    public sealed class AuditResource
    {
        /// <summary>Creates a resource record.</summary>
        /// <param name="path">The path or URL that was requested.</param>
        /// <param name="statusCode">The HTTP status code, or 0 when the request failed.</param>
        /// <param name="contentType">The response content type, when there was one.</param>
        /// <param name="failure">Why the request failed or was refused, when it was.</param>
        public AuditResource(string path, int statusCode, string? contentType = null, string? failure = null)
        {
            Path = path;
            this.statusCode = statusCode;
            ContentType = contentType;
            Failure = failure;
        }

        /// <summary>The response content type, when there was one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? ContentType { get; }

        /// <summary>Why the request failed or was refused (the transport or guard error), or null when it was answered.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Failure { get; }

        /// <summary>True when the response status is 200.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Found { get { return statusCode == 200; } }

        /// <summary>The path or URL that was requested.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }

        /// <summary>The HTTP status code, or 0 when the request failed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int statusCode { get; }
    }

    /// <summary>Which resources the audit asks for. The defaults are the conventional paths.</summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class SeoAuditOptions
    {
        /// <summary>
        /// When true, loopback and private network targets are fetched. Off by default, so a URL from an untrusted
        /// source cannot make the audit read the local network or a cloud metadata service.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [System.Runtime.Serialization.DataMember(Order = 13)]
        public bool AllowPrivateHosts { get; set; }

        /// <summary>When true, checks every sitemap URL and canonical target for status, redirects and loops.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [System.Runtime.Serialization.DataMember(Order = 12)]
        public bool CheckLinks { get; set; } = true;

        /// <summary>When true, sends <c>Accept: text/markdown</c> and checks the negotiated answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [System.Runtime.Serialization.DataMember(Order = 5)]
        public bool CheckMarkdown { get; set; } = true;

        /// <summary>How many link integrity requests may be in flight at once (1 to 16).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [System.Runtime.Serialization.DataMember(Order = 11)]
        public int Concurrency { get; set; } = 4;

        /// <summary>Candidate product feed paths; the first one that answers 200 is reported as present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [System.Runtime.Serialization.DataMember(Order = 4)]
        public string[] FeedPaths { get; set; } = new[] { "/openai.json", "/feed.json", "/products.jsonl" };

        /// <summary>
        /// The handler every request goes through. It must not follow redirects itself, because the audit follows
        /// each one and re-checks the target; the default handler does not. When null, the audit creates and disposes
        /// its own handler, which also resolves once in a connect callback, refuses a non-public answer there and
        /// connects to the address it validated. A supplied handler owns that connect-time guard.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [System.Runtime.Serialization.DataMember(Order = 15)]
        public HttpMessageHandler? Handler { get; set; }

        /// <summary>Path of the machine readable llms.json file.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public string LlmsJsonPath { get; set; } = "/llms.json";

        /// <summary>Path of the llms.txt file.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public string LlmsPath { get; set; } = "/llms.txt";

        /// <summary>
        /// Maximum bytes read from each agent file or feed other than the sitemap. A longer file is reported as over the
        /// cap and is not validated.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [System.Runtime.Serialization.DataMember(Order = 7)]
        public int MaxFileBytes { get; set; } = 4000000;

        /// <summary>Maximum bytes read from the audited page; a longer body is cut at the limit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [System.Runtime.Serialization.DataMember(Order = 6)]
        public int MaxPageBytes { get; set; } = 400000;

        /// <summary>Maximum redirects followed; every hop is re-checked against the host guard.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [System.Runtime.Serialization.DataMember(Order = 9)]
        public int MaxRedirects { get; set; } = 5;

        /// <summary>
        /// Maximum bytes read from the sitemap: the sitemaps.org protocol limit of 50 MB
        /// (<see cref="SitemapBuilder.ProtocolMaxBytes"/>). A longer sitemap is reported as over the cap and is not validated.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [System.Runtime.Serialization.DataMember(Order = 8)]
        public int MaxSitemapBytes { get; set; } = SitemapBuilder.ProtocolMaxBytes;

        /// <summary>
        /// How many sitemap URLs the link integrity step checks, in sitemap order. <c>0</c> turns the step off; a
        /// negative value is refused. Redirect and canonical targets are fetched in addition, each URL at most once.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [System.Runtime.Serialization.DataMember(Order = 10)]
        public int MaxUrls { get; set; } = 50;

        /// <summary>Resolves a host name for the host guard. Defaults to the system resolver; tests replace it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [System.Runtime.Serialization.DataMember(Order = 14)]
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>Path of the robots policy.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public string RobotsPath { get; set; } = "/robots.txt";

        /// <summary>Path of the XML sitemap.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public string SitemapPath { get; set; } = "/sitemap.xml";
    }

    /// <summary>The audit's answer: the scored report, the resources it read, and readable or JSON output.</summary>
    public sealed class SeoAuditResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="url">The page that was audited.</param>
        /// <param name="report">The findings.</param>
        /// <param name="resources">The resources the audit read.</param>
        public SeoAuditResult(string url, SeoReport report, IReadOnlyList<AuditResource> resources)
        {
            Url = url;
            Report = report;
            Resources = resources;
        }

        /// <summary>The findings, scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public SeoReport Report { get; }

        /// <summary>Every resource the audit requested, in the order it requested them.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<AuditResource> Resources { get; }

        /// <summary>The page that was audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }

        /// <summary>Renders the audit as JSON: url, passed, score, counts, findings and resources.</summary>
        /// <returns>The JSON document.</returns>
        public string ToJson()
        {
            List<object> findings = new List<object>();
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                SeoFinding finding = Report.Findings[i];
                findings.Add(new { code = finding.Code, severity = finding.Severity.ToString(), message = finding.Message, page = finding.Page });
            }
            List<object> resources = new List<object>();
            for (int i = 0; i < Resources.Count; i++)
            {
                resources.Add(new { path = Resources[i].Path, status = Resources[i].statusCode, contentType = Resources[i].ContentType, found = Resources[i].Found, failure = Resources[i].Failure });
            }
            return JsonSerializer.Serialize(new
            {
                url = Url,
                passed = Report.Passed,
                score = Report.Score,
                errors = Report.ErrorCount,
                warnings = Report.WarningCount,
                info = Report.InfoCount,
                findings,
                resources,
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Renders the findings and the resources as readable text.</summary>
        /// <returns>One finding per line, then the resource table.</returns>
        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("SEO audit " + Url + ": " + Report.Score + "/100 (" + (Report.Passed ? "passed" : "failed") + ")");
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                text.AppendLine(Report.Findings[i].ToString());
            }
            text.AppendLine("Resources:");
            for (int i = 0; i < Resources.Count; i++)
            {
                text.AppendLine("  " + Resources[i].Path + " -> " + Resources[i].statusCode
                    + (Resources[i].ContentType == null ? string.Empty : " (" + Resources[i].ContentType + ")")
                    + (Resources[i].Failure == null ? string.Empty : " [" + Resources[i].Failure + "]"));
            }
            return text.ToString();
        }
    }

    /// <summary>
    /// Fetches a page and the agent facing files beside it, runs every checker that applies, and returns one scored
    /// report. This is the entry point issue #702 asks for: sitemap, robots and AI policy, llms files, JSON-LD
    /// validity, meta checks, Markdown negotiation and feed presence.
    /// </summary>
    public static class SeoAudit
    {
        private const string PageUnreachableCode = "audit.page.unreachable";

        /// <summary>Audits one URL.</summary>
        /// <param name="url">The absolute http or https URL of the page to audit.</param>
        /// <param name="options">Overrides for the conventional paths, the host policy and the body limits.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <returns>The scored audit.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute http or https URL.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A byte cap in <paramref name="options"/> is not positive.</exception>
        public static async Task<SeoAuditResult> CheckAsync(string url, SeoAuditOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (!IsAbsoluteHttpUrl(url))
            {
                throw new ArgumentException("The audit needs an absolute http or https URL.", nameof(url));
            }
            if (options == null)
            {
                options = new SeoAuditOptions();
            }
            ValidateOptions(options);
            SeoReport report = new SeoReport();
            List<AuditResource> resources = new List<AuditResource>();

            using (GuardedFetcher fetcher = new GuardedFetcher(FetchOptions(options)))
            {
                FetchAnswer page = await fetcher.GetAsync(url, null, options.MaxPageBytes, cancellationToken).ConfigureAwait(false);
                resources.Add(new AuditResource(url, page.statusCode == null ? 0 : page.statusCode.Value, page.ContentType, page.Failure));
                if (page.BlockedUrl != null)
                {
                    report.Add(BlockedFinding(page));
                }
                else if (page.Failure != null)
                {
                    report.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page could not be fetched: " + page.Failure, url));
                }
                else if (page.statusCode != 200)
                {
                    report.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page answered " + page.statusCode + ".", url));
                }
                else if (page.Body == null)
                {
                    report.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page answered 200 with no body.", url));
                }
                else
                {
                    report.AddRange(new MetaChecker().Check(page.Body, url));
                    if (page.XRobotsTag != null)
                    {
                        MetaChecker.CheckXRibots(report, new[] { page.XRobotsTag }, url);
                    }
                    AgentFileChecks.CheckJsonLd(page.Body, url, report);
                }

                Func<string, Task<SingleHopAnswer>> getOnce =
                    async target => ToSingleHop(await fetcher.GetOnceAsync(target, null, options.MaxPageBytes, cancellationToken).ConfigureAwait(false));
                Func<string, Task<SingleHopAnswer?>> getBlocked = target => BlockedAsync(fetcher, target, cancellationToken);
                Func<string, Task<ChildSitemapAnswer>> getSitemap = target => GetChildSitemapAsync(
                    (sitemap, sitemapAccept, sitemapBytes) => fetcher.GetAsync(sitemap, sitemapAccept, sitemapBytes, cancellationToken),
                    target, options);
                await CheckSiteAsync(
                    (target, accept, maxBytes) => fetcher.GetAsync(target, accept, maxBytes, cancellationToken),
                    (getOnce, getBlocked, getSitemap),
                    options, report, resources, (url, page.statusCode == null ? 0 : page.statusCode.Value, CheckLinks: true),
                    cancellationToken).ConfigureAwait(false);
            }

            return new SeoAuditResult(url, report, resources);
        }

        /// <summary>
        /// Audits a site's pages from its sitemap or an explicit list, with the existing per-page meta, head and canonical
        /// checks, a page cap and a summary. The site-wide files are checked once, exactly as <see cref="CheckAsync"/>.
        /// </summary>
        /// <param name="siteUrl">The absolute http or https site URL whose files and pages are audited.</param>
        /// <param name="options">Overrides for the conventional paths, the host policy and the body limits; null uses the defaults.</param>
        /// <param name="pages">Which pages to read and how. Required.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <returns>The site-wide findings, one entry per page and the run summary.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pages"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="siteUrl"/> is not an absolute http or https URL, Source is unset, or list mode has no valid URL.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">MaxPages is outside 1 to 500 or Concurrency is outside 1 to 16.</exception>
        public static async Task<SitePageAuditResult> CheckPagesAsync(
            string siteUrl,
            SeoAuditOptions? options,
            PageAuditOptions pages,
            CancellationToken cancellationToken = default)
        {
            if (!IsAbsoluteHttpUrl(siteUrl))
            {
                throw new ArgumentException("The audit needs an absolute http or https URL.", nameof(siteUrl));
            }
            if (options == null)
            {
                options = new SeoAuditOptions();
            }
            ArgumentNullException.ThrowIfNull(pages);
            ValidateOptions(options);
            ValidatePages(pages);

            SeoReport siteReport = new SeoReport();
            List<AuditResource> resources = new List<AuditResource>();
            using (GuardedFetcher fetcher = new GuardedFetcher(FetchOptions(options)))
            {
                // One fetcher is one run: its cache is keyed by the exact URL and Accept value, so a URL that the link
                // integrity step and the page crawl both need is requested once.
                Func<string, string?, int, Task<FetchAnswer>> fetch = (target, accept, maxBytes) => fetcher.GetAsync(target, accept, maxBytes, cancellationToken);
                Func<string, Task<SingleHopAnswer>> getOnce =
                    async target => ToSingleHop(await fetcher.GetOnceAsync(target, null, options.MaxPageBytes, cancellationToken).ConfigureAwait(false));
                Func<string, Task<SingleHopAnswer?>> getBlocked = target => BlockedAsync(fetcher, target, cancellationToken);
                Func<string, Task<ChildSitemapAnswer>> getSitemap = child =>
                    GetChildSitemapAsync(fetch, child, options);

                string? sitemapXml = await CheckSiteAsync(
                    fetch, (getOnce, getBlocked, getSitemap), options, siteReport, resources, (siteUrl, 200, CheckLinks: false),
                    cancellationToken).ConfigureAwait(false);

                List<string> collected = await PageUrlsAsync(pages, sitemapXml, getSitemap, siteReport).ConfigureAwait(false);
                CrawlPlan plan = CrawlPlanner.Plan(siteUrl, collected, pages.MaxPages);
                ReportCrawlPlan(pages, plan, siteReport);
                int skipped = plan.skippedByCap;
                int take = plan.Urls.Count;

                List<string> audited = new List<string>();
                for (int i = 0; i < take; i++)
                {
                    audited.Add(plan.Urls[i]);
                }

                if (audited.Count > 0 && options.CheckLinks && options.MaxUrls > 0)
                {
                    // The link integrity step runs first and fills the cache, so the page crawl reuses each answer. It
                    // gets the capped list, so a URL skipped by MaxPages is never requested.
                    await LinkIntegrityCheck.RunAsync(
                        getOnce, getBlocked, Origin(siteUrl), audited, options, siteReport, cancellationToken).ConfigureAwait(false);
                }

                PageAuditEntry?[] entries = new PageAuditEntry?[take];
                string?[] bodies = new string?[take];
                using (SemaphoreSlim gate = new SemaphoreSlim(pages.Concurrency, pages.Concurrency))
                {
                    Task[] workers = new Task[take];
                    for (int i = 0; i < take; i++)
                    {
                        int index = i;
                        workers[i] = FetchPageAsync(index, audited[index], fetch, options, gate, (entries, bodies), cancellationToken);
                    }
                    await Task.WhenAll(workers).ConfigureAwait(false);
                }

                List<PageAuditEntry> pageList = new List<PageAuditEntry>();
                for (int i = 0; i < entries.Length; i++)
                {
                    PageAuditEntry? entry = entries[i];
                    if (entry != null)
                    {
                        pageList.Add(entry);
                    }
                }
                PageAuditSummary summary = BuildSummary(pageList, bodies, skipped);
                return new SitePageAuditResult(siteUrl, siteReport, pageList, summary);
            }
        }

        /// <summary>The host guard's answer for a target, or null when it may be requested.</summary>
        /// <param name="fetcher">The run's fetcher, which holds the guard.</param>
        /// <param name="url">The target to judge.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>Null when the target may be requested; the guard's refusal otherwise.</returns>
        private static async Task<SingleHopAnswer?> BlockedAsync(GuardedFetcher fetcher, string url, CancellationToken cancellationToken)
        {
            string? reason = await fetcher.BlockedReasonAsync(url, cancellationToken).ConfigureAwait(false);
            if (reason == null)
            {
                return null;
            }
            return SingleHopAnswer.Blocked(reason);
        }

        private static SeoFinding BlockedFinding(FetchAnswer answer)
        {
            string url = answer.BlockedUrl == null ? string.Empty : answer.BlockedUrl;
            return new SeoFinding(
                "audit.fetch.blocked",
                SeoSeverity.Error,
                "The audit refused to fetch " + url + " because it is not a public http or https address: " + answer.Failure,
                url);
        }

        private static List<SeoFinding> BuildCrossPageFindings(List<PageAuditEntry> pages, string?[] bodies)
        {
            List<MetaPage> metaPages = new List<MetaPage>();
            for (int i = 0; i < pages.Count; i++)
            {
                string? body = bodies[i];
                if (body != null)
                {
                    metaPages.Add(new MetaPage(pages[i].Url, body));
                }
            }
            SeoReport cross = new MetaChecker().CheckPages(metaPages);
            List<SeoFinding> crossFindings = new List<SeoFinding>();
            HashSet<string> crossKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < cross.Findings.Count; i++)
            {
                SeoFinding finding = cross.Findings[i];
                if ((string.Equals(finding.Code, "meta.title.duplicate", StringComparison.Ordinal)
                        || string.Equals(finding.Code, "meta.description.duplicate", StringComparison.Ordinal)
                        || string.Equals(finding.Code, "meta.hreflang.not-reciprocal", StringComparison.Ordinal))
                    && crossKeys.Add(finding.Code + "\n" + finding.Message))
                {
                    crossFindings.Add(finding);
                }
            }
            return crossFindings;
        }

        private static PageAuditSummary BuildSummary(List<PageAuditEntry> pages, string?[] bodies, int skipped)
        {
            int errors = 0;
            int warnings = 0;
            int info = 0;
            int failed = 0;
            Dictionary<string, int> codes = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < pages.Count; i++)
            {
                PageAuditEntry page = pages[i];
                if (page.StatusCode != 200)
                {
                    failed++;
                }
                for (int j = 0; j < page.Findings.Count; j++)
                {
                    SeoFinding finding = page.Findings[j];
                    switch (finding.Severity)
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
                    codes.TryGetValue(finding.Code, out int count);
                    codes[finding.Code] = count + 1;
                }
            }

            List<PageFindingCount> top = BuildTopFindings(codes);
            List<PageScore> worst = BuildWorstPages(pages);
            (double? average, int? minimum) = CalculateScores(pages);
            List<SeoFinding> crossFindings = BuildCrossPageFindings(pages, bodies);

            return new PageAuditSummary(
                pages.Count, skipped, failed, errors, warnings, info, top, worst, average, minimum, crossFindings);
        }

        private static List<PageFindingCount> BuildTopFindings(Dictionary<string, int> codes)
        {
            List<PageFindingCount> top = new List<PageFindingCount>();
            foreach (KeyValuePair<string, int> entry in codes)
            {
                top.Add(new PageFindingCount(entry.Key, entry.Value));
            }
            top.Sort((left, right) =>
            {
                int byCount = right.Count.CompareTo(left.Count);
                return byCount != 0 ? byCount : string.CompareOrdinal(left.Code, right.Code);
            });
            if (top.Count > 10)
            {
                top.RemoveRange(10, top.Count - 10);
            }
            return top;
        }

        private static List<PageScore> BuildWorstPages(List<PageAuditEntry> pages)
        {
            List<PageScore> worst = new List<PageScore>();
            for (int i = 0; i < pages.Count; i++)
            {
                worst.Add(new PageScore(pages[i].Url, pages[i].Score));
            }
            worst.Sort((left, right) =>
            {
                int byScore = left.Score.CompareTo(right.Score);
                return byScore != 0 ? byScore : string.CompareOrdinal(left.Url, right.Url);
            });
            if (worst.Count > 5)
            {
                worst.RemoveRange(5, worst.Count - 5);
            }
            return worst;
        }

        private static (double? Average, int? Minimum) CalculateScores(List<PageAuditEntry> pages)
        {
            double? average = null;
            int? minimum = null;
            if (pages.Count > 0)
            {
                int total = 0;
                int low = pages[0].Score;
                for (int i = 0; i < pages.Count; i++)
                {
                    total += pages[i].Score;
                    if (pages[i].Score < low)
                    {
                        low = pages[i].Score;
                    }
                }
                average = Math.Round((double)total / pages.Count, 1, MidpointRounding.AwayFromZero);
                minimum = low;
            }
            return (average, minimum);
        }

        /// <summary>
        /// Fetches one agent file, runs its check and returns the body when the file could be read and validated, so a
        /// later step (link integrity) reuses the same body instead of fetching the file twice. Every other outcome
        /// returns null.
        /// </summary>
        private static async Task<string?> CheckAgentFileAsync(
            Func<string, string?, int, Task<FetchAnswer>> fetch,
            SeoReport report,
            List<AuditResource> resources,
            string origin,
            (string Path, AgentFileKind Kind, int MaxBytes) file,
            (string Code, string Message, SeoSeverity Severity) missing,
            Action<string> check)
        {
            (string path, AgentFileKind kind, int maxBytes) = file;
            FetchAnswer answer = await fetch(Combine(origin, path), null, maxBytes).ConfigureAwait(false);
            resources.Add(new AuditResource(path, answer.statusCode == null ? 0 : answer.statusCode.Value, answer.ContentType, answer.Failure));
            if (answer.BlockedUrl != null)
            {
                report.Add(BlockedFinding(answer));
                return null;
            }
            if (answer.Failure != null)
            {
                report.Add(FetchFailedFinding(path, answer.Failure));
                return null;
            }
            if (answer.statusCode != 200)
            {
                report.Add(new SeoFinding(missing.Code, missing.Severity, missing.Message, path));
                return null;
            }
            if (answer.Body == null)
            {
                report.Add(FetchFailedFinding(path, "it answered 200 with no body"));
                return null;
            }
            if (AgentFileChecks.IsHtmlResponse(answer.ContentType, answer.Body))
            {
                AgentFileChecks.AddSoftNotFound(report, kind, path);
                return null;
            }
            if (answer.truncated)
            {
                report.Add(AgentFileChecks.OverCap(path, maxBytes));
                return null;
            }
            check(answer.Body);
            return answer.Body;
        }

        private static async Task CheckFeedsAsync(
            Func<string, string?, int, Task<FetchAnswer>> fetch,
            SeoAuditOptions options,
            SeoReport report,
            List<AuditResource> resources,
            string origin)
        {
            bool feedFound = false;
            for (int i = 0; i < options.FeedPaths.Length; i++)
            {
                string path = options.FeedPaths[i];
                FetchAnswer answer = await fetch(Combine(origin, path), null, options.MaxFileBytes).ConfigureAwait(false);
                resources.Add(new AuditResource(path, answer.statusCode == null ? 0 : answer.statusCode.Value, answer.ContentType, answer.Failure));
                if (answer.BlockedUrl != null)
                {
                    report.Add(BlockedFinding(answer));
                    continue;
                }
                if (answer.Failure != null)
                {
                    report.Add(FetchFailedFinding(path, answer.Failure));
                    continue;
                }
                if (answer.statusCode == 200)
                {
                    feedFound = true;
                    break;
                }
            }
            if (!feedFound)
            {
                report.Add(new SeoFinding("feed.missing", SeoSeverity.Info, "No agent product feed at the conventional paths.", null));
            }
        }

        private static async Task CheckMarkdownAsync(
            Func<string, string?, int, Task<FetchAnswer>> fetch,
            SeoAuditOptions options,
            SeoReport report,
            string url)
        {
            FetchAnswer markdown = await fetch(url, "text/markdown", options.MaxPageBytes).ConfigureAwait(false);
            bool served = markdown.ContentType != null && markdown.ContentType.IndexOf("text/markdown", StringComparison.OrdinalIgnoreCase) >= 0;
            if (markdown.BlockedUrl != null)
            {
                report.Add(BlockedFinding(markdown));
            }
            else if (markdown.Failure != null)
            {
                report.Add(FetchFailedFinding(url + " (Accept: text/markdown)", markdown.Failure));
            }
            else if (!served)
            {
                report.Add(new SeoFinding("markdown.negotiation.missing", SeoSeverity.Info, "Accept: text/markdown is not served a Markdown representation.", url));
            }
            else if (markdown.Vary == null || markdown.Vary.IndexOf("Accept", StringComparison.OrdinalIgnoreCase) < 0)
            {
                report.Add(new SeoFinding("markdown.vary.missing", SeoSeverity.Warning, "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.", url));
            }
        }

        /// <summary>
        /// Runs the site-wide checks once for a URL audit or a multi-page audit: robots, sitemap, link integrity, llms
        /// files, product feeds and Markdown negotiation. Returns the sitemap body when it was read, so the page crawl
        /// reads the sitemap once.
        /// </summary>
        private static async Task<string?> CheckSiteAsync(
            Func<string, string?, int, Task<FetchAnswer>> fetch,
            (Func<string, Task<SingleHopAnswer>> GetOnce, Func<string, Task<SingleHopAnswer?>> GetBlocked,
                Func<string, Task<ChildSitemapAnswer>> GetSitemap) links,
            SeoAuditOptions options,
            SeoReport report,
            List<AuditResource> resources,
            (string Url, int StatusCode, bool CheckLinks) page,
            CancellationToken cancellationToken)
        {
            string origin = Origin(page.Url);
            await CheckAgentFileAsync(
                fetch, report, resources, origin,
                (options.RobotsPath, AgentFileKind.Robots, options.MaxFileBytes),
                ("audit.robots.missing", "robots.txt is missing, so crawlers get no policy.", SeoSeverity.Warning),
                text => AgentFileChecks.CheckRobots(text, options.RobotsPath, report)).ConfigureAwait(false);
            string? sitemapXml = await CheckAgentFileAsync(
                fetch, report, resources, origin,
                (options.SitemapPath, AgentFileKind.Sitemap, options.MaxSitemapBytes),
                ("audit.sitemap.missing", "No XML sitemap at the conventional path.", SeoSeverity.Warning),
                text => AgentFileChecks.CheckSitemap(text, options.SitemapPath, report)).ConfigureAwait(false);
            if (page.CheckLinks && sitemapXml != null && options.CheckLinks && options.MaxUrls > 0)
            {
                await LinkIntegrityCheck.RunAsync(
                    links.GetOnce, links.GetBlocked, links.GetSitemap, origin, sitemapXml, options, report, cancellationToken).ConfigureAwait(false);
            }
            await CheckAgentFileAsync(
                fetch, report, resources, origin,
                (options.LlmsPath, AgentFileKind.Llms, options.MaxFileBytes),
                ("audit.llms.missing", "No llms.txt, so agents get no curated index.", SeoSeverity.Info),
                text => AgentFileChecks.CheckLlms(text, options.LlmsPath, report)).ConfigureAwait(false);
            await CheckAgentFileAsync(
                fetch, report, resources, origin,
                (options.LlmsJsonPath, AgentFileKind.LlmsJson, options.MaxFileBytes),
                ("audit.llms-json.missing", "No llms.json beside llms.txt.", SeoSeverity.Info),
                text => AgentFileChecks.CheckLlmsJson(text, options.LlmsJsonPath, report)).ConfigureAwait(false);

            await CheckFeedsAsync(fetch, options, report, resources, origin).ConfigureAwait(false);
            if (options.CheckMarkdown && page.StatusCode == 200)
            {
                await CheckMarkdownAsync(fetch, options, report, page.Url).ConfigureAwait(false);
            }

            return sitemapXml;
        }

        private static string Combine(string origin, string path)
        {
            return path.StartsWith("/", StringComparison.Ordinal) ? origin + path : origin + "/" + path;
        }

        private static SeoFinding FetchFailedFinding(string path, string failure)
        {
            return new SeoFinding(
                "audit.fetch.failed",
                SeoSeverity.Warning,
                "The audit could not fetch " + path + ", so it was not checked: " + failure,
                path);
        }

        /// <summary>
        /// Builds the fetcher options from the audit options. The caps and the resolver stay on the audit options, and
        /// the timeout keeps the 100 seconds the audit's own client used.
        /// </summary>
        /// <param name="options">The audit options.</param>
        /// <returns>The fetcher options for one run.</returns>
        private static GuardedFetchOptions FetchOptions(SeoAuditOptions options)
        {
            GuardedFetchOptions fetch = new GuardedFetchOptions(
                options.MaxPageBytes,
                options.MaxRedirects,
                TimeSpan.FromSeconds(100),
                "anointed-seo (+https://github.com/AnointedAutomation/AnointedAutomation)");
            fetch.allowPrivateHosts = options.AllowPrivateHosts;
            fetch.ResolveHost = options.ResolveHost;
            fetch.Handler = options.Handler;
            return fetch;
        }

        private static async Task FetchPageAsync(
            int index,
            string url,
            Func<string, string?, int, Task<FetchAnswer>> fetch,
            SeoAuditOptions options,
            SemaphoreSlim gate,
            (PageAuditEntry?[] Entries, string?[] Bodies) results,
            CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                FetchAnswer answer = await fetch(url, null, options.MaxPageBytes).ConfigureAwait(false);
                SeoReport pageReport = new SeoReport();
                string finalUrl = answer.FinalUrl.Length == 0 ? url : answer.FinalUrl;
                int? statusCode = answer.statusCode;
                if (answer.BlockedUrl != null)
                {
                    statusCode = null;
                    pageReport.Add(BlockedFinding(answer));
                }
                else if (answer.Failure != null)
                {
                    statusCode = null;
                    pageReport.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page could not be fetched: " + answer.Failure, url));
                }
                else if (answer.statusCode != 200)
                {
                    pageReport.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page answered " + answer.statusCode + ".", url));
                }

                if (answer.redirectCount > 0 && !string.Equals(finalUrl, url, StringComparison.Ordinal))
                {
                    pageReport.Add(new SeoFinding("audit.page.redirected", SeoSeverity.Info, "The page redirected to " + finalUrl + ".", url));
                }

                if (statusCode == 200)
                {
                    string? body = answer.Body;
                    if (body == null)
                    {
                        pageReport.Add(new SeoFinding(PageUnreachableCode, SeoSeverity.Error, "The audited page answered 200 with no body.", url));
                    }
                    else
                    {
                        pageReport.AddRange(new MetaChecker().Check(body, url));
                        if (answer.XRobotsTag != null)
                        {
                            MetaChecker.CheckXRibots(pageReport, new[] { answer.XRobotsTag }, url);
                        }
                        AgentFileChecks.CheckJsonLd(body, url, pageReport);
                        results.Bodies[index] = body;
                    }
                }

                results.Entries[index] = new PageAuditEntry(url, finalUrl, statusCode, answer.redirectCount, pageReport.Score, pageReport.Findings);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        /// Fetches a child sitemap of a sitemap index and returns its body, or why it could not be read, so the link
        /// integrity step can report the cause instead of dropping the child's URLs silently.
        /// </summary>
        private static async Task<ChildSitemapAnswer> GetChildSitemapAsync(Func<string, string?, int, Task<FetchAnswer>> fetch, string url, SeoAuditOptions options)
        {
            FetchAnswer answer = await fetch(url, null, options.MaxSitemapBytes).ConfigureAwait(false);
            if (answer.BlockedUrl != null)
            {
                return ChildSitemapAnswer.Blocked(answer.Failure == null ? "the target is not public" : answer.Failure);
            }
            if (answer.Failure != null)
            {
                return ChildSitemapAnswer.Unreadable(answer.Failure);
            }
            if (answer.statusCode != 200)
            {
                return ChildSitemapAnswer.Unreadable("it answered " + answer.statusCode);
            }
            if (answer.truncated)
            {
                return ChildSitemapAnswer.Unreadable("it is larger than the " + options.MaxSitemapBytes + " byte read cap");
            }
            if (answer.Body == null)
            {
                return ChildSitemapAnswer.Unreadable("it answered 200 with no body");
            }
            return ChildSitemapAnswer.Read(answer.Body);
        }

        private static bool IsAbsoluteHttpUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
                && (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static string Origin(string url)
        {
            Uri parsed = new Uri(url);
            return parsed.GetLeftPart(UriPartial.Authority);
        }

        private static async Task<List<string>> PageUrlsAsync(PageAuditOptions pages, string? sitemapXml, Func<string, Task<ChildSitemapAnswer>> getSitemap, SeoReport report)
        {
            if (pages.Source == PageSource.List)
            {
                List<string> listed = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                if (pages.Urls != null)
                {
                    for (int i = 0; i < pages.Urls.Count; i++)
                    {
                        string url = pages.Urls[i];
                        if (seen.Add(url))
                        {
                            listed.Add(url);
                        }
                    }
                }
                return listed;
            }
            if (sitemapXml == null)
            {
                return new List<string>();
            }
            return await LinkIntegrityCheck.ReadPageUrlsAsync(getSitemap, sitemapXml, report).ConfigureAwait(false);
        }

        private static void ReportCrawlPlan(PageAuditOptions pages, CrawlPlan plan, SeoReport siteReport)
        {
            if (pages.Source == PageSource.List)
            {
                for (int i = 0; i < plan.ForeignHostUrls.Count; i++)
                {
                    string url = plan.ForeignHostUrls[i];
                    siteReport.Add(new SeoFinding(
                        "audit.page.foreign-host",
                        SeoSeverity.Warning,
                        "The page URL " + url + " is on another host, so the audit did not fetch it.",
                        url));
                }
            }

            int skipped = plan.skippedByCap;
            int take = plan.Urls.Count;
            if (skipped > 0)
            {
                siteReport.Add(new SeoFinding(
                    "audit.pages.capped",
                    SeoSeverity.Info,
                    "Audited " + take + " of " + (take + skipped) + " page URLs; " + skipped
                        + " were skipped because MaxPages is " + pages.MaxPages + ".",
                    null));
            }
        }

        /// <summary>Turns a single-hop answer into the shape the link integrity step reads.</summary>
        /// <param name="answer">The single-hop answer.</param>
        /// <returns>The same answer in the link integrity step's shape.</returns>
        private static SingleHopAnswer ToSingleHop(FetchAnswer answer)
        {
            if (answer.blocked)
            {
                string reason = answer.Failure == null ? "The target is not a public http or https address." : answer.Failure;
                return SingleHopAnswer.Blocked(reason);
            }
            if (answer.Failure != null)
            {
                return SingleHopAnswer.Failed(answer.Failure);
            }
            if (answer.statusCode == null)
            {
                return SingleHopAnswer.Failed("The request for " + answer.RequestedUrl + " returned no HTTP status.");
            }
            return SingleHopAnswer.Answered(answer.statusCode.Value, answer.Location, answer.ContentType, answer.Body, answer.Vary, answer.XRobotsTag);
        }

        private static void ValidateOptions(SeoAuditOptions options)
        {
            if (options.MaxPageBytes <= 0 || options.MaxFileBytes <= 0 || options.MaxSitemapBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxPageBytes, MaxFileBytes and MaxSitemapBytes must be positive.");
            }
            if (options.MaxUrls < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxUrls must be zero or more.");
            }
            if (options.Concurrency < 1 || options.Concurrency > 16)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Concurrency must be from 1 to 16.");
            }
        }

        private static void ValidatePages(PageAuditOptions pages)
        {
            if (pages.Source != PageSource.Sitemap && pages.Source != PageSource.List)
            {
                throw new ArgumentException("PageAuditOptions.Source must be Sitemap or List.", nameof(pages));
            }
            if (pages.MaxPages < 1 || pages.MaxPages > 500)
            {
                throw new ArgumentOutOfRangeException(nameof(pages), "MaxPages must be from 1 to 500.");
            }
            if (pages.Concurrency < 1 || pages.Concurrency > 16)
            {
                throw new ArgumentOutOfRangeException(nameof(pages), "Concurrency must be from 1 to 16.");
            }
            if (pages.Source == PageSource.List)
            {
                ValidatePageUrls(pages);
            }
        }

        private static void ValidatePageUrls(PageAuditOptions pages)
        {
            if (pages.Urls == null || pages.Urls.Count == 0)
            {
                throw new ArgumentException("List mode needs at least one absolute http or https URL.", nameof(pages));
            }
            for (int i = 0; i < pages.Urls.Count; i++)
            {
                if (!IsAbsoluteHttpUrl(pages.Urls[i]))
                {
                    throw new ArgumentException("Every page URL must be an absolute http or https URL: " + pages.Urls[i], nameof(pages));
                }
            }
        }

    }
}
