// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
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
                else
                {
                    report.AddRange(new MetaChecker().Check(page.Body, url));
                    if (page.XRobotsTag != null)
                    {
                        MetaChecker.CheckXRibots(report, new[] { page.XRobotsTag }, url);
                    }
                    AgentFileChecks.CheckJsonLd(page.Body, url, report);
                }

                string origin = Origin(url);
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.RobotsPath, AgentFileKind.Robots, options.MaxFileBytes,
                    "audit.robots.missing", "robots.txt is missing, so crawlers get no policy.", SeoSeverity.Warning,
                    text => AgentFileChecks.CheckRobots(text, options.RobotsPath, report), cancellationToken).ConfigureAwait(false);
                string? sitemapXml = await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.SitemapPath, AgentFileKind.Sitemap, options.MaxSitemapBytes,
                    "audit.sitemap.missing", "No XML sitemap at the conventional path.", SeoSeverity.Warning,
                    text => AgentFileChecks.CheckSitemap(text, options.SitemapPath, report), cancellationToken).ConfigureAwait(false);
                if (sitemapXml != null && options.CheckLinks && options.MaxUrls > 0)
                {
                    await LinkIntegrityCheck.RunAsync(
                        target => GetOnceAsync(client, options, target, options.MaxPageBytes, cancellationToken),
                        target => BlockedOnceAsync(target, options, cancellationToken),
                        child => GetChildSitemapAsync(client, options, child, cancellationToken),
                        origin, sitemapXml, options, report, cancellationToken).ConfigureAwait(false);
                }
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.LlmsPath, AgentFileKind.Llms, options.MaxFileBytes,
                    "audit.llms.missing", "No llms.txt, so agents get no curated index.", SeoSeverity.Info,
                    text => AgentFileChecks.CheckLlms(text, options.LlmsPath, report), cancellationToken).ConfigureAwait(false);
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.LlmsJsonPath, AgentFileKind.LlmsJson, options.MaxFileBytes,
                    "audit.llms-json.missing", "No llms.json beside llms.txt.", SeoSeverity.Info,
                    text => AgentFileChecks.CheckLlmsJson(text, options.LlmsJsonPath, report), cancellationToken).ConfigureAwait(false);

                bool feedFound = false;
                for (int i = 0; i < options.FeedPaths.Length; i++)
                {
                    string path = options.FeedPaths[i];
                    PageAnswer answer = await GetAsync(client, options, Combine(origin, path), null, options.MaxFileBytes, cancellationToken).ConfigureAwait(false);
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

                if (options.CheckMarkdown && page.statusCode == 200)
                {
                    PageAnswer markdown = await GetAsync(client, options, url, "text/markdown", options.MaxPageBytes, cancellationToken).ConfigureAwait(false);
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
            }

            return new SeoAuditResult(url, report, resources);
        }

        /// <summary>
        /// Fetches one agent file, runs its check and returns the body when the file could be read and validated, so a
        /// later step (link integrity) reuses the same body instead of fetching the file twice. Every other outcome
        /// returns null.
        /// </summary>
        private static async Task<string?> CheckAgentFileAsync(HttpClient client, SeoAuditOptions options, SeoReport report, List<AuditResource> resources, string origin, string path, AgentFileKind kind, int maxBytes, string missingCode, string missingMessage, SeoSeverity missingSeverity, Action<string> check, CancellationToken cancellationToken)
        {
            PageAnswer answer = await GetAsync(client, options, Combine(origin, path), null, maxBytes, cancellationToken).ConfigureAwait(false);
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
        private static async Task<ChildSitemapAnswer> GetChildSitemapAsync(HttpClient client, SeoAuditOptions options, string url, CancellationToken cancellationToken)
        {
            PageAnswer answer = await GetAsync(client, options, url, null, options.MaxSitemapBytes, cancellationToken).ConfigureAwait(false);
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
        private static async Task<SingleHopAnswer> GetOnceAsync(HttpClient client, SeoAuditOptions options, string url, int maxBytes, CancellationToken cancellationToken)
        {
            SingleHopAnswer? blocked = await BlockedOnceAsync(url, options, cancellationToken).ConfigureAwait(false);
            if (blocked != null)
            {
                return blocked;
            }
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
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
                    return SingleHopAnswer.Answered(statusCode, location, mediaType == null ? null : mediaType.ToString(), body);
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
            internal PageAnswer(int statusCode, string body, string? contentType, string? vary, string? xRobotsTag, bool truncated)
            {
                this.statusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Vary = vary;
                XRobotsTag = xRobotsTag;
                this.truncated = truncated;
            }

            private PageAnswer(string failure, string? blockedUrl)
            {
                statusCode = 0;
                Body = string.Empty;
                Failure = failure;
                BlockedUrl = blockedUrl;
            }

            internal int statusCode { get; }
            internal string Body { get; }
            internal string? ContentType { get; }
            internal string? Vary { get; }
            internal string? XRobotsTag { get; }

            /// <summary>True when the body was cut at the byte cap.</summary>
            internal bool truncated { get; }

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
