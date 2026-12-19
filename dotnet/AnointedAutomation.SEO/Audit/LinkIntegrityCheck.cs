// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>The inputs of one link integrity run.</summary>
    internal sealed class LinkRunContext
    {
        /// <summary>Creates a run context.</summary>
        /// <param name="getOnce">One request that does not follow a redirect.</param>
        /// <param name="getBlocked">The host guard's answer for a target, or null when it may be requested.</param>
        /// <param name="origin">The audited origin.</param>
        /// <param name="options">The audit options.</param>
        /// <param name="report">The report to add findings to.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        internal LinkRunContext(
            Func<string, Task<SingleHopAnswer>> getOnce,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            string origin,
            SeoAuditOptions options,
            SeoReport report,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(getOnce);
            ArgumentNullException.ThrowIfNull(getBlocked);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(report);
            GetOnce = getOnce;
            GetBlocked = getBlocked;
            Origin = origin;
            Options = options;
            Report = report;
            CancellationToken = cancellationToken;
        }

        /// <summary>Cancels the requests.</summary>
        internal CancellationToken CancellationToken { get; }

        /// <summary>The host guard's answer for a target, or null when it may be requested.</summary>
        internal Func<string, Task<SingleHopAnswer?>> GetBlocked { get; }

        /// <summary>One request that does not follow a redirect.</summary>
        internal Func<string, Task<SingleHopAnswer>> GetOnce { get; }

        /// <summary>The audit options.</summary>
        internal SeoAuditOptions Options { get; }

        /// <summary>The audited origin.</summary>
        internal string Origin { get; }

        /// <summary>The report to add findings to.</summary>
        internal SeoReport Report { get; }
    }

    /// <summary>
    /// Checks link integrity for the live audit: every sitemap URL must answer 200 without a redirect, every declared
    /// canonical must answer 200 without a redirect, and a redirect that points at a page whose canonical points back
    /// (or two pages whose canonicals point at each other) is a loop. Every request goes through the caller's
    /// single-hop fetch, so nothing here can follow a redirect past the host guard.
    /// </summary>
    internal static class LinkIntegrityCheck
    {

        private const string AnsweredText = " answered ";

        /// <summary>How many child sitemaps of a sitemap index are read, at most.</summary>
        internal const int MaxChildSitemaps = 5;

        private const string SitemapUrlPrefix = "The sitemap URL ";

        /// <summary>
        /// Reads the page URLs of a sitemap: a urlset's entries, or up to <see cref="MaxChildSitemaps"/> child sitemaps
        /// of a sitemap index, in document order and without duplicates.
        /// </summary>
        internal static async Task<List<string>> ReadPageUrlsAsync(Func<string, Task<ChildSitemapAnswer>> getSitemap, string sitemapXml, SeoReport report)
        {
            List<string> urls = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            SitemapDocument sitemap = new SitemapDocument();
            if (!sitemap.TryRead(sitemapXml))
            {
                return urls;
            }
            if (string.Equals(sitemap.Root, "sitemapindex", StringComparison.OrdinalIgnoreCase))
            {
                await ReadChildSitemapsAsync(getSitemap, sitemap.Locs, urls, seen, report).ConfigureAwait(false);
                return urls;
            }
            if (string.Equals(sitemap.Root, "urlset", StringComparison.OrdinalIgnoreCase))
            {
                AddUnique(sitemap.Locs, urls, seen);
            }
            return urls;
        }

        /// <summary>
        /// Reads the sitemap's page URLs and checks the first <see cref="SeoAuditOptions.MaxUrls"/> of them, then adds
        /// the findings to the context's report in sitemap order, whatever order the requests finished in.
        /// </summary>
        /// <param name="context">The run inputs, including the audited origin, options, report and cancellation token.</param>
        /// <param name="getSitemap">Fetches a child sitemap: its body, or why it could not be read.</param>
        /// <param name="sitemapXml">The sitemap body the audit already fetched.</param>
        internal static async Task RunAsync(LinkRunContext context, Func<string, Task<ChildSitemapAnswer>> getSitemap, string sitemapXml)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(getSitemap);
            List<string> urls = await ReadPageUrlsAsync(getSitemap, sitemapXml, context.Report).ConfigureAwait(false);
            await RunAsync(context, urls).ConfigureAwait(false);
        }

        /// <summary>
        /// Checks a page URL list that the caller already read, so the multi-page audit and its link integrity step share
        /// one reading of the sitemap. A URL on another host is reported and never requested.
        /// </summary>
        /// <param name="context">The run inputs, including the audited origin, options, report and cancellation token.</param>
        /// <param name="urls">The page URLs to check, in order.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static async Task RunAsync(LinkRunContext context, List<string> urls)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(urls);
            if (urls.Count == 0)
            {
                return;
            }
            int limit = context.Options.MaxUrls < urls.Count ? context.Options.MaxUrls : urls.Count;
            if (limit <= 0)
            {
                return;
            }
            List<PendingFinding>?[] results = await CheckUrlsAsync(context, urls, limit).ConfigureAwait(false);
            ReportOrderedFindings(context.Report, results);
            ReportCapped(context.Report, urls.Count, limit);
        }

        /// <summary>
        /// A URL key for comparison: the fragment removed, the scheme and host lowercased, and the path, query and
        /// trailing slash kept ordinal, so <c>/services</c> and <c>/services/</c> are different URLs.
        /// </summary>
        /// <param name="url">The absolute URL to normalize.</param>
        /// <returns>The key, or null when the value is not an absolute URL.</returns>
        internal static string? TryNormalize(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed))
            {
                return null;
            }
            UriBuilder builder = new UriBuilder(parsed);
            builder.Fragment = string.Empty;
            builder.Host = builder.Host.ToLowerInvariant();
            builder.Scheme = builder.Scheme.ToLowerInvariant();
            return builder.Uri.ToString();
        }

        /// <summary>Adds a finding with no cycle key.</summary>
        private static void Add(List<PendingFinding> findings, string code, SeoSeverity severity, string message, string page)
        {
            findings.Add(new PendingFinding(new SeoFinding(code, severity, message, page), null));
        }

        /// <summary>Adds the shared blocked finding, so a refused target has one cause and one code.</summary>
        private static void AddBlocked(List<PendingFinding> findings, string url, string? reason)
        {
            findings.Add(new PendingFinding(BlockedFinding(url, reason), null));
        }

        /// <summary>Adds a loop finding with a key, so one cycle is reported once however many of its URLs are audited.</summary>
        private static void AddLoop(List<PendingFinding> findings, LoopSpec loop)
        {
            string? firstKey = TryNormalize(loop.First);
            string? secondKey = TryNormalize(loop.Second);
            if (firstKey == null || secondKey == null)
            {
                findings.Add(new PendingFinding(new SeoFinding(loop.Code, loop.Severity, loop.Message, loop.Page), null));
                return;
            }
            string key = string.CompareOrdinal(firstKey, secondKey) <= 0
                ? loop.Prefix + "|" + firstKey + "|" + secondKey
                : loop.Prefix + "|" + secondKey + "|" + firstKey;
            findings.Add(new PendingFinding(new SeoFinding(loop.Code, loop.Severity, loop.Message, loop.Page), key));
        }

        /// <summary>Appends the absolute http or https URLs that are not already in the list, keeping order.</summary>
        private static void AddUnique(List<string> source, List<string> target, HashSet<string> seen)
        {
            for (int i = 0; i < source.Count; i++)
            {
                string url = source[i];
                if (!IsHttpUrl(url))
                {
                    continue;
                }
                if (seen.Add(url))
                {
                    target.Add(url);
                }
            }
        }

        /// <summary>The shared blocked finding, so a refused target has one cause and one code.</summary>
        private static SeoFinding BlockedFinding(string url, string? reason)
        {
            return new SeoFinding(
                "audit.fetch.blocked",
                SeoSeverity.Error,
                "The audit refused to fetch " + url + " because it is not a public http or https address: "
                    + (reason == null ? "the target is not public" : reason),
                url);
        }

        /// <summary>Checks a fetched 200 page's canonical: its status, its redirect and a canonical loop.</summary>
        private static async Task CheckCanonicalAsync(
            string pageUrl,
            SingleHopAnswer page,
            string? loopSource,
            Func<string, Task<SingleHopAnswer>> fetch,
            List<PendingFinding> findings)
        {
            string? canonical = FirstCanonical(page.Body);
            if (canonical == null)
            {
                return;
            }
            string? target = Resolve(canonical, pageUrl);
            if (target == null)
            {
                return;
            }
            string? pageKey = TryNormalize(pageUrl);
            string? targetKey = TryNormalize(target);
            if (pageKey == null || targetKey == null || string.Equals(pageKey, targetKey, StringComparison.Ordinal))
            {
                return;
            }
            if (loopSource != null && TryAddRedirectCanonicalLoop(findings, loopSource, target, targetKey))
            {
                return;
            }

            SingleHopAnswer answer = await fetch(target).ConfigureAwait(false);
            if (ReportCanonicalStatus(findings, answer, target, pageUrl))
            {
                return;
            }
            TryAddCanonicalLoop(findings, pageUrl, target, pageKey, answer.Body);
        }

        /// <summary>Checks one sitemap URL: its status, its redirect and its canonical target.</summary>
        private static async Task<List<PendingFinding>> CheckUrlAsync(
            string url,
            string origin,
            SeoAuditOptions options,
            Func<string, Task<SingleHopAnswer>> fetch,
            Func<string, Task<SingleHopAnswer?>> getBlocked)
        {
            List<PendingFinding> findings = new List<PendingFinding>();
            if (!IsHttpUrl(url))
            {
                return findings;
            }
            // The guard runs before the host comparison, so a private or unresolvable target is a blocked refusal
            // even when it is on another host, and it is never requested either way.
            SingleHopAnswer? blocked = await getBlocked(url).ConfigureAwait(false);
            if (blocked != null)
            {
                AddBlocked(findings, url, blocked.BlockedReason);
                return findings;
            }
            if (IsForeignHost(url, origin))
            {
                Add(
                    findings,
                    "audit.sitemap-url.foreign-host",
                    SeoSeverity.Warning,
                    SitemapUrlPrefix + url + " is on another host, so the audit did not fetch it.",
                    url);
                return findings;
            }

            SingleHopAnswer answer = await fetch(url).ConfigureAwait(false);
            if (answer.BlockedReason != null)
            {
                AddBlocked(findings, url, answer.BlockedReason);
                return findings;
            }
            if (answer.Failure != null)
            {
                Add(
                    findings,
                    "audit.sitemap-url.unreachable",
                    SeoSeverity.Error,
                    SitemapUrlPrefix + url + " could not be fetched: " + answer.Failure,
                    url);
                return findings;
            }
            if (IsRedirect(answer.StatusCode))
            {
                if (answer.Location == null)
                {
                    Add(
                        findings,
                        "audit.sitemap-url.redirect",
                        SeoSeverity.Warning,
                        SitemapUrlPrefix + url + AnsweredText + answer.StatusCode + " with a redirect.",
                        url);
                    return findings;
                }
                Add(
                    findings,
                    "audit.sitemap-url.redirect",
                    SeoSeverity.Warning,
                    SitemapUrlPrefix + url + AnsweredText + answer.StatusCode + " with a redirect to " + answer.Location + ".",
                    url);
                await FollowRedirectAsync(url, answer.Location, options, fetch, findings).ConfigureAwait(false);
                return findings;
            }
            if (answer.StatusCode == 200)
            {
                await CheckCanonicalAsync(url, answer, null, fetch, findings).ConfigureAwait(false);
                return findings;
            }
            // Any other 4xx or 5xx answer is reported with its status, so a broken URL names what the server said.
            Add(
                findings,
                "audit.sitemap-url.status",
                SeoSeverity.Error,
                SitemapUrlPrefix + url + AnsweredText + answer.StatusCode + ".",
                url);
            return findings;
        }

        private static async Task<List<PendingFinding>?[]> CheckUrlsAsync(LinkRunContext context, List<string> urls, int limit)
        {
            ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>> cache =
                new ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>>(StringComparer.Ordinal);
            Func<string, Task<SingleHopAnswer>> fetch = url =>
            {
                Lazy<Task<SingleHopAnswer>> task = cache.GetOrAdd(
                    url,
                    key => new Lazy<Task<SingleHopAnswer>>(() => context.GetOnce(key), LazyThreadSafetyMode.ExecutionAndPublication));
                return task.Value;
            };
            List<PendingFinding>?[] results = new List<PendingFinding>[limit];
            using (SemaphoreSlim gate = new SemaphoreSlim(context.Options.Concurrency, context.Options.Concurrency))
            {
                Task[] workers = new Task[limit];
                for (int i = 0; i < limit; i++)
                {
                    int index = i;
                    workers[i] = CheckWorkerAsync(index, gate, urls[index], context, fetch, results);
                }
                await Task.WhenAll(workers).ConfigureAwait(false);
            }
            return results;
        }

        /// <summary>Checks one sitemap URL while holding a worker slot, remembering its findings by index.</summary>
        private static async Task CheckWorkerAsync(
            int index,
            SemaphoreSlim gate,
            string url,
            LinkRunContext context,
            Func<string, Task<SingleHopAnswer>> fetch,
            List<PendingFinding>?[] results)
        {
            await gate.WaitAsync(context.CancellationToken).ConfigureAwait(false);
            try
            {
                results[index] = await CheckUrlAsync(url, context.Origin, context.Options, fetch, context.GetBlocked).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>The first canonical a page declares, or null.</summary>
        private static string? FirstCanonical(string? body)
        {
            return body == null ? null : MetaHead.Parse(body).Canonical;
        }

        /// <summary>
        /// Follows the redirect target one hop at a time, up to <see cref="SeoAuditOptions.MaxRedirects"/>, looking for
        /// a page whose canonical resolves back to the sitemap URL that started the chain.
        /// </summary>
        private static async Task FollowRedirectAsync(
            string source,
            string location,
            SeoAuditOptions options,
            Func<string, Task<SingleHopAnswer>> fetch,
            List<PendingFinding> findings)
        {
            string current = location;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            string? sourceKey = TryNormalize(source);
            if (sourceKey != null)
            {
                visited.Add(sourceKey);
            }
            int maxHops = options.MaxRedirects < 0 ? 0 : options.MaxRedirects;
            for (int hop = 0; hop < maxHops; hop++)
            {
                string? key = TryNormalize(current);
                if (key == null || !visited.Add(key))
                {
                    return;
                }
                SingleHopAnswer answer = await fetch(current).ConfigureAwait(false);
                if (ReportRedirectTargetFailure(findings, answer, current, source))
                {
                    return;
                }
                if (IsRedirect(answer.StatusCode))
                {
                    current = RedirectLocation(answer, current);
                    continue;
                }
                if (answer.StatusCode == 200)
                {
                    await CheckCanonicalAsync(current, answer, source, fetch, findings).ConfigureAwait(false);
                }
                return;
            }
        }

        /// <summary>True when a URL names a host other than the audited origin's.</summary>
        private static bool IsForeignHost(string url, string origin)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? target))
            {
                return true;
            }
            if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? source))
            {
                return true;
            }
            return !string.Equals(target.DnsSafeHost, source.DnsSafeHost, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True when the value is an absolute http or https URL.</summary>
        private static bool IsHttpUrl(string? url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
                && (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        /// <summary>True for a redirect status the audit reports but never follows on its own.</summary>
        private static bool IsRedirect(int? statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
        }

        private static void ReadChildDocument(string child, string body, List<string> urls, HashSet<string> seen, SeoReport report)
        {
            SitemapDocument childDocument = new SitemapDocument();
            if (!childDocument.TryRead(body))
            {
                report.Add(new SeoFinding(
                    "sitemap.invalid",
                    SeoSeverity.Error,
                    "The sitemap is not valid XML: " + childDocument.Failure,
                    child));
                return;
            }
            if (string.Equals(childDocument.Root, "urlset", StringComparison.OrdinalIgnoreCase))
            {
                AddUnique(childDocument.Locs, urls, seen);
            }
        }

        private static async Task ReadChildSitemapsAsync(Func<string, Task<ChildSitemapAnswer>> getSitemap, List<string> locs, List<string> urls, HashSet<string> seen, SeoReport report)
        {
            int children = 0;
            for (int i = 0; i < locs.Count && children < MaxChildSitemaps; i++)
            {
                string child = locs[i];
                if (!IsHttpUrl(child))
                {
                    continue;
                }
                children++;
                ChildSitemapAnswer childAnswer = await getSitemap(child).ConfigureAwait(false);
                if (childAnswer.BlockedReason != null)
                {
                    report.Add(BlockedFinding(child, childAnswer.BlockedReason));
                    continue;
                }
                if (childAnswer.Body == null)
                {
                    ReportUnreadableChild(child, childAnswer, report);
                    continue;
                }
                ReadChildDocument(child, childAnswer.Body, urls, seen, report);
            }
        }

        private static string RedirectLocation(SingleHopAnswer answer, string fallback)
        {
            return answer.Location == null ? fallback : answer.Location;
        }

        private static bool ReportCanonicalStatus(List<PendingFinding> findings, SingleHopAnswer answer, string target, string pageUrl)
        {
            if (answer.BlockedReason != null)
            {
                AddBlocked(findings, target, answer.BlockedReason);
                return true;
            }
            if (answer.Failure != null)
            {
                Add(
                    findings,
                    "audit.canonical.status",
                    SeoSeverity.Error,
                    "The canonical target " + target + " of " + pageUrl + " could not be fetched: " + answer.Failure,
                    pageUrl);
                return true;
            }
            if (IsRedirect(answer.StatusCode))
            {
                Add(
                    findings,
                    "audit.canonical.redirect",
                    SeoSeverity.Warning,
                    "The canonical target " + target + " of " + pageUrl + AnsweredText + answer.StatusCode
                        + " with a redirect.",
                    pageUrl);
                return true;
            }
            if (answer.StatusCode != 200)
            {
                Add(
                    findings,
                    "audit.canonical.status",
                    SeoSeverity.Error,
                    "The canonical target " + target + " of " + pageUrl + AnsweredText + answer.StatusCode + ".",
                    pageUrl);
                return true;
            }
            return false;
        }

        private static void ReportCapped(SeoReport report, int total, int limit)
        {
            if (total > limit)
            {
                report.Add(new SeoFinding(
                    "audit.links.capped",
                    SeoSeverity.Info,
                    "Checked " + limit + " of " + total + " sitemap URLs; " + (total - limit)
                        + " were skipped because maxUrls is " + limit + ".",
                    null));
            }
        }

        private static void ReportFinding(SeoReport report, PendingFinding pending, HashSet<string> seenLoops)
        {
            if (pending.LoopKey != null && !seenLoops.Add(pending.LoopKey))
            {
                return;
            }
            report.Add(pending.Finding);
        }

        private static void ReportOrderedFindings(SeoReport report, List<PendingFinding>?[] results)
        {
            HashSet<string> seenLoops = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < results.Length; i++)
            {
                List<PendingFinding>? findings = results[i];
                if (findings == null)
                {
                    continue;
                }
                for (int j = 0; j < findings.Count; j++)
                {
                    ReportFinding(report, findings[j], seenLoops);
                }
            }
        }

        private static bool ReportRedirectTargetFailure(List<PendingFinding> findings, SingleHopAnswer answer, string current, string source)
        {
            if (answer.BlockedReason != null)
            {
                AddBlocked(findings, current, answer.BlockedReason);
                return true;
            }
            if (answer.Failure != null)
            {
                Add(
                    findings,
                    "audit.sitemap-url.unreachable",
                    SeoSeverity.Error,
                    "The redirect target " + current + " of the sitemap URL " + source + " could not be fetched: "
                        + answer.Failure,
                    source);
                return true;
            }
            return false;
        }

        private static void ReportUnreadableChild(string child, ChildSitemapAnswer childAnswer, SeoReport report)
        {
            string failure = childAnswer.Failure == null ? "the body was not read" : childAnswer.Failure;
            report.Add(new SeoFinding(
                "sitemap.unreadable",
                SeoSeverity.Error,
                "The child sitemap " + child + " of the sitemap index could not be read: " + failure,
                child));
        }

        /// <summary>Resolves a canonical value against its page URL, keeping only an absolute http or https answer.</summary>
        private static string? Resolve(string value, string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? baseUri))
            {
                return null;
            }
            if (!Uri.TryCreate(baseUri, value, out Uri? resolved))
            {
                return null;
            }
            return IsHttpUrl(resolved.ToString()) ? resolved.ToString() : null;
        }

        private static void TryAddCanonicalLoop(List<PendingFinding> findings, string pageUrl, string target, string pageKey, string? body)
        {
            string? other = FirstCanonical(body);
            if (other == null)
            {
                return;
            }
            string? otherTarget = Resolve(other, target);
            string? otherKey = otherTarget == null ? null : TryNormalize(otherTarget);
            if (otherKey != null && string.Equals(otherKey, pageKey, StringComparison.Ordinal))
            {
                AddLoop(findings, new LoopSpec("cl", pageUrl, target, "audit.canonical.loop", SeoSeverity.Error, "The canonical targets " + pageUrl + " and " + target + " point at each other.", pageUrl));
            }
        }

        private static bool TryAddRedirectCanonicalLoop(List<PendingFinding> findings, string loopSource, string target, string targetKey)
        {
            string? sourceKey = TryNormalize(loopSource);
            if (sourceKey == null || !string.Equals(sourceKey, targetKey, StringComparison.Ordinal))
            {
                return false;
            }
            AddLoop(findings, new LoopSpec(
                "rc",
                loopSource,
                target,
                "audit.redirect-canonical-loop",
                SeoSeverity.Error,
                SitemapUrlPrefix + loopSource + " redirects to " + target + ", whose canonical points back to "
                    + loopSource + ".",
                loopSource));
            return true;
        }

        private sealed class LoopSpec
        {
            internal LoopSpec(string prefix, string first, string second, string code, SeoSeverity severity, string message, string page)
            {
                Prefix = prefix;
                First = first;
                Second = second;
                Code = code;
                Severity = severity;
                Message = message;
                Page = page;
            }

            internal string Code { get; }

            internal string First { get; }

            internal string Message { get; }

            internal string Page { get; }

            internal string Prefix { get; }

            internal string Second { get; }

            internal SeoSeverity Severity { get; }
        }

        /// <summary>One finding, with the loop cycle key that keeps a cycle from being reported twice.</summary>
        private sealed class PendingFinding
        {
            internal PendingFinding(SeoFinding finding, string? loopKey)
            {
                Finding = finding;
                LoopKey = loopKey;
            }

            internal SeoFinding Finding { get; }

            internal string? LoopKey { get; }
        }

        /// <summary>
        /// One parsed sitemap: its root element and the <c>&lt;loc&gt;</c> values of its <c>&lt;url&gt;</c> and
        /// <c>&lt;sitemap&gt;</c> entries. <see cref="Failure"/> names why a malformed document could not be read.
        /// </summary>
        private sealed class SitemapDocument
        {

            /// <summary>Why the document could not be read, or null when it was read.</summary>
            internal string? Failure { get; private set; }

            internal List<string> Locs { get; } = new List<string>();
            internal string? Root { get; private set; }

            /// <summary>Reads the document, or records why it is not well-formed XML.</summary>
            /// <param name="xml">The sitemap body.</param>
            /// <returns>True when the document was read.</returns>
            internal bool TryRead(string xml)
            {
                try
                {
                    using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(xml)))
                    {
                        XDocument document = XDocument.Load(stream);
                        XElement? element = document.Root;
                        if (element == null)
                        {
                            Failure = "The sitemap has no root element.";
                            return false;
                        }
                        Root = element.Name.LocalName;
                        foreach (XElement descendant in document.Descendants())
                        {
                            if (!string.Equals(descendant.Name.LocalName, "loc", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            XElement? parent = descendant.Parent;
                            if (parent == null)
                            {
                                continue;
                            }
                            string parentName = parent.Name.LocalName;
                            if (!string.Equals(parentName, "url", StringComparison.Ordinal)
                                && !string.Equals(parentName, "sitemap", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            string value = descendant.Value.Trim();
                            if (value.Length > 0)
                            {
                                Locs.Add(value);
                            }
                        }
                        return true;
                    }
                }
                catch (XmlException exception)
                {
                    LogMessage.Warning("A sitemap read for the link integrity check is not well-formed XML.", exception);
                    Failure = exception.Message;
                    return false;
                }
            }
        }

    }
}
