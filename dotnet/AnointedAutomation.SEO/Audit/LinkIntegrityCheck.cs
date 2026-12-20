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
    /// <summary>
    /// Checks link integrity for the live audit: every sitemap URL must answer 200 without a redirect, every declared
    /// canonical must answer 200 without a redirect, and a redirect that points at a page whose canonical points back
    /// (or two pages whose canonicals point at each other) is a loop. Every request goes through the caller's
    /// single-hop fetch, so nothing here can follow a redirect past the host guard.
    /// </summary>
    internal static class LinkIntegrityCheck
    {
        private const string Answered = " answered ";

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
                int children = 0;
                for (int i = 0; i < sitemap.Locs.Count && children < MaxChildSitemaps; i++)
                {
                    string child = sitemap.Locs[i];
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
                        // A child that cannot be read is reported, so its URLs never vanish from the check unnoticed.
                        report.Add(new SeoFinding(
                            "sitemap.unreadable",
                            SeoSeverity.Error,
                            "The child sitemap " + child + " of the sitemap index could not be read: "
                                + (childAnswer.Failure == null ? "the body was not read" : childAnswer.Failure),
                            child));
                        continue;
                    }
                    SitemapDocument childDocument = new SitemapDocument();
                    if (!childDocument.TryRead(childAnswer.Body))
                    {
                        report.Add(new SeoFinding(
                            "sitemap.invalid",
                            SeoSeverity.Error,
                            "The sitemap is not valid XML: " + childDocument.Failure,
                            child));
                        continue;
                    }
                    if (!string.Equals(childDocument.Root, "urlset", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    AddUnique(childDocument.Locs, urls, seen);
                }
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
        /// the findings to <paramref name="report"/> in sitemap order, whatever order the requests finished in.
        /// </summary>
        /// <param name="getOnce">One request that does not follow a redirect: the URL to fetch.</param>
        /// <param name="getBlocked">The host guard's answer for a target, or null when it may be requested.</param>
        /// <param name="getSitemap">Fetches a child sitemap: its body, or why it could not be read.</param>
        /// <param name="origin">The audited origin; a URL on another host is reported and never requested.</param>
        /// <param name="sitemapXml">The sitemap body the audit already fetched.</param>
        /// <param name="options">The audit options, including MaxUrls and Concurrency.</param>
        /// <param name="report">The report to add findings to.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        internal static async Task RunAsync(
            Func<string, Task<SingleHopAnswer>> getOnce,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            Func<string, Task<ChildSitemapAnswer>> getSitemap,
            string origin,
            string sitemapXml,
            SeoAuditOptions options,
            SeoReport report,
            CancellationToken cancellationToken)
        {
            if (getOnce == null)
            {
                throw new ArgumentNullException(nameof(getOnce));
            }
            if (getBlocked == null)
            {
                throw new ArgumentNullException(nameof(getBlocked));
            }
            if (getSitemap == null)
            {
                throw new ArgumentNullException(nameof(getSitemap));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            List<string> urls = await ReadPageUrlsAsync(getSitemap, sitemapXml, report).ConfigureAwait(false);
            await RunAsync(getOnce, getBlocked, origin, urls, options, report, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Checks a page URL list that the caller already read, so the multi-page audit and its link integrity step share
        /// one reading of the sitemap. A URL on another host is reported and never requested.
        /// </summary>
        /// <param name="getOnce">One request that does not follow a redirect: the URL to fetch.</param>
        /// <param name="getBlocked">The host guard's answer for a target, or null when it may be requested.</param>
        /// <param name="origin">The audited origin.</param>
        /// <param name="urls">The page URLs to check, in order.</param>
        /// <param name="options">The audit options, including MaxUrls and Concurrency.</param>
        /// <param name="report">The report to add findings to.</param>
        /// <param name="cancellationToken">Cancels the requests.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static async Task RunAsync(
            Func<string, Task<SingleHopAnswer>> getOnce,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            string origin,
            List<string> urls,
            SeoAuditOptions options,
            SeoReport report,
            CancellationToken cancellationToken)
        {
            if (getOnce == null)
            {
                throw new ArgumentNullException(nameof(getOnce));
            }
            if (getBlocked == null)
            {
                throw new ArgumentNullException(nameof(getBlocked));
            }
            if (urls == null)
            {
                throw new ArgumentNullException(nameof(urls));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (urls.Count == 0)
            {
                return;
            }
            int limit = options.MaxUrls < urls.Count ? options.MaxUrls : urls.Count;
            if (limit <= 0)
            {
                return;
            }

            ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>> cache =
                new ConcurrentDictionary<string, Lazy<Task<SingleHopAnswer>>>(StringComparer.Ordinal);
            Func<string, Task<SingleHopAnswer>> fetch = url =>
            {
                Lazy<Task<SingleHopAnswer>> task = cache.GetOrAdd(
                    url,
                    key => new Lazy<Task<SingleHopAnswer>>(() => getOnce(key), LazyThreadSafetyMode.ExecutionAndPublication));
                return task.Value;
            };

            List<PendingFinding>?[] results = new List<PendingFinding>[limit];
            using (SemaphoreSlim gate = new SemaphoreSlim(options.Concurrency, options.Concurrency))
            {
                Task[] workers = new Task[limit];
                for (int i = 0; i < limit; i++)
                {
                    int index = i;
                    workers[i] = CheckWorkerAsync(index, gate, urls[index], origin, options, fetch, getBlocked, results, cancellationToken);
                }
                await Task.WhenAll(workers).ConfigureAwait(false);
            }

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
                    PendingFinding pending = findings[j];
                    if (pending.LoopKey != null)
                    {
                        if (seenLoops.Contains(pending.LoopKey))
                        {
                            continue;
                        }
                        seenLoops.Add(pending.LoopKey);
                    }
                    report.Add(pending.Finding);
                }
            }

            if (urls.Count > limit)
            {
                report.Add(new SeoFinding(
                    "audit.links.capped",
                    SeoSeverity.Info,
                    "Checked " + limit + " of " + urls.Count + " sitemap URLs; " + (urls.Count - limit)
                        + " were skipped because maxUrls is " + limit + ".",
                    null));
            }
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
        private static void AddLoop(
            List<PendingFinding> findings,
            string prefix,
            string first,
            string second,
            string code,
            SeoSeverity severity,
            string message,
            string page)
        {
            string? firstKey = TryNormalize(first);
            string? secondKey = TryNormalize(second);
            if (firstKey == null || secondKey == null)
            {
                findings.Add(new PendingFinding(new SeoFinding(code, severity, message, page), null));
                return;
            }
            string key = string.CompareOrdinal(firstKey, secondKey) <= 0
                ? prefix + "|" + firstKey + "|" + secondKey
                : prefix + "|" + secondKey + "|" + firstKey;
            findings.Add(new PendingFinding(new SeoFinding(code, severity, message, page), key));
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
            List<PendingFinding> findings,
            CancellationToken cancellationToken)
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

            if (loopSource != null)
            {
                string? sourceKey = TryNormalize(loopSource);
                if (sourceKey != null && string.Equals(sourceKey, targetKey, StringComparison.Ordinal))
                {
                    AddLoop(
                        findings,
                        "rc",
                        loopSource,
                        target,
                        "audit.redirect-canonical-loop",
                        SeoSeverity.Error,
                        SitemapUrlPrefix + loopSource + " redirects to " + target + ", whose canonical points back to "
                            + loopSource + ".",
                        loopSource);
                    return;
                }
            }

            SingleHopAnswer answer = await fetch(target).ConfigureAwait(false);
            if (answer.BlockedReason != null)
            {
                AddBlocked(findings, target, answer.BlockedReason);
                return;
            }
            if (answer.Failure != null)
            {
                Add(
                    findings,
                    "audit.canonical.status",
                    SeoSeverity.Error,
                    "The canonical target " + target + " of " + pageUrl + " could not be fetched: " + answer.Failure,
                    pageUrl);
                return;
            }
            if (IsRedirect(answer.StatusCode))
            {
                Add(
                    findings,
                    "audit.canonical.redirect",
                    SeoSeverity.Warning,
                    "The canonical target " + target + " of " + pageUrl + Answered + answer.StatusCode
                        + " with a redirect.",
                    pageUrl);
                return;
            }
            if (answer.StatusCode != 200)
            {
                Add(
                    findings,
                    "audit.canonical.status",
                    SeoSeverity.Error,
                    "The canonical target " + target + " of " + pageUrl + Answered + answer.StatusCode + ".",
                    pageUrl);
                return;
            }

            string? other = FirstCanonical(answer.Body);
            if (other == null)
            {
                return;
            }
            string? otherTarget = Resolve(other, target);
            string? otherKey = otherTarget == null ? null : TryNormalize(otherTarget);
            if (otherKey != null && string.Equals(otherKey, pageKey, StringComparison.Ordinal))
            {
                AddLoop(
                    findings,
                    "cl",
                    pageUrl,
                    target,
                    "audit.canonical.loop",
                    SeoSeverity.Error,
                    "The canonical targets " + pageUrl + " and " + target + " point at each other.",
                    pageUrl);
            }
        }

        /// <summary>Checks one sitemap URL: its status, its redirect and its canonical target.</summary>
        private static async Task<List<PendingFinding>> CheckUrlAsync(
            string url,
            string origin,
            SeoAuditOptions options,
            Func<string, Task<SingleHopAnswer>> fetch,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            CancellationToken cancellationToken)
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
                        SitemapUrlPrefix + url + Answered + answer.StatusCode + " with a redirect.",
                        url);
                    return findings;
                }
                Add(
                    findings,
                    "audit.sitemap-url.redirect",
                    SeoSeverity.Warning,
                    SitemapUrlPrefix + url + Answered + answer.StatusCode + " with a redirect to " + answer.Location + ".",
                    url);
                await FollowRedirectAsync(url, answer.Location, options, fetch, findings, cancellationToken).ConfigureAwait(false);
                return findings;
            }
            if (answer.StatusCode == 200)
            {
                await CheckCanonicalAsync(url, answer, null, fetch, findings, cancellationToken).ConfigureAwait(false);
                return findings;
            }
            // Any other 4xx or 5xx answer is reported with its status, so a broken URL names what the server said.
            Add(
                findings,
                "audit.sitemap-url.status",
                SeoSeverity.Error,
                SitemapUrlPrefix + url + Answered + answer.StatusCode + ".",
                url);
            return findings;
        }

        /// <summary>Checks one sitemap URL while holding a worker slot, remembering its findings by index.</summary>
        private static async Task CheckWorkerAsync(
            int index,
            SemaphoreSlim gate,
            string url,
            string origin,
            SeoAuditOptions options,
            Func<string, Task<SingleHopAnswer>> fetch,
            Func<string, Task<SingleHopAnswer?>> getBlocked,
            List<PendingFinding>?[] results,
            CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                results[index] = await CheckUrlAsync(url, origin, options, fetch, getBlocked, cancellationToken).ConfigureAwait(false);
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
            List<PendingFinding> findings,
            CancellationToken cancellationToken)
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
                if (answer.BlockedReason != null)
                {
                    AddBlocked(findings, current, answer.BlockedReason);
                    return;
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
                    return;
                }
                if (IsRedirect(answer.StatusCode))
                {
                    if (answer.Location == null)
                    {
                        return;
                    }
                    current = answer.Location;
                    continue;
                }
                if (answer.StatusCode == 200)
                {
                    await CheckCanonicalAsync(current, answer, source, fetch, findings, cancellationToken).ConfigureAwait(false);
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
