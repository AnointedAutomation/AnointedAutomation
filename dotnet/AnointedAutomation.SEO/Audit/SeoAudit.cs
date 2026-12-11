// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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

        /// <summary>The path or URL that was requested.</summary>
        public string Path { get; }

        /// <summary>The HTTP status code, or 0 when the request failed.</summary>
        public int statusCode { get; }

        /// <summary>The response content type, when there was one.</summary>
        public string? ContentType { get; }

        /// <summary>Why the request failed or was refused (the transport or guard error), or null when it was answered.</summary>
        public string? Failure { get; }

        /// <summary>True when the response status is 200.</summary>
        public bool Found { get { return statusCode == 200; } }
    }

    /// <summary>Which resources the audit asks for. The defaults are the conventional paths.</summary>
    public sealed class SeoAuditOptions
    {
        /// <summary>Path of the robots policy.</summary>
        public string RobotsPath { get; set; } = "/robots.txt";

        /// <summary>Path of the llms.txt file.</summary>
        public string LlmsPath { get; set; } = "/llms.txt";

        /// <summary>Path of the machine readable llms.json file.</summary>
        public string LlmsJsonPath { get; set; } = "/llms.json";

        /// <summary>Path of the XML sitemap.</summary>
        public string SitemapPath { get; set; } = "/sitemap.xml";

        /// <summary>Candidate product feed paths; the first one that answers 200 is reported as present.</summary>
        public string[] FeedPaths { get; set; } = new[] { "/openai.json", "/feed.json", "/products.jsonl" };

        /// <summary>When true, sends <c>Accept: text/markdown</c> and checks the negotiated answer.</summary>
        public bool CheckMarkdown { get; set; } = true;

        /// <summary>Maximum bytes read from the audited page; a longer body is cut at the limit.</summary>
        public int MaxPageBytes { get; set; } = 400000;

        /// <summary>
        /// Maximum bytes read from each agent file or feed other than the sitemap. A longer file is reported as over the
        /// cap and is not validated.
        /// </summary>
        public int MaxFileBytes { get; set; } = 4000000;

        /// <summary>
        /// Maximum bytes read from the sitemap: the sitemaps.org protocol limit of 50 MB
        /// (<see cref="SitemapBuilder.ProtocolMaxBytes"/>). A longer sitemap is reported as over the cap and is not validated.
        /// </summary>
        public int MaxSitemapBytes { get; set; } = SitemapBuilder.ProtocolMaxBytes;

        /// <summary>Maximum redirects followed; every hop is re-checked against the host guard.</summary>
        public int MaxRedirects { get; set; } = 5;

        /// <summary>
        /// How many sitemap URLs the link integrity step checks, in sitemap order. <c>0</c> turns the step off; a
        /// negative value is refused. Redirect and canonical targets are fetched in addition, each URL at most once.
        /// </summary>
        public int MaxUrls { get; set; } = 50;

        /// <summary>How many link integrity requests may be in flight at once (1 to 16).</summary>
        public int Concurrency { get; set; } = 4;

        /// <summary>When true, checks every sitemap URL and canonical target for status, redirects and loops.</summary>
        public bool CheckLinks { get; set; } = true;

        /// <summary>
        /// When true, loopback and private network targets are fetched. Off by default, so a URL from an untrusted
        /// source cannot make the audit read the local network or a cloud metadata service.
        /// </summary>
        public bool AllowPrivateHosts { get; set; }

        /// <summary>Resolves a host name for the host guard. Defaults to the system resolver; tests replace it.</summary>
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>
        /// The handler every request goes through. It must not follow redirects itself, because the audit follows
        /// each one and re-checks the target; the default handler does not. When null, the audit creates and disposes
        /// its own handler, which also resolves once in a connect callback, refuses a non-public answer there and
        /// connects to the address it validated. A supplied handler owns that connect-time guard.
        /// </summary>
        public HttpMessageHandler? Handler { get; set; }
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

        /// <summary>The page that was audited.</summary>
        public string Url { get; }

        /// <summary>The findings, scored.</summary>
        public SeoReport Report { get; }

        /// <summary>Every resource the audit requested, in the order it requested them.</summary>
        public IReadOnlyList<AuditResource> Resources { get; }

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
    }

    /// <summary>
    /// Fetches a page and the agent facing files beside it, runs every checker that applies, and returns one scored
    /// report. This is the entry point issue #702 asks for: sitemap, robots and AI policy, llms files, JSON-LD
    /// validity, meta checks, Markdown negotiation and feed presence.
    /// </summary>
    public static class SeoAudit
    {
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

            bool ownsHandler = options.Handler == null;
            HttpMessageHandler handler = options.Handler == null ? CreateGuardedHandler(options) : options.Handler;
            using (HttpClient client = new HttpClient(handler, disposeHandler: ownsHandler))
            {
                PageAnswer page = await GetAsync(client, options, url, null, options.MaxPageBytes, cancellationToken).ConfigureAwait(false);
                resources.Add(new AuditResource(url, page.statusCode, page.ContentType, page.Failure));
                if (page.BlockedUrl != null)
                {
                    report.Add(BlockedFinding(page));
                }
                else if (page.Failure != null)
                {
                    report.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page could not be fetched: " + page.Failure, url));
                }
                else if (page.statusCode != 200)
                {
                    report.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page answered " + page.statusCode + ".", url));
                }
                else if (page.Body == null)
                {
                    report.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page answered 200 with no body.", url));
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

                await CheckSiteAsync(
                    (target, accept, maxBytes) => GetAsync(client, options, target, accept, maxBytes, cancellationToken),
                    target => GetOnceAsync(client, options, target, options.MaxPageBytes, null, cancellationToken),
                    target => BlockedOnceAsync(target, options, cancellationToken),
                    target => GetChildSitemapAsync(
                        (sitemap, sitemapAccept, sitemapBytes) => GetAsync(client, options, sitemap, sitemapAccept, sitemapBytes, cancellationToken),
                        target, options, cancellationToken),
                    options, report, resources, url, page.statusCode, checkLinks: true, cancellationToken).ConfigureAwait(false);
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
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }
            ValidateOptions(options);
            ValidatePages(pages);

            SeoReport siteReport = new SeoReport();
            List<AuditResource> resources = new List<AuditResource>();
            bool ownsHandler = options.Handler == null;
            HttpMessageHandler handler = options.Handler == null ? CreateGuardedHandler(options) : options.Handler;
            using (HttpClient client = new HttpClient(handler, disposeHandler: ownsHandler))
            {
                // One cache per run, keyed by the exact URL and Accept value, so a URL that the link integrity step and
                // the page crawl both need is requested once.
                ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>> cache =
                    new ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>>(StringComparer.Ordinal);
                Func<string, string?, int, Task<SingleHopAnswer>> hop = (target, accept, maxBytes) =>
                {
                    string key = (accept == null ? string.Empty : accept) + "\n" + target;
                    Lazy<Task<SingleHopAnswer>> task = cache.GetOrAdd(
                        key,
                        ignored => new Lazy<Task<SingleHopAnswer>>(
                            () => GetOnceAsync(client, options, target, maxBytes, accept, cancellationToken),
                            LazyThreadSafetyMode.ExecutionAndPublication));
                    return task.Value;
                };
                Func<string, string?, int, Task<PageAnswer>> fetch = (target, accept, maxBytes) =>
                    FetchFollowingAsync(hop, target, accept, maxBytes, options.MaxRedirects, cancellationToken);
                Func<string, Task<SingleHopAnswer>> getOnce = target => hop(target, null, options.MaxPageBytes);
                Func<string, Task<SingleHopAnswer?>> getBlocked = target => BlockedOnceAsync(target, options, cancellationToken);
                Func<string, Task<ChildSitemapAnswer>> getSitemap = child =>
                    GetChildSitemapAsync(fetch, child, options, cancellationToken);

                string? sitemapXml = await CheckSiteAsync(
                    fetch, getOnce, getBlocked, getSitemap, options, siteReport, resources, siteUrl, 200, checkLinks: false,
                    cancellationToken).ConfigureAwait(false);

                List<string> collected = await PageUrlsAsync(pages, sitemapXml, getSitemap, siteReport).ConfigureAwait(false);
                List<string> candidates = new List<string>();
                for (int i = 0; i < collected.Count; i++)
                {
                    string url = collected[i];
                    if (!IsSameHost(url, siteUrl))
                    {
                        if (pages.Source == PageSource.List)
                        {
                            siteReport.Add(new SeoFinding(
                                "audit.page.foreign-host",
                                SeoSeverity.Warning,
                                "The page URL " + url + " is on another host, so the audit did not fetch it.",
                                url));
                        }
                        continue;
                    }
                    candidates.Add(url);
                }

                int skipped = candidates.Count > pages.MaxPages ? candidates.Count - pages.MaxPages : 0;
                int take = candidates.Count < pages.MaxPages ? candidates.Count : pages.MaxPages;
                if (skipped > 0)
                {
                    siteReport.Add(new SeoFinding(
                        "audit.pages.capped",
                        SeoSeverity.Info,
                        "Audited " + take + " of " + candidates.Count + " page URLs; " + skipped
                            + " were skipped because MaxPages is " + pages.MaxPages + ".",
                        null));
                }

                List<string> audited = new List<string>();
                for (int i = 0; i < take; i++)
                {
                    audited.Add(candidates[i]);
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
                        workers[i] = FetchPageAsync(index, audited[index], fetch, options, gate, entries, bodies, cancellationToken);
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

        private static bool IsSameHost(string url, string siteUrl)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? target) || !Uri.TryCreate(siteUrl, UriKind.Absolute, out Uri? site))
            {
                return false;
            }
            return string.Equals(target.DnsSafeHost, site.DnsSafeHost, StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<PageAnswer> FetchFollowingAsync(
            Func<string, string?, int, Task<SingleHopAnswer>> hop,
            string url,
            string? accept,
            int maxBytes,
            int maxRedirects,
            CancellationToken cancellationToken)
        {
            string current = url;
            int limit = Math.Max(0, maxRedirects);
            for (int index = 0; index <= limit; index++)
            {
                SingleHopAnswer answer = await hop(current, accept, maxBytes).ConfigureAwait(false);
                if (answer.BlockedReason != null)
                {
                    return PageAnswer.Blocked(current, answer.BlockedReason);
                }
                if (answer.Failure != null)
                {
                    return PageAnswer.Failed(answer.Failure);
                }
                if (answer.StatusCode == null)
                {
                    return PageAnswer.Failed("The request for " + current + " returned no HTTP status.");
                }
                int statusCode = answer.StatusCode.Value;
                if (IsRedirect(statusCode) && answer.Location != null)
                {
                    current = answer.Location;
                    continue;
                }
                return new PageAnswer(
                    statusCode,
                    answer.Body,
                    answer.ContentType,
                    answer.Vary,
                    answer.XRobotsTag,
                    false,
                    current,
                    index);
            }
            return PageAnswer.Failed("The request was redirected more than " + limit + " times.");
        }

        private static async Task FetchPageAsync(
            int index,
            string url,
            Func<string, string?, int, Task<PageAnswer>> fetch,
            SeoAuditOptions options,
            SemaphoreSlim gate,
            PageAuditEntry?[] entries,
            string?[] bodies,
            CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                PageAnswer answer = await fetch(url, null, options.MaxPageBytes).ConfigureAwait(false);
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
                    pageReport.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page could not be fetched: " + answer.Failure, url));
                }
                else if (answer.statusCode != 200)
                {
                    pageReport.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page answered " + answer.statusCode + ".", url));
                }

                if (answer.RedirectCount > 0 && !string.Equals(finalUrl, url, StringComparison.Ordinal))
                {
                    pageReport.Add(new SeoFinding("audit.page.redirected", SeoSeverity.Info, "The page redirected to " + finalUrl + ".", url));
                }

                if (statusCode == 200)
                {
                    string? body = answer.Body;
                    if (body == null)
                    {
                        pageReport.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page answered 200 with no body.", url));
                    }
                    else
                    {
                        pageReport.AddRange(new MetaChecker().Check(body, url));
                        if (answer.XRobotsTag != null)
                        {
                            MetaChecker.CheckXRibots(pageReport, new[] { answer.XRobotsTag }, url);
                        }
                        AgentFileChecks.CheckJsonLd(body, url, pageReport);
                        bodies[index] = body;
                    }
                }

                entries[index] = new PageAuditEntry(url, finalUrl, statusCode, answer.RedirectCount, pageReport.Score, pageReport.Findings);
            }
            finally
            {
                gate.Release();
            }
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

            return new PageAuditSummary(
                pages.Count, skipped, failed, errors, warnings, info, top, worst, average, minimum, crossFindings);
        }

        /// <summary>
        /// Runs the site-wide checks once for a URL audit or a multi-page audit: robots, sitemap, link integrity, llms
        /// files, product feeds and Markdown negotiation. Returns the sitemap body when it was read, so the page crawl
        /// reads the sitemap once.
        /// </summary>
        private static async Task<string?> CheckSiteAsync(
            Func<string, string?, int, Task<PageAnswer>> fetch,
            Func<string, Task<SingleHopAnswer>> getOnce,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            Func<string, Task<ChildSitemapAnswer>> getSitemap,
            SeoAuditOptions options,
            SeoReport report,
            List<AuditResource> resources,
            string url,
            int pageStatusCode,
            bool checkLinks,
            CancellationToken cancellationToken)
        {
            string origin = Origin(url);
            await CheckAgentFileAsync(
                fetch, options, report, resources, origin, options.RobotsPath, AgentFileKind.Robots, options.MaxFileBytes,
                "audit.robots.missing", "robots.txt is missing, so crawlers get no policy.", SeoSeverity.Warning,
                text => AgentFileChecks.CheckRobots(text, options.RobotsPath, report), cancellationToken).ConfigureAwait(false);
            string? sitemapXml = await CheckAgentFileAsync(
                fetch, options, report, resources, origin, options.SitemapPath, AgentFileKind.Sitemap, options.MaxSitemapBytes,
                "audit.sitemap.missing", "No XML sitemap at the conventional path.", SeoSeverity.Warning,
                text => AgentFileChecks.CheckSitemap(text, options.SitemapPath, report), cancellationToken).ConfigureAwait(false);
            if (checkLinks && sitemapXml != null && options.CheckLinks && options.MaxUrls > 0)
            {
                await LinkIntegrityCheck.RunAsync(
                    getOnce, getBlocked, getSitemap, origin, sitemapXml, options, report, cancellationToken).ConfigureAwait(false);
            }
            await CheckAgentFileAsync(
                fetch, options, report, resources, origin, options.LlmsPath, AgentFileKind.Llms, options.MaxFileBytes,
                "audit.llms.missing", "No llms.txt, so agents get no curated index.", SeoSeverity.Info,
                text => AgentFileChecks.CheckLlms(text, options.LlmsPath, report), cancellationToken).ConfigureAwait(false);
            await CheckAgentFileAsync(
                fetch, options, report, resources, origin, options.LlmsJsonPath, AgentFileKind.LlmsJson, options.MaxFileBytes,
                "audit.llms-json.missing", "No llms.json beside llms.txt.", SeoSeverity.Info,
                text => AgentFileChecks.CheckLlmsJson(text, options.LlmsJsonPath, report), cancellationToken).ConfigureAwait(false);

            bool feedFound = false;
            for (int i = 0; i < options.FeedPaths.Length; i++)
            {
                string path = options.FeedPaths[i];
                PageAnswer answer = await fetch(Combine(origin, path), null, options.MaxFileBytes).ConfigureAwait(false);
                resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType, answer.Failure));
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

            if (options.CheckMarkdown && pageStatusCode == 200)
            {
                PageAnswer markdown = await fetch(url, "text/markdown", options.MaxPageBytes).ConfigureAwait(false);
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

            return sitemapXml;
        }

        /// <summary>
        /// Fetches one agent file, runs its check and returns the body when the file could be read and validated, so a
        /// later step (link integrity) reuses the same body instead of fetching the file twice. Every other outcome
        /// returns null.
        /// </summary>
        private static async Task<string?> CheckAgentFileAsync(Func<string, string?, int, Task<PageAnswer>> fetch, SeoAuditOptions options, SeoReport report, List<AuditResource> resources, string origin, string path, AgentFileKind kind, int maxBytes, string missingCode, string missingMessage, SeoSeverity missingSeverity, Action<string> check, CancellationToken cancellationToken)
        {
            PageAnswer answer = await fetch(Combine(origin, path), null, maxBytes).ConfigureAwait(false);
            resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType, answer.Failure));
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
                report.Add(new SeoFinding(missingCode, missingSeverity, missingMessage, path));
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

        /// <summary>
        /// Fetches a child sitemap of a sitemap index and returns its body, or why it could not be read, so the link
        /// integrity step can report the cause instead of dropping the child's URLs silently.
        /// </summary>
        private static async Task<ChildSitemapAnswer> GetChildSitemapAsync(Func<string, string?, int, Task<PageAnswer>> fetch, string url, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            PageAnswer answer = await fetch(url, null, options.MaxSitemapBytes).ConfigureAwait(false);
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

        /// <summary>
        /// Sends one GET and returns the answer, following redirects itself so every target can be checked before it
        /// is requested. A refused target is reported as blocked instead of being fetched.
        /// </summary>
        private static async Task<PageAnswer> GetAsync(HttpClient client, SeoAuditOptions options, string url, string? accept, int maxBytes, CancellationToken cancellationToken)
        {
            string current = url;
            int maxRedirects = Math.Max(0, options.MaxRedirects);
            for (int hop = 0; hop <= maxRedirects; hop++)
            {
                PageAnswer? blocked = await BlockedTargetAsync(current, options, cancellationToken).ConfigureAwait(false);
                if (blocked != null)
                {
                    return blocked;
                }
                try
                {
                    using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, current))
                    {
                        if (accept != null)
                        {
                            request.Headers.TryAddWithoutValidation("Accept", accept);
                        }
                        using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                        {
                            if (IsRedirect((int)response.StatusCode) && response.Headers.Location != null)
                            {
                                Uri next = response.Headers.Location.IsAbsoluteUri
                                    ? response.Headers.Location
                                    : new Uri(new Uri(current), response.Headers.Location);
                                current = next.ToString();
                                continue;
                            }

                            PageAnswer? unguarded = await UnguardedTargetAsync(response, current, options, cancellationToken).ConfigureAwait(false);
                            if (unguarded != null)
                            {
                                return unguarded;
                            }

                            CappedBody body = await ReadCappedAsync(response.Content, maxBytes, cancellationToken).ConfigureAwait(false);
                            MediaTypeHeaderValue? mediaType = response.Content.Headers.ContentType;
                            string? contentType = mediaType == null ? null : mediaType.ToString();
                            string? vary = response.Headers.TryGetValues("Vary", out IEnumerable<string>? values) ? string.Join(", ", values) : null;
                            string? xRobotsTag = response.Headers.TryGetValues("X-Robots-Tag", out IEnumerable<string>? robotsTags) ? string.Join(", ", robotsTags) : null;
                            return new PageAnswer((int)response.StatusCode, body.Text, contentType, vary, xRobotsTag, body.truncated);
                        }
                    }
                }
                catch (HttpRequestException exception)
                {
                    return PageAnswer.Failed(Describe(exception));
                }
                catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
                {
                    return PageAnswer.Failed("The request timed out: " + Describe(exception));
                }
                catch (IOException exception)
                {
                    return PageAnswer.Failed(Describe(exception));
                }
            }
            return PageAnswer.Failed("The request was redirected more than " + maxRedirects + " times.");
        }

        /// <summary>
        /// Sends one GET and returns the answer without following a redirect, so the caller sees the <c>3xx</c> and its
        /// <c>Location</c>. The host guard runs first and the body is capped exactly like <see cref="GetAsync"/>.
        /// </summary>
        private static async Task<SingleHopAnswer> GetOnceAsync(HttpClient client, SeoAuditOptions options, string url, int maxBytes, string? accept, CancellationToken cancellationToken)
        {
            SingleHopAnswer? blocked = await BlockedOnceAsync(url, options, cancellationToken).ConfigureAwait(false);
            if (blocked != null)
            {
                return blocked;
            }
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (accept != null)
                    {
                        request.Headers.TryAddWithoutValidation("Accept", accept);
                    }
                    using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                    {
                        int statusCode = (int)response.StatusCode;
                        string? location = null;
                        if (IsRedirect(statusCode) && response.Headers.Location != null)
                        {
                            Uri next = response.Headers.Location.IsAbsoluteUri
                                ? response.Headers.Location
                                : new Uri(new Uri(url), response.Headers.Location);
                            location = next.ToString();
                        }
                        string? body = null;
                        if (statusCode == 200)
                        {
                            CappedBody capped = await ReadCappedAsync(response.Content, maxBytes, cancellationToken).ConfigureAwait(false);
                            body = capped.Text;
                        }
                        MediaTypeHeaderValue? mediaType = response.Content.Headers.ContentType;
                        string? vary = response.Headers.TryGetValues("Vary", out IEnumerable<string>? varyValues) ? string.Join(", ", varyValues) : null;
                        string? xRobotsTag = response.Headers.TryGetValues("X-Robots-Tag", out IEnumerable<string>? robotValues) ? string.Join(", ", robotValues) : null;
                        return SingleHopAnswer.Answered(statusCode, location, mediaType == null ? null : mediaType.ToString(), body, vary, xRobotsTag);
                    }
                }
            }
            catch (HttpRequestException exception)
            {
                return SingleHopAnswer.Failed(Describe(exception));
            }
            catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                return SingleHopAnswer.Failed("The request timed out: " + Describe(exception));
            }
            catch (IOException exception)
            {
                return SingleHopAnswer.Failed(Describe(exception));
            }
        }

        /// <summary>
        /// The single-hop form of the host guard: a blocked answer carrying the guard's reason, or null when the target
        /// may be requested. A target that is not an absolute http or https URL is refused with that reason, so no
        /// caller has to invent one.
        /// </summary>
        private static async Task<SingleHopAnswer?> BlockedOnceAsync(string url, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            if (options.AllowPrivateHosts)
            {
                return null;
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                return SingleHopAnswer.Blocked("The target is not an absolute http or https URL.");
            }
            Uri parsed = new Uri(url);
            string host = parsed.DnsSafeHost.Trim('[', ']');
            try
            {
                await ResolveGuardedAsync(host, options, cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (HttpRequestException exception)
            {
                return SingleHopAnswer.Blocked(Describe(exception));
            }
        }

        /// <summary>The exception message, plus the inner one when there is one, for a finding or a resource row.</summary>
        private static string Describe(Exception exception)
        {
            Exception? inner = exception.InnerException;
            return inner == null ? exception.Message : exception.Message + " (" + inner.Message + ")";
        }

        /// <summary>
        /// Returns a blocked answer, carrying the guard's reason, when a target is not public, or null when it may be
        /// requested. A literal address is checked directly, a name is resolved and every answer must be public, so
        /// one private answer blocks it. A resolver failure is a refusal whose reason is reported, never a silent pass.
        /// </summary>
        private static async Task<PageAnswer?> BlockedTargetAsync(string url, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            if (options.AllowPrivateHosts)
            {
                return null;
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                return PageAnswer.Blocked(url, "The target is not an absolute http or https URL.");
            }
            Uri parsed = new Uri(url);
            string host = parsed.DnsSafeHost.Trim('[', ']');
            try
            {
                await ResolveGuardedAsync(host, options, cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (HttpRequestException exception)
            {
                return PageAnswer.Blocked(url, Describe(exception));
            }
        }

        /// <summary>
        /// Resolves a host and refuses the answer when any address is not public. A resolver failure is a refusal,
        /// never a pass. The default handler calls this again from its connect callback, so a name that rebinds
        /// between the pre-check and the connection still cannot reach a private address.
        /// </summary>
        /// <param name="host">The host name or literal address.</param>
        /// <param name="options">The options, including the resolver and AllowPrivateHosts.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The addresses that may be connected to.</returns>
        /// <exception cref="HttpRequestException">The host is private, unresolvable or has no addresses.</exception>
        internal static async Task<IReadOnlyList<IPAddress>> ResolveGuardedAsync(string host, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            return await AnointedAutomation.Shared.HostGuard.ResolveAsync(host, options.AllowPrivateHosts, options.ResolveHost, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// The default handler: no redirects, and a connect callback that resolves, validates and connects to the
        /// validated address, so DNS rebinding cannot move the connection to a private target.
        /// </summary>
        private static HttpMessageHandler CreateGuardedHandler(SeoAuditOptions options)
        {
            return AnointedAutomation.Shared.HostGuard.CreateHandler(options.AllowPrivateHosts, options.ResolveHost, null);
        }

        /// <summary>
        /// Catches a handler that followed a redirect itself: when the response came from another URI, that URI gets
        /// the same guard before the body is trusted.
        /// </summary>
        private static async Task<PageAnswer?> UnguardedTargetAsync(HttpResponseMessage response, string requested, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            HttpRequestMessage? sent = response.RequestMessage;
            Uri? finalUri = sent == null ? null : sent.RequestUri;
            if (finalUri == null || string.Equals(finalUri.ToString(), requested, StringComparison.Ordinal))
            {
                return null;
            }
            return await BlockedTargetAsync(finalUri.ToString(), options, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Reads a body only up to the byte limit, so an oversized answer is never buffered whole. One more byte is
        /// probed at the limit, so a body cut there is flagged as truncated instead of passing as complete.
        /// </summary>
        private static async Task<CappedBody> ReadCappedAsync(HttpContent content, int maxBytes, CancellationToken cancellationToken)
        {
            using (Stream stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            {
                using (MemoryStream buffer = new MemoryStream())
                {
                    byte[] chunk = new byte[8192];
                    while (buffer.Length < maxBytes)
                    {
                        int want = (int)Math.Min(chunk.Length, maxBytes - buffer.Length);
                        int read = await stream.ReadAsync(chunk.AsMemory(0, want), cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            break;
                        }
                        buffer.Write(chunk, 0, read);
                    }
                    bool truncated = false;
                    if (buffer.Length >= maxBytes)
                    {
                        int extra = await stream.ReadAsync(chunk.AsMemory(0, 1), cancellationToken).ConfigureAwait(false);
                        truncated = extra > 0;
                    }
                    return new CappedBody(Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length), truncated);
                }
            }
        }

        private static SeoFinding BlockedFinding(PageAnswer answer)
        {
            string url = answer.BlockedUrl == null ? string.Empty : answer.BlockedUrl;
            return new SeoFinding(
                "audit.fetch.blocked",
                SeoSeverity.Error,
                "The audit refused to fetch " + url + " because it is not a public http or https address: " + answer.Failure,
                url);
        }

        private static SeoFinding FetchFailedFinding(string path, string failure)
        {
            return new SeoFinding(
                "audit.fetch.failed",
                SeoSeverity.Warning,
                "The audit could not fetch " + path + ", so it was not checked: " + failure,
                path);
        }

        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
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

        private static string Combine(string origin, string path)
        {
            return path.StartsWith("/", StringComparison.Ordinal) ? origin + path : origin + "/" + path;
        }

        private sealed class PageAnswer
        {
            internal PageAnswer(int statusCode, string? body, string? contentType, string? vary, string? xRobotsTag, bool truncated)
            {
                this.statusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Vary = vary;
                XRobotsTag = xRobotsTag;
                this.truncated = truncated;
                FinalUrl = string.Empty;
            }

            internal PageAnswer(int statusCode, string? body, string? contentType, string? vary, string? xRobotsTag, bool truncated, string finalUrl, int redirectCount)
                : this(statusCode, body, contentType, vary, xRobotsTag, truncated)
            {
                FinalUrl = finalUrl;
                RedirectCount = redirectCount;
            }

            private PageAnswer(string failure, string? blockedUrl)
            {
                statusCode = 0;
                Body = null;
                Failure = failure;
                BlockedUrl = blockedUrl;
                FinalUrl = string.Empty;
            }

            internal int statusCode { get; }

            /// <summary>The body when one was read; null when the answer carried none.</summary>
            internal string? Body { get; }
            internal string? ContentType { get; }
            internal string? Vary { get; }
            internal string? XRobotsTag { get; }

            /// <summary>True when the body was cut at the byte cap.</summary>
            internal bool truncated { get; }

            /// <summary>The URL that answered, after any redirects; empty when it was not followed through a cache.</summary>
            internal string FinalUrl { get; }

            /// <summary>How many redirects were followed; zero when it was not followed through a cache.</summary>
            internal int RedirectCount { get; }

            /// <summary>Why the request failed or was refused; null when it was answered.</summary>
            internal string? Failure { get; }

            /// <summary>The URL the host guard refused; null when nothing was refused.</summary>
            internal string? BlockedUrl { get; }

            internal static PageAnswer Failed(string failure)
            {
                return new PageAnswer(failure, null);
            }

            internal static PageAnswer Blocked(string url, string reason)
            {
                return new PageAnswer(reason, url);
            }
        }

        private readonly struct CappedBody
        {
            internal CappedBody(string text, bool truncated)
            {
                Text = text;
                this.truncated = truncated;
            }

            internal string Text { get; }

            internal bool truncated { get; }
        }
    }
}
