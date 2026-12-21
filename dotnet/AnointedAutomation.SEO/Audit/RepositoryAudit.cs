// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>A public route found in the repository's source or static files.</summary>
    public sealed class PublicEndpoint
    {
        /// <summary>Creates an endpoint.</summary>
        /// <param name="path">The URL path, with <c>:name</c> and <c>*name</c> for dynamic segments.</param>
        /// <param name="kind">The kind: <c>page</c> or <c>api</c>.</param>
        /// <param name="file">The repository-relative file that defines the endpoint.</param>
        /// <param name="framework">The convention that matched, for example <c>next-app</c> or <c>html</c>.</param>
        public PublicEndpoint(string path, string kind, string file, string framework)
        {
            Path = path;
            Kind = kind;
            File = file;
            Framework = framework;
        }

        /// <summary>The repository-relative file that defines the endpoint.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string File { get; }

        /// <summary>The convention that matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Framework { get; }

        /// <summary>The kind: <c>page</c> or <c>api</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Kind { get; }

        /// <summary>The URL path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }
    }

    /// <summary>One agent-facing file the audit looked for in the repository.</summary>
    public sealed class RepositoryResource
    {
        /// <summary>Creates a resource record.</summary>
        /// <param name="path">The URL path, for example <c>/robots.txt</c>.</param>
        /// <param name="file">The repository-relative file, or an empty string when it is absent.</param>
        public RepositoryResource(string path, string file)
        {
            Path = path;
            File = file;
        }

        /// <summary>The repository-relative file, or an empty string when it is absent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string File { get; }

        /// <summary>True when the file exists.</summary>
        public bool Found
        {
            get { return File.Length > 0; }
        }

        /// <summary>The URL path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }
    }

    /// <summary>Limits for the repository audit.</summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class RepositoryAuditOptions
    {

        /// <summary>The site origin used to resolve canonical and hreflang checks, for example <c>https://example.com</c>. When null, the page's canonical origin is used.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public string? BaseUrl { get; set; }
        /// <summary>Directories to skip. The default is dependency, build, VCS and tool output.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public string[] ExcludeDirectories { get; set; } = new[]
        {
            ".git", ".hg", ".svn", ".next", ".nuxt", ".output", ".svelte-kit", ".astro", ".turbo", ".cache",
            "node_modules", "bower_components", "vendor", "bin", "obj", "dist", "build", "out", "coverage",
            "target", ".venv", "venv", "__pycache__", "Pods",
        };

        /// <summary>Candidate agent feed files, relative to the repository or a static root.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public string[] FeedPaths { get; set; } = new[] { "openai.json", "feed.json", "products.jsonl" };

        /// <summary>The most files to inspect. Reaching it adds a warning. Default 50,000.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public int MaxFiles { get; set; } = 50000;
    }

    /// <summary>The offline audit's answer: the routes found, the scored report and the files it looked for.</summary>
    public sealed class RepositoryAuditResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="root">The audited repository root.</param>
        /// <param name="endpoints">The public endpoints found.</param>
        /// <param name="report">The findings, scored.</param>
        /// <param name="resources">The agent-facing files the audit looked for.</param>
        public RepositoryAuditResult(string root, IReadOnlyList<PublicEndpoint> endpoints, SeoReport report, IReadOnlyList<RepositoryResource> resources)
        {
            Root = root;
            Endpoints = endpoints;
            Report = report;
            Resources = resources;
        }

        /// <summary>The public endpoints found.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<PublicEndpoint> Endpoints { get; }

        /// <summary>The findings, scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public SeoReport Report { get; }

        /// <summary>The agent-facing files the audit looked for.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<RepositoryResource> Resources { get; }

        /// <summary>The audited repository root.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Root { get; }

        /// <summary>Renders the audit as JSON: root, score, endpoints, findings and resources.</summary>
        /// <returns>The JSON document.</returns>
        public string ToJson()
        {
            List<object> endpoints = new List<object>();
            for (int i = 0; i < Endpoints.Count; i++)
            {
                PublicEndpoint endpoint = Endpoints[i];
                endpoints.Add(new { path = endpoint.Path, kind = endpoint.Kind, file = endpoint.File, framework = endpoint.Framework });
            }
            List<object> resources = new List<object>();
            for (int i = 0; i < Resources.Count; i++)
            {
                resources.Add(new { path = Resources[i].Path, file = Resources[i].File, found = Resources[i].Found });
            }
            List<object> findings = new List<object>();
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                SeoFinding finding = Report.Findings[i];
                findings.Add(new { code = finding.Code, severity = finding.Severity.ToString(), message = finding.Message, page = finding.Page });
            }
            return JsonSerializer.Serialize(new
            {
                root = Root,
                passed = Report.Passed,
                score = Report.Score,
                errors = Report.ErrorCount,
                warnings = Report.WarningCount,
                info = Report.InfoCount,
                endpoints,
                findings,
                resources,
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Renders the endpoints, findings and resources as readable text.</summary>
        /// <returns>The report.</returns>
        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("SEO code audit " + Root + ": " + Report.Score + "/100 (" + (Report.Passed ? "passed" : "failed") + ")");
            text.AppendLine("Endpoints:");
            for (int i = 0; i < Endpoints.Count; i++)
            {
                PublicEndpoint endpoint = Endpoints[i];
                text.AppendLine("  " + endpoint.Kind.PadRight(5) + " " + endpoint.Path + "  " + endpoint.File + " (" + endpoint.Framework + ")");
            }
            if (Endpoints.Count == 0)
            {
                text.AppendLine("  (none found)");
            }
            text.AppendLine("Findings:");
            for (int i = 0; i < Report.Findings.Count; i++)
            {
                text.AppendLine("  " + Report.Findings[i].ToString());
            }
            text.AppendLine("Resources:");
            for (int i = 0; i < Resources.Count; i++)
            {
                RepositoryResource resource = Resources[i];
                text.AppendLine("  " + resource.Path + " -> " + (resource.Found ? resource.File : "(missing)"));
            }
            return text.ToString();
        }
    }

    /// <summary>
    /// Audits a local repository instead of a live site: maps page and API routes from framework conventions
    /// (Next.js app and pages, SvelteKit, Astro, Nuxt, Remix, React Router/TanStack route config, Vite HTML and static HTML), then checks the repository's robots.txt,
    /// sitemap, llms files, product feeds and any static HTML. It makes no network requests.
    /// </summary>
    public static class RepositoryAudit
    {
        /// <summary>The largest robots, llms or HTML file the offline audit reads.</summary>
        internal const long MaxFileBytes = 4000000;

        private static readonly Regex CanonicalOriginPattern = new Regex(
            "<link[^>]*rel\\s*=\\s*[\"']canonical[\"'][^>]*href\\s*=\\s*[\"'](?<href>https?://[^/\"']+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly string[] StaticRoots = { "", "public", "static", "www", "dist", "build", "out" };

        /// <summary>Audits a repository directory.</summary>
        /// <param name="root">The repository root.</param>
        /// <param name="options">Overrides for the file limits and feed names.</param>
        /// <returns>The offline audit.</returns>
        /// <exception cref="ArgumentException"><paramref name="root"/> is null or blank.</exception>
        /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
        public static RepositoryAuditResult Check(string root, RepositoryAuditOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new ArgumentException("A repository directory is required.", nameof(root));
            }
            string fullRoot = Path.GetFullPath(root);
            if (!Directory.Exists(fullRoot))
            {
                throw new DirectoryNotFoundException("The repository directory does not exist: " + fullRoot);
            }
            if (options == null)
            {
                options = new RepositoryAuditOptions();
            }
            if (options.MaxFiles <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxFiles must be positive.");
            }

            SeoReport report = new SeoReport();
            bool truncated;
            List<string> files = EnumerateFiles(fullRoot, options, out truncated, report);
            if (truncated)
            {
                report.Add(new SeoFinding("repository.scan.truncated", SeoSeverity.Warning, "The scan stopped at " + options.MaxFiles + " files, so later routes were not inspected.", null));
            }

            List<PublicEndpoint> endpoints = RepositoryRouteScanner.Scan(files, fullRoot, report);
            if (endpoints.Count == 0)
            {
                report.Add(new SeoFinding("repository.endpoints.missing", SeoSeverity.Warning, "No page or API routes matched a known convention.", null));
            }

            List<RepositoryResource> resources = new List<RepositoryResource>();
            RepositoryResource robots = FindResource(fullRoot, "robots.txt", resources);
            RepositoryResource sitemap = FindResource(fullRoot, "sitemap.xml", resources);
            RepositoryResource llms = FindResource(fullRoot, "llms.txt", resources);
            RepositoryResource llmsJson = FindResource(fullRoot, "llms.json", resources);

            CheckRobotsResource(fullRoot, robots, report);

            HashSet<string> locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool sitemapRead = CheckSitemapResource(fullRoot, sitemap, locations, report);
            CheckLlmsResource(fullRoot, llms, report);
            CheckLlmsJsonResource(fullRoot, llmsJson, report);
            CheckFeed(fullRoot, options, resources, report);
            CheckSitemapRoutes(endpoints, locations, sitemapRead, report);
            CheckHtmlEndpoints(fullRoot, endpoints, options, report);
            return new RepositoryAuditResult(fullRoot, endpoints, report, resources);
        }

        /// <summary>
        /// Reads a whole file when it is within the cap. A file over the cap gets an over-cap Warning and is not read,
        /// so it is never misreported as invalid; an unreadable file gets a Warning carrying the error, matching how
        /// the route scanner reports unreadable paths.
        /// </summary>
        /// <param name="fullPath">The file on disk.</param>
        /// <param name="reportPath">The path the findings name.</param>
        /// <param name="maxBytes">The largest file that is read.</param>
        /// <param name="report">The report the findings go to.</param>
        /// <param name="text">The file text, when it was read.</param>
        /// <returns>True when the text was read in full.</returns>
        internal static bool TryReadFile(string fullPath, string reportPath, long maxBytes, SeoReport report, [NotNullWhen(true)] out string? text)
        {
            text = null;
            try
            {
                using (FileStream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length > maxBytes)
                    {
                        report.Add(AgentFileChecks.OverCap(reportPath, maxBytes));
                        return false;
                    }
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 8192))
                    {
                        text = reader.ReadToEnd();
                        return true;
                    }
                }
            }
            catch (IOException exception)
            {
                LogMessage.Warning("The repository audit could not read the file " + reportPath + ".", exception);
                report.Add(UnreadableFinding(reportPath, exception));
                return false;
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("The repository audit could not read the file " + reportPath + ": access denied.", exception);
                report.Add(UnreadableFinding(reportPath, exception));
                return false;
            }
        }

        private static void CheckFeed(string fullRoot, RepositoryAuditOptions options, List<RepositoryResource> resources, SeoReport report)
        {
            bool feedFound = options.FeedPaths.Any(path => FindResource(fullRoot, path, resources).Found);
            if (!feedFound)
            {
                report.Add(new SeoFinding("repository.feed.missing", SeoSeverity.Info, "No agent product feed in the repository or a static root.", null));
            }
        }

        private static void CheckHtmlEndpoints(string fullRoot, IReadOnlyList<PublicEndpoint> endpoints, RepositoryAuditOptions options, SeoReport report)
        {
            for (int i = 0; i < endpoints.Count; i++)
            {
                PublicEndpoint endpoint = endpoints[i];
                if (!IsHtmlEndpoint(endpoint))
                {
                    continue;
                }
                if (!TryReadFile(Path.Combine(fullRoot, endpoint.File.Replace('/', Path.DirectorySeparatorChar)), endpoint.File, MaxFileBytes, report, out string? html))
                {
                    continue;
                }
                string page = PageUrl(html, endpoint.Path, options.BaseUrl);
                report.AddRange(new MetaChecker().Check(html, page));
                AgentFileChecks.CheckJsonLd(html, page, report);
            }
        }

        private static void CheckLlmsJsonResource(string fullRoot, RepositoryResource llmsJson, SeoReport report)
        {
            if (!llmsJson.Found)
            {
                report.Add(new SeoFinding("repository.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", llmsJson.Path));
                return;
            }
            if (TryReadFile(Path.Combine(fullRoot, llmsJson.File), llmsJson.Path, MaxFileBytes, report, out string? llmsJsonText))
            {
                AgentFileChecks.CheckLlmsJson(llmsJsonText, llmsJson.Path, report);
            }
        }

        private static void CheckLlmsResource(string fullRoot, RepositoryResource llms, SeoReport report)
        {
            if (!llms.Found)
            {
                report.Add(new SeoFinding("repository.llms.missing", SeoSeverity.Info, "No llms.txt in the repository or a static root.", llms.Path));
                return;
            }
            if (TryReadFile(Path.Combine(fullRoot, llms.File), llms.Path, MaxFileBytes, report, out string? llmsText))
            {
                AgentFileChecks.CheckLlms(llmsText, llms.Path, report);
            }
        }

        private static void CheckRobotsResource(string fullRoot, RepositoryResource robots, SeoReport report)
        {
            if (!robots.Found)
            {
                report.Add(new SeoFinding("repository.robots.missing", SeoSeverity.Warning, "No robots.txt in the repository or a static root.", robots.Path));
                return;
            }
            if (TryReadFile(Path.Combine(fullRoot, robots.File), robots.Path, MaxFileBytes, report, out string? robotsText))
            {
                AgentFileChecks.CheckRobots(robotsText, robots.Path, report);
            }
        }

        private static bool CheckSitemapResource(string fullRoot, RepositoryResource sitemap, HashSet<string> locations, SeoReport report)
        {
            if (!sitemap.Found)
            {
                report.Add(new SeoFinding("repository.sitemap.missing", SeoSeverity.Warning, "No sitemap.xml in the repository or a static root.", sitemap.Path));
                return false;
            }
            bool sitemapRead = ReadSitemap(Path.Combine(fullRoot, sitemap.File), fullRoot, locations, report, sitemap.Path, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            if (sitemapRead && locations.Count == 0)
            {
                report.Add(new SeoFinding("repository.sitemap.empty", SeoSeverity.Warning, "The sitemap lists no URLs.", sitemap.Path));
            }
            return sitemapRead;
        }

        private static void CheckSitemapRoutes(IReadOnlyList<PublicEndpoint> endpoints, HashSet<string> locations, bool sitemapRead, SeoReport report)
        {
            if (!sitemapRead)
            {
                return;
            }
            for (int i = 0; i < endpoints.Count; i++)
            {
                PublicEndpoint endpoint = endpoints[i];
                if (IsStaticPageEndpoint(endpoint) && !locations.Contains(NormalizePath(endpoint.Path)))
                {
                    report.Add(new SeoFinding("sitemap.route.missing", SeoSeverity.Warning, "The sitemap does not list " + endpoint.Path + " (" + endpoint.File + ").", endpoint.Path));
                }
            }
        }

        private static string? ChildValue(XElement parent, string name)
        {
            XElement? child = parent.Elements().FirstOrDefault(element => string.Equals(element.Name.LocalName, name, StringComparison.OrdinalIgnoreCase));
            if (child == null)
            {
                return null;
            }
            string value = child.Value.Trim();
            return value.Length == 0 ? null : value;
        }

        private static List<string> EnumerateFiles(string root, RepositoryAuditOptions options, out bool truncated, SeoReport report)
        {
            HashSet<string> excluded = new HashSet<string>(options.ExcludeDirectories, StringComparer.OrdinalIgnoreCase);
            List<string> files = new List<string>();
            Stack<string> pending = new Stack<string>();
            pending.Push(root);
            truncated = false;
            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                try
                {
                    foreach (string child in Directory.EnumerateDirectories(directory))
                    {
                        string name = Path.GetFileName(child);
                        if (!excluded.Contains(name))
                        {
                            pending.Push(child);
                        }
                    }
                    foreach (string file in Directory.EnumerateFiles(directory))
                    {
                        if (files.Count >= options.MaxFiles)
                        {
                            truncated = true;
                            return files;
                        }
                        files.Add(file);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Warning("The repository audit could not read the directory " + directory + ": access denied.", ex);
                    report.Add(new SeoFinding("repository.scan.unreadable", SeoSeverity.Warning, "The audit could not read " + directory + ": " + ex.Message, null));
                }
                catch (IOException ex)
                {
                    LogMessage.Warning("The repository audit could not read the directory " + directory + ".", ex);
                    report.Add(new SeoFinding("repository.scan.unreadable", SeoSeverity.Warning, "The audit could not read " + directory + ": " + ex.Message, null));
                }
            }
            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static RepositoryResource FindResource(string root, string name, List<RepositoryResource> resources)
        {
            string normalized = name.Replace('\\', '/').TrimStart('/');
            for (int i = 0; i < StaticRoots.Length; i++)
            {
                string relative = StaticRoots[i].Length == 0 ? normalized : StaticRoots[i] + "/" + normalized;
                if (File.Exists(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))))
                {
                    RepositoryResource found = new RepositoryResource(UrlPath(normalized), relative);
                    resources.Add(found);
                    return found;
                }
            }
            RepositoryResource missing = new RepositoryResource(UrlPath(normalized), string.Empty);
            resources.Add(missing);
            return missing;
        }

        private static bool IsHtmlEndpoint(PublicEndpoint endpoint)
        {
            return string.Equals(endpoint.Framework, "html", StringComparison.Ordinal)
                || string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal);
        }

        private static bool IsStaticPageEndpoint(PublicEndpoint endpoint)
        {
            return string.Equals(endpoint.Kind, "page", StringComparison.Ordinal)
                && endpoint.Path.IndexOf(':') < 0
                && endpoint.Path.IndexOf('*') < 0;
        }

        private static bool IsWithinRoot(string root, string candidate)
        {
            string prefix = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string LocationPath(string location)
        {
            if (Uri.TryCreate(location, UriKind.Absolute, out Uri? uri))
            {
                return uri.AbsolutePath;
            }
            return location;
        }

        private static string NormalizePath(string path)
        {
            int query = path.IndexOfAny(new[] { '?', '#' });
            if (query >= 0)
            {
                path = path.Substring(0, query);
            }
            path = path.Trim();
            if (path.Length == 0)
            {
                return "/";
            }
            return path.Length > 1 ? path.TrimEnd('/') : path;
        }

        private static string PageUrl(string html, string path, string? baseUrl)
        {
            string origin = string.Empty;
            if (baseUrl != null)
            {
                origin = baseUrl.Trim().TrimEnd('/');
            }
            if (origin.Length == 0)
            {
                Match canonical = CanonicalOriginPattern.Match(html);
                if (canonical.Success)
                {
                    origin = canonical.Groups["href"].Value;
                }
            }
            return origin.Length == 0 ? path : origin + path;
        }

        private static void ReadChildSitemap(string location, string root, HashSet<string> locations, SeoReport report, string reportPath, HashSet<string> visited)
        {
            string? local = ResolveSitemapFile(root, location);
            if (local == null)
            {
                report.Add(new SeoFinding("repository.sitemap.child-missing", SeoSeverity.Info, "A child sitemap is not in the repository: " + location + ".", reportPath));
                return;
            }
            ReadSitemap(local, root, locations, report, reportPath, visited);
        }

        private static bool ReadSitemap(string path, string root, HashSet<string> locations, SeoReport report, string reportPath, HashSet<string> visited)
        {
            string fullPath = Path.GetFullPath(path);
            if (!visited.Add(fullPath))
            {
                return true;
            }
            if (!TryReadFile(fullPath, reportPath, SitemapBuilder.ProtocolMaxBytes, report, out string? sitemapText))
            {
                return false;
            }
            XDocument document;
            try
            {
                document = XDocument.Parse(sitemapText);
            }
            catch (XmlException exception)
            {
                LogMessage.Warning("The sitemap " + reportPath + " is not valid XML.", exception);
                report.Add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not valid XML: " + exception.Message, reportPath));
                return false;
            }

            XElement? rootElement = document.Root;
            string rootName = rootElement == null ? string.Empty : rootElement.Name.LocalName;
            if (rootElement != null && string.Equals(rootName, "sitemapindex", StringComparison.OrdinalIgnoreCase))
            {
                return ReadSitemapIndex(rootElement, root, locations, report, reportPath, visited);
            }
            if (rootElement == null || !string.Equals(rootName, "urlset", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", reportPath));
                return false;
            }
            ReadSitemapUrls(rootElement, locations);
            return true;
        }

        private static bool ReadSitemapIndex(XElement rootElement, string root, HashSet<string> locations, SeoReport report, string reportPath, HashSet<string> visited)
        {
            bool any = false;
            foreach (XElement child in rootElement.Elements())
            {
                if (!string.Equals(child.Name.LocalName, "sitemap", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string? location = ChildValue(child, "loc");
                if (location == null)
                {
                    continue;
                }
                any = true;
                ReadChildSitemap(location, root, locations, report, reportPath, visited);
            }
            return any || locations.Count > 0;
        }

        private static void ReadSitemapUrls(XElement rootElement, HashSet<string> locations)
        {
            foreach (XElement url in rootElement.Elements())
            {
                if (!string.Equals(url.Name.LocalName, "url", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string? location = ChildValue(url, "loc");
                if (location != null)
                {
                    locations.Add(NormalizePath(LocationPath(location)));
                }
            }
        }

        private static string? ResolveSitemapFile(string root, string location)
        {
            string relative = LocationPath(location).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            string candidate = Path.GetFullPath(Path.Combine(root, relative));
            if (!IsWithinRoot(root, candidate))
            {
                return null;
            }
            if (File.Exists(candidate))
            {
                return candidate;
            }
            for (int i = 1; i < StaticRoots.Length; i++)
            {
                candidate = Path.GetFullPath(Path.Combine(root, StaticRoots[i], relative));
                if (IsWithinRoot(root, candidate) && File.Exists(candidate))
                {
                    return candidate;
                }
            }
            return null;
        }

        private static SeoFinding UnreadableFinding(string reportPath, Exception exception)
        {
            return new SeoFinding("repository.file.unreadable", SeoSeverity.Warning, "The audit could not read " + reportPath + ": " + exception.Message, reportPath);
        }

        private static string UrlPath(string relative)
        {
            return Path.AltDirectorySeparatorChar.ToString() + relative;
        }
    }
}
