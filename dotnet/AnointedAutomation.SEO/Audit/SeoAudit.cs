// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Meta;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>One resource the audit fetched, and what came back.</summary>
    public sealed class AuditResource
    {
        /// <summary>Creates a resource record.</summary>
        /// <param name="path">The path or URL that was requested.</param>
        /// <param name="statusCode">The HTTP status code, or 0 when the request failed.</param>
        /// <param name="contentType">The response content type, when there was one.</param>
        public AuditResource(string path, int statusCode, string? contentType = null)
        {
            Path = path;
            this.statusCode = statusCode;
            ContentType = contentType;
        }

        /// <summary>The path or URL that was requested.</summary>
        public string Path { get; }

        /// <summary>The HTTP status code, or 0 when the request failed.</summary>
        public int statusCode { get; }

        /// <summary>The response content type, when there was one.</summary>
        public string? ContentType { get; }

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
                text.AppendLine("  " + Resources[i].Path + " -> " + Resources[i].statusCode + (Resources[i].ContentType is null ? string.Empty : " (" + Resources[i].ContentType + ")"));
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
                resources.Add(new { path = Resources[i].Path, status = Resources[i].statusCode, contentType = Resources[i].ContentType, found = Resources[i].Found });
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
        /// <param name="client">The client used for every request. Tests pass one over a stub handler.</param>
        /// <param name="options">Overrides for the conventional paths.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <returns>The scored audit.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute http or https URL.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
        public static async Task<SeoAuditResult> CheckAsync(string url, HttpClient client, SeoAuditOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (client is null)
            {
                throw new ArgumentNullException(nameof(client));
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                throw new ArgumentException("The audit needs an absolute http or https URL.", nameof(url));
            }
            options ??= new SeoAuditOptions();
            SeoReport report = new SeoReport();
            List<AuditResource> resources = new List<AuditResource>();

            PageAnswer page = await GetAsync(client, url, null, 400000, cancellationToken).ConfigureAwait(false);
            resources.Add(new AuditResource(url, page.statusCode, page.ContentType));
            if (page.statusCode != 200)
            {
                report.Add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, "The audited page answered " + page.statusCode + ".", url));
            }
            else
            {
                report.AddRange(new MetaChecker().Check(page.Body, url));
                if (page.XRobotsTag is not null)
                {
                    MetaChecker.CheckXRibots(report, new[] { page.XRobotsTag }, url);
                }
                AgentFileChecks.CheckJsonLd(page.Body, url, report);
            }

            string origin = Origin(url);
            await CheckAgentFileAsync(
                client, report, resources, origin, options.RobotsPath, AgentFileKind.Robots,
                "audit.robots.missing", "robots.txt is missing, so crawlers get no policy.", SeoSeverity.Warning,
                text => AgentFileChecks.CheckRobots(text, options.RobotsPath, report), cancellationToken).ConfigureAwait(false);
            await CheckAgentFileAsync(
                client, report, resources, origin, options.SitemapPath, AgentFileKind.Sitemap,
                "audit.sitemap.missing", "No XML sitemap at the conventional path.", SeoSeverity.Warning,
                text => AgentFileChecks.CheckSitemap(text, options.SitemapPath, report), cancellationToken).ConfigureAwait(false);
            await CheckAgentFileAsync(
                client, report, resources, origin, options.LlmsPath, AgentFileKind.Llms,
                "audit.llms.missing", "No llms.txt, so agents get no curated index.", SeoSeverity.Info,
                text => AgentFileChecks.CheckLlms(text, options.LlmsPath, report), cancellationToken).ConfigureAwait(false);
            await CheckAgentFileAsync(
                client, report, resources, origin, options.LlmsJsonPath, AgentFileKind.LlmsJson,
                "audit.llms-json.missing", "No llms.json beside llms.txt.", SeoSeverity.Info,
                text => AgentFileChecks.CheckLlmsJson(text, options.LlmsJsonPath, report), cancellationToken).ConfigureAwait(false);

            bool feedFound = false;
            for (int i = 0; i < options.FeedPaths.Length; i++)
            {
                string path = options.FeedPaths[i];
                PageAnswer answer = await GetAsync(client, Combine(origin, path), null, 4000000, cancellationToken).ConfigureAwait(false);
                resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType));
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
                PageAnswer markdown = await GetAsync(client, url, "text/markdown", 400000, cancellationToken).ConfigureAwait(false);
                bool served = markdown.ContentType is not null && markdown.ContentType.IndexOf("text/markdown", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!served)
                {
                    report.Add(new SeoFinding("markdown.negotiation.missing", SeoSeverity.Info, "Accept: text/markdown is not served a Markdown representation.", url));
                }
                else if (markdown.Vary is null || markdown.Vary.IndexOf("Accept", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    report.Add(new SeoFinding("markdown.vary.missing", SeoSeverity.Warning, "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.", url));
                }
            }

            return new SeoAuditResult(url, report, resources);
        }

        private static async Task CheckAgentFileAsync(HttpClient client, SeoReport report, List<AuditResource> resources, string origin, string path, AgentFileKind kind, string missingCode, string missingMessage, SeoSeverity missingSeverity, Action<string> check, CancellationToken cancellationToken)
        {
            PageAnswer? answer = await GetAgentFileAsync(client, origin, path, resources, cancellationToken).ConfigureAwait(false);
            if (answer is null)
            {
                report.Add(new SeoFinding(missingCode, missingSeverity, missingMessage, path));
                return;
            }
            if (AgentFileChecks.IsHtmlResponse(answer.ContentType, answer.Body))
            {
                AgentFileChecks.AddSoftNotFound(report, kind, path);
                return;
            }
            check(answer.Body);
        }

        private static async Task<PageAnswer?> GetAgentFileAsync(HttpClient client, string origin, string path, List<AuditResource> resources, CancellationToken cancellationToken)
        {
            PageAnswer answer = await GetAsync(client, Combine(origin, path), null, 4000000, cancellationToken).ConfigureAwait(false);
            resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType));
            return answer.statusCode == 200 ? answer : null;
        }

        private static async Task<PageAnswer> GetAsync(HttpClient client, string url, string? accept, int maxBytes, CancellationToken cancellationToken)
        {
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (accept is not null)
                    {
                        request.Headers.TryAddWithoutValidation("Accept", accept);
                    }
                    using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false))
                    {
                        string body = string.Empty;
                        if (response.Content is not null)
                        {
                            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                            if (body.Length > maxBytes)
                            {
                                body = body.Substring(0, maxBytes);
                            }
                        }
                        string? contentType = response.Content?.Headers.ContentType?.ToString();
                        string? vary = response.Headers.TryGetValues("Vary", out IEnumerable<string>? values) ? string.Join(", ", values) : null;
                        string? xRobotsTag = response.Headers.TryGetValues("X-Robots-Tag", out IEnumerable<string>? robotsTags) ? string.Join(", ", robotsTags) : null;
                        return new PageAnswer((int)response.StatusCode, body, contentType, vary, xRobotsTag);
                    }
                }
            }
            catch (HttpRequestException)
            {
                return new PageAnswer(0, string.Empty, null, null);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new PageAnswer(0, string.Empty, null, null);
            }
        }

        private static bool IsAbsoluteHttpUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
                && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps);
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
            internal PageAnswer(int statusCode, string body, string? contentType, string? vary, string? xRobotsTag = null)
            {
                this.statusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Vary = vary;
                XRobotsTag = xRobotsTag;
            }

            internal int statusCode { get; }
            internal string Body { get; }
            internal string? ContentType { get; }
            internal string? Vary { get; }
            internal string? XRobotsTag { get; }
        }
    }
}
