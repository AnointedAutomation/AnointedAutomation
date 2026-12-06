// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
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

        /// <summary>Maximum bytes read from the audited page; a longer body is cut at the limit.</summary>
        public int MaxPageBytes { get; set; } = 400000;

        /// <summary>Maximum bytes read from each agent file or feed; a longer body is cut at the limit.</summary>
        public int MaxFileBytes { get; set; } = 4000000;

        /// <summary>Maximum redirects followed; every hop is re-checked against the host guard.</summary>
        public int MaxRedirects { get; set; } = 5;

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
                text.AppendLine("  " + Resources[i].Path + " -> " + Resources[i].statusCode + (Resources[i].ContentType == null ? string.Empty : " (" + Resources[i].ContentType + ")"));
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
        /// <param name="options">Overrides for the conventional paths, the host policy and the body limits.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <returns>The scored audit.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute http or https URL.</exception>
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
            SeoReport report = new SeoReport();
            List<AuditResource> resources = new List<AuditResource>();

            bool ownsHandler = options.Handler == null;
            HttpMessageHandler handler = options.Handler == null ? CreateGuardedHandler(options) : options.Handler;
            using (HttpClient client = new HttpClient(handler, disposeHandler: ownsHandler))
            {
                PageAnswer page = await GetAsync(client, options, url, null, options.MaxPageBytes, cancellationToken).ConfigureAwait(false);
                resources.Add(new AuditResource(url, page.statusCode, page.ContentType));
                if (page.BlockedUrl != null)
                {
                    report.Add(BlockedFinding(page.BlockedUrl));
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
                    client, options, report, resources, origin, options.RobotsPath, AgentFileKind.Robots,
                    "audit.robots.missing", "robots.txt is missing, so crawlers get no policy.", SeoSeverity.Warning,
                    text => AgentFileChecks.CheckRobots(text, options.RobotsPath, report), cancellationToken).ConfigureAwait(false);
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.SitemapPath, AgentFileKind.Sitemap,
                    "audit.sitemap.missing", "No XML sitemap at the conventional path.", SeoSeverity.Warning,
                    text => AgentFileChecks.CheckSitemap(text, options.SitemapPath, report), cancellationToken).ConfigureAwait(false);
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.LlmsPath, AgentFileKind.Llms,
                    "audit.llms.missing", "No llms.txt, so agents get no curated index.", SeoSeverity.Info,
                    text => AgentFileChecks.CheckLlms(text, options.LlmsPath, report), cancellationToken).ConfigureAwait(false);
                await CheckAgentFileAsync(
                    client, options, report, resources, origin, options.LlmsJsonPath, AgentFileKind.LlmsJson,
                    "audit.llms-json.missing", "No llms.json beside llms.txt.", SeoSeverity.Info,
                    text => AgentFileChecks.CheckLlmsJson(text, options.LlmsJsonPath, report), cancellationToken).ConfigureAwait(false);

                bool feedFound = false;
                for (int i = 0; i < options.FeedPaths.Length; i++)
                {
                    string path = options.FeedPaths[i];
                    PageAnswer answer = await GetAsync(client, options, Combine(origin, path), null, options.MaxFileBytes, cancellationToken).ConfigureAwait(false);
                    resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType));
                    if (answer.BlockedUrl != null)
                    {
                        report.Add(BlockedFinding(answer.BlockedUrl));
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
                        report.Add(BlockedFinding(markdown.BlockedUrl));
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

        private static async Task CheckAgentFileAsync(HttpClient client, SeoAuditOptions options, SeoReport report, List<AuditResource> resources, string origin, string path, AgentFileKind kind, string missingCode, string missingMessage, SeoSeverity missingSeverity, Action<string> check, CancellationToken cancellationToken)
        {
            PageAnswer answer = await GetAsync(client, options, Combine(origin, path), null, options.MaxFileBytes, cancellationToken).ConfigureAwait(false);
            resources.Add(new AuditResource(path, answer.statusCode, answer.ContentType));
            if (answer.BlockedUrl != null)
            {
                report.Add(BlockedFinding(answer.BlockedUrl));
                return;
            }
            if (answer.statusCode != 200)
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
                string? blocked = await BlockedTargetAsync(current, options, cancellationToken).ConfigureAwait(false);
                if (blocked != null)
                {
                    return PageAnswer.Blocked(blocked);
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

                            string? unguarded = await UnguardedTargetAsync(response, current, options, cancellationToken).ConfigureAwait(false);
                            if (unguarded != null)
                            {
                                return PageAnswer.Blocked(unguarded);
                            }

                            string body = await ReadCappedAsync(response.Content, maxBytes, cancellationToken).ConfigureAwait(false);
                            string? contentType = response.Content?.Headers.ContentType?.ToString();
                            string? vary = response.Headers.TryGetValues("Vary", out IEnumerable<string>? values) ? string.Join(", ", values) : null;
                            string? xRobotsTag = response.Headers.TryGetValues("X-Robots-Tag", out IEnumerable<string>? robotsTags) ? string.Join(", ", robotsTags) : null;
                            return new PageAnswer((int)response.StatusCode, body, contentType, vary, xRobotsTag);
                        }
                    }
                }
                catch (HttpRequestException)
                {
                    return PageAnswer.Failed;
                }
                catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return PageAnswer.Failed;
                }
                catch (IOException)
                {
                    return PageAnswer.Failed;
                }
            }
            return PageAnswer.Failed;
        }

        /// <summary>
        /// Returns the URL to report when a target is not public, or null when it may be requested. A literal address
        /// is checked directly, a name is resolved and every answer must be public, so one private answer blocks it.
        /// </summary>
        private static async Task<string?> BlockedTargetAsync(string url, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            if (options.AllowPrivateHosts)
            {
                return null;
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                return url;
            }
            Uri parsed = new Uri(url);
            string host = parsed.DnsSafeHost.Trim('[', ']');
            try
            {
                await ResolveGuardedAsync(host, options, cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (HttpRequestException)
            {
                return url;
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
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new HttpRequestException("The host is empty.");
            }
            IPAddress? literal;
            if (IPAddress.TryParse(host.Trim('[', ']'), out literal))
            {
                if (!options.AllowPrivateHosts && IsBlockedAddress(literal))
                {
                    throw new HttpRequestException("The host " + host + " is not a public address.");
                }
                return new IPAddress[] { literal };
            }
            if (!options.AllowPrivateHosts && IsBlockedHostName(host))
            {
                throw new HttpRequestException("The host " + host + " is not a public host name.");
            }
            IReadOnlyList<IPAddress> addresses;
            try
            {
                addresses = options.ResolveHost != null
                    ? await options.ResolveHost(host, cancellationToken).ConfigureAwait(false)
                    : await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                throw new HttpRequestException("The host " + host + " could not be resolved.", ex);
            }
            catch (ArgumentException ex)
            {
                throw new HttpRequestException("The host " + host + " could not be resolved.", ex);
            }
            if (addresses == null || addresses.Count == 0)
            {
                throw new HttpRequestException("The host " + host + " did not resolve to an address.");
            }
            if (!options.AllowPrivateHosts)
            {
                for (int i = 0; i < addresses.Count; i++)
                {
                    if (IsBlockedAddress(addresses[i]))
                    {
                        throw new HttpRequestException("The host " + host + " resolves to a non-public address.");
                    }
                }
            }
            return addresses;
        }

        /// <summary>
        /// The default handler: no redirects, and a connect callback that resolves, validates and connects to the
        /// validated address, so DNS rebinding cannot move the connection to a private target.
        /// </summary>
        private static HttpMessageHandler CreateGuardedHandler(SeoAuditOptions options)
        {
            SocketsHttpHandler handler = new SocketsHttpHandler { AllowAutoRedirect = false };
            handler.ConnectCallback = async (context, cancellationToken) =>
            {
                IReadOnlyList<IPAddress> addresses = await ResolveGuardedAsync(context.DnsEndPoint.Host, options, cancellationToken).ConfigureAwait(false);
                Exception? last = null;
                for (int i = 0; i < addresses.Count; i++)
                {
                    Socket socket = new Socket(addresses[i].AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    try
                    {
                        await socket.ConnectAsync(new IPEndPoint(addresses[i], context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch (OperationCanceledException)
                    {
                        socket.Dispose();
                        throw;
                    }
                    catch (SocketException ex)
                    {
                        socket.Dispose();
                        last = ex;
                    }
                }
                throw new HttpRequestException("No validated address for " + context.DnsEndPoint.Host + " could be reached.", last);
            };
            return handler;
        }

        /// <summary>
        /// Catches a handler that followed a redirect itself: when the response came from another URI, that URI gets
        /// the same guard before the body is trusted.
        /// </summary>
        private static async Task<string?> UnguardedTargetAsync(HttpResponseMessage response, string requested, SeoAuditOptions options, CancellationToken cancellationToken)
        {
            Uri? finalUri = response.RequestMessage?.RequestUri;
            if (finalUri == null || string.Equals(finalUri.ToString(), requested, StringComparison.Ordinal))
            {
                return null;
            }
            return await BlockedTargetAsync(finalUri.ToString(), options, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>True for loopback, private, link-local, multicast and other addresses a scan must not reach.</summary>
        /// <param name="address">The address to classify.</param>
        /// <returns>True when the address is not a public internet address.</returns>
        internal static bool IsBlockedAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] octets = address.GetAddressBytes();
                return octets[0] == 0
                    || octets[0] == 10
                    || octets[0] == 127
                    || (octets[0] == 100 && (octets[1] & 0xC0) == 64)
                    || (octets[0] == 169 && octets[1] == 254)
                    || (octets[0] == 172 && (octets[1] & 0xF0) == 16)
                    || (octets[0] == 192 && octets[1] == 168)
                    || (octets[0] == 192 && octets[1] == 0 && (octets[2] == 0 || octets[2] == 2))
                    || (octets[0] == 198 && (octets[1] & 0xFE) == 18)
                    || (octets[0] == 198 && octets[1] == 51 && octets[2] == 100)
                    || (octets[0] == 203 && octets[1] == 0 && octets[2] == 113)
                    || octets[0] >= 224;
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                byte[] groups = address.GetAddressBytes();
                if (groups[0] == 0 && groups[1] == 0x64 && groups[2] == 0xFF && groups[3] == 0x9B && OnlyZeros(groups, 4, 12))
                {
                    return IsBlockedAddress(new IPAddress(new byte[] { groups[12], groups[13], groups[14], groups[15] }));
                }
                if (groups[0] == 0x20 && groups[1] == 0x02)
                {
                    return IsBlockedAddress(new IPAddress(new byte[] { groups[2], groups[3], groups[4], groups[5] }));
                }
                if (OnlyZeros(groups, 0, 12))
                {
                    return true;
                }
                if (address.Equals(IPAddress.IPv6Loopback) || address.Equals(IPAddress.IPv6Any))
                {
                    return true;
                }
                return (groups[0] & 0xFE) == 0xFC
                    || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0x80)
                    || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0xC0)
                    || groups[0] == 0xFF;
            }
            return true;
        }

        private static bool OnlyZeros(byte[] bytes, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (bytes[i] != 0)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>True for names that never identify a public site.</summary>
        private static bool IsBlockedHostName(string host)
        {
            string name = host.TrimEnd('.').ToLowerInvariant();
            if (name.Length == 0)
            {
                return true;
            }
            if (string.Equals(name, "localhost", StringComparison.Ordinal) || string.Equals(name, "localhost.localdomain", StringComparison.Ordinal) || string.Equals(name, "ip6-localhost", StringComparison.Ordinal) || string.Equals(name, "ip6-loopback", StringComparison.Ordinal) || string.Equals(name, "metadata", StringComparison.Ordinal))
            {
                return true;
            }
            return name.EndsWith(".localhost", StringComparison.Ordinal)
                || name.EndsWith(".local", StringComparison.Ordinal)
                || name.EndsWith(".localdomain", StringComparison.Ordinal)
                || name.EndsWith(".internal", StringComparison.Ordinal)
                || name.EndsWith(".home.arpa", StringComparison.Ordinal)
                || name.EndsWith(".lan", StringComparison.Ordinal);
        }

        /// <summary>Reads a body only up to the byte limit, so an oversized answer is never buffered whole.</summary>
        private static async Task<string> ReadCappedAsync(HttpContent? content, int maxBytes, CancellationToken cancellationToken)
        {
            if (content == null || maxBytes <= 0)
            {
                return string.Empty;
            }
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
                    return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
                }
            }
        }

        private static SeoFinding BlockedFinding(string url)
        {
            return new SeoFinding(
                "audit.fetch.blocked",
                SeoSeverity.Error,
                "The audit refused to fetch " + url + " because it is not a public http or https address.",
                url);
        }

        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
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
            internal PageAnswer(int statusCode, string body, string? contentType, string? vary, string? xRobotsTag = null, string? blockedUrl = null)
            {
                this.statusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Vary = vary;
                XRobotsTag = xRobotsTag;
                BlockedUrl = blockedUrl;
            }

            internal int statusCode { get; }
            internal string Body { get; }
            internal string? ContentType { get; }
            internal string? Vary { get; }
            internal string? XRobotsTag { get; }
            internal string? BlockedUrl { get; }

            internal static PageAnswer Failed { get { return new PageAnswer(0, string.Empty, null, null); } }

            internal static PageAnswer Blocked(string url)
            {
                return new PageAnswer(0, string.Empty, null, null, null, url);
            }
        }
    }
}
