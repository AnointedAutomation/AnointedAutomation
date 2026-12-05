// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;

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

        /// <summary>The URL path.</summary>
        public string Path { get; }

        /// <summary>The kind: <c>page</c> or <c>api</c>.</summary>
        public string Kind { get; }

        /// <summary>The repository-relative file that defines the endpoint.</summary>
        public string File { get; }

        /// <summary>The convention that matched.</summary>
        public string Framework { get; }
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

        /// <summary>The URL path.</summary>
        public string Path { get; }

        /// <summary>The repository-relative file, or an empty string when it is absent.</summary>
        public string File { get; }

        /// <summary>True when the file exists.</summary>
        public bool Found
        {
            get { return File.Length > 0; }
        }
    }

    /// <summary>Limits for the repository audit.</summary>
    public sealed class RepositoryAuditOptions
    {
        /// <summary>Directories to skip. The default is dependency, build, VCS and tool output.</summary>
        public string[] ExcludeDirectories { get; set; } = new[]
        {
            ".git", ".hg", ".svn", ".next", ".nuxt", ".output", ".svelte-kit", ".astro", ".turbo", ".cache",
            "node_modules", "bower_components", "vendor", "bin", "obj", "dist", "build", "out", "coverage",
            "target", ".venv", "venv", "__pycache__", "Pods",
        };

        /// <summary>The site origin used to resolve canonical and hreflang checks, for example <c>https://example.com</c>. When null, the page's canonical origin is used.</summary>
        public string? BaseUrl { get; set; }

        /// <summary>The most files to inspect. Reaching it adds a warning. Default 50,000.</summary>
        public int MaxFiles { get; set; } = 50000;

        /// <summary>Candidate agent feed files, relative to the repository or a static root.</summary>
        public string[] FeedPaths { get; set; } = new[] { "openai.json", "feed.json", "products.jsonl" };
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

        /// <summary>The audited repository root.</summary>
        public string Root { get; }

        /// <summary>The public endpoints found.</summary>
        public IReadOnlyList<PublicEndpoint> Endpoints { get; }

        /// <summary>The findings, scored.</summary>
        public SeoReport Report { get; }

        /// <summary>The agent-facing files the audit looked for.</summary>
        public IReadOnlyList<RepositoryResource> Resources { get; }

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
    }

    /// <summary>
    /// Audits a local repository instead of a live site: maps page and API routes from framework conventions
    /// (Next.js app and pages, SvelteKit, Astro, Nuxt and static HTML), then checks the repository's robots.txt,
    /// sitemap, llms files, product feeds and any static HTML. It makes no network requests.
    /// </summary>
    public static class RepositoryAudit
    {
        private static readonly string[] StaticRoots = { "", "public", "static", "www", "dist", "build", "out" };

        private static readonly Regex CanonicalOriginPattern = new Regex(
            "<link[^>]*rel\\s*=\\s*[\"']canonical[\"'][^>]*href\\s*=\\s*[\"'](?<href>https?://[^/\"']+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex JsonLdPattern = new Regex(
            "<script[^>]*type\\s*=\\s*[\"']application/ld\\+json[\"'][^>]*>(?<json>.*?)</script>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);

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
            options ??= new RepositoryAuditOptions();
            if (options.MaxFiles <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxFiles must be positive.");
            }

            SeoReport report = new SeoReport();
            bool truncated;
            List<string> files = EnumerateFiles(fullRoot, options, out truncated);
            if (truncated)
            {
                report.Add(new SeoFinding("repository.scan.truncated", SeoSeverity.Warning, "The scan stopped at " + options.MaxFiles + " files, so later routes were not inspected.", null));
            }

            List<PublicEndpoint> endpoints = RepositoryRouteScanner.Scan(files, fullRoot);
            if (endpoints.Count == 0)
            {
                report.Add(new SeoFinding("repository.endpoints.missing", SeoSeverity.Warning, "No page or API routes matched a known convention.", null));
            }

            List<RepositoryResource> resources = new List<RepositoryResource>();
            RepositoryResource robots = FindResource(fullRoot, "robots.txt", resources);
            RepositoryResource sitemap = FindResource(fullRoot, "sitemap.xml", resources);
            RepositoryResource llms = FindResource(fullRoot, "llms.txt", resources);
            RepositoryResource llmsJson = FindResource(fullRoot, "llms.json", resources);

            if (robots.Found)
            {
                string text = ReadCapped(Path.Combine(fullRoot, robots.File));
                if (text.IndexOf("Sitemap:", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    report.Add(new SeoFinding("robots.sitemap.missing", SeoSeverity.Info, "robots.txt names no Sitemap, so the sitemap is only found by convention.", robots.Path));
                }
                if (text.IndexOf("GPTBot", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("Content-Signal", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    report.Add(new SeoFinding("robots.ai-policy.missing", SeoSeverity.Info, "robots.txt states no AI crawler policy (named bots or Content Signals).", robots.Path));
                }
            }
            else
            {
                report.Add(new SeoFinding("repository.robots.missing", SeoSeverity.Warning, "No robots.txt in the repository or a static root.", robots.Path));
            }

            HashSet<string> locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool sitemapRead = false;
            if (sitemap.Found)
            {
                sitemapRead = ReadSitemap(Path.Combine(fullRoot, sitemap.File), fullRoot, locations, report, sitemap.Path, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                if (sitemapRead && locations.Count == 0)
                {
                    report.Add(new SeoFinding("repository.sitemap.empty", SeoSeverity.Warning, "The sitemap lists no URLs.", sitemap.Path));
                }
            }
            else
            {
                report.Add(new SeoFinding("repository.sitemap.missing", SeoSeverity.Warning, "No sitemap.xml in the repository or a static root.", sitemap.Path));
            }

            if (llms.Found)
            {
                string text = ReadCapped(Path.Combine(fullRoot, llms.File));
                if (!text.TrimStart().StartsWith("# ", StringComparison.Ordinal))
                {
                    report.Add(new SeoFinding("llms.title.missing", SeoSeverity.Warning, "llms.txt does not start with an H1 title.", llms.Path));
                }
            }
            else
            {
                report.Add(new SeoFinding("repository.llms.missing", SeoSeverity.Info, "No llms.txt in the repository or a static root.", llms.Path));
            }

            if (llmsJson.Found)
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(ReadCapped(Path.Combine(fullRoot, llmsJson.File)));
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        report.Add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not a JSON object.", llmsJson.Path));
                    }
                }
                catch (JsonException)
                {
                    report.Add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not valid JSON.", llmsJson.Path));
                }
            }
            else
            {
                report.Add(new SeoFinding("repository.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", llmsJson.Path));
            }

            bool feedFound = false;
            for (int i = 0; i < options.FeedPaths.Length; i++)
            {
                RepositoryResource feed = FindResource(fullRoot, options.FeedPaths[i], resources);
                if (feed.Found)
                {
                    feedFound = true;
                    break;
                }
            }
            if (!feedFound)
            {
                report.Add(new SeoFinding("repository.feed.missing", SeoSeverity.Info, "No agent product feed in the repository or a static root.", null));
            }

            if (sitemapRead)
            {
                for (int i = 0; i < endpoints.Count; i++)
                {
                    PublicEndpoint endpoint = endpoints[i];
                    if (!string.Equals(endpoint.Kind, "page", StringComparison.Ordinal)
                        || endpoint.Path.IndexOf(':') >= 0
                        || endpoint.Path.IndexOf('*') >= 0)
                    {
                        continue;
                    }
                    if (!locations.Contains(NormalizePath(endpoint.Path)))
                    {
                        report.Add(new SeoFinding("sitemap.route.missing", SeoSeverity.Warning, "The sitemap does not list " + endpoint.Path + " (" + endpoint.File + ").", endpoint.Path));
                    }
                }
            }

            for (int i = 0; i < endpoints.Count; i++)
            {
                PublicEndpoint endpoint = endpoints[i];
                if (!string.Equals(endpoint.Framework, "html", StringComparison.Ordinal))
                {
                    continue;
                }
                string html = ReadCapped(Path.Combine(fullRoot, endpoint.File.Replace('/', Path.DirectorySeparatorChar)));
                string page = PageUrl(html, endpoint.Path, options.BaseUrl);
                report.AddRange(new MetaChecker().Check(html, page));
                CheckJsonLd(html, page, report);
            }

            return new RepositoryAuditResult(fullRoot, endpoints, report, resources);
        }

        private static List<string> EnumerateFiles(string root, RepositoryAuditOptions options, out bool truncated)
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
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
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
                    RepositoryResource found = new RepositoryResource("/" + normalized, relative);
                    resources.Add(found);
                    return found;
                }
            }
            RepositoryResource missing = new RepositoryResource("/" + normalized, string.Empty);
            resources.Add(missing);
            return missing;
        }

        private static bool ReadSitemap(string path, string root, HashSet<string> locations, SeoReport report, string reportPath, HashSet<string> visited)
        {
            string fullPath = Path.GetFullPath(path);
            if (!visited.Add(fullPath))
            {
                return true;
            }
            XDocument document;
            try
            {
                document = XDocument.Parse(ReadCapped(fullPath));
            }
            catch (Exception exception) when (exception is System.Xml.XmlException || exception is IOException || exception is UnauthorizedAccessException)
            {
                report.Add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not valid XML.", reportPath));
                return false;
            }

            string rootName = document.Root?.Name.LocalName ?? string.Empty;
            if (string.Equals(rootName, "sitemapindex", StringComparison.OrdinalIgnoreCase))
            {
                bool any = false;
                foreach (XElement child in document.Root!.Elements())
                {
                    if (!string.Equals(child.Name.LocalName, "sitemap", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string? location = ChildValue(child, "loc");
                    if (location is null)
                    {
                        continue;
                    }
                    any = true;
                    string? local = ResolveSitemapFile(root, location);
                    if (local is null)
                    {
                        report.Add(new SeoFinding("repository.sitemap.child-missing", SeoSeverity.Info, "A child sitemap is not in the repository: " + location + ".", reportPath));
                    }
                    else
                    {
                        ReadSitemap(local, root, locations, report, reportPath, visited);
                    }
                }
                return any || locations.Count > 0;
            }
            if (!string.Equals(rootName, "urlset", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", reportPath));
                return false;
            }

            foreach (XElement url in document.Root!.Elements())
            {
                if (!string.Equals(url.Name.LocalName, "url", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string? location = ChildValue(url, "loc");
                if (location is null)
                {
                    continue;
                }
                string pathValue = location;
                if (Uri.TryCreate(location, UriKind.Absolute, out Uri? uri))
                {
                    pathValue = uri.AbsolutePath;
                }
                locations.Add(NormalizePath(pathValue));
            }
            return true;
        }

        private static string? ResolveSitemapFile(string root, string location)
        {
            string pathValue = location;
            if (Uri.TryCreate(location, UriKind.Absolute, out Uri? uri))
            {
                pathValue = uri.AbsolutePath;
            }
            string relative = pathValue.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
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

        private static bool IsWithinRoot(string root, string candidate)
        {
            string prefix = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string? ChildValue(XElement parent, string name)
        {
            foreach (XElement child in parent.Elements())
            {
                if (string.Equals(child.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))
                {
                    string value = child.Value.Trim();
                    return value.Length == 0 ? null : value;
                }
            }
            return null;
        }

        private static string PageUrl(string html, string path, string? baseUrl)
        {
            string origin = baseUrl?.Trim().TrimEnd('/') ?? string.Empty;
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

        private static void CheckJsonLd(string html, string path, SeoReport report)
        {
            MatchCollection matches = JsonLdPattern.Matches(html);
            if (matches.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.missing", SeoSeverity.Info, "The page carries no JSON-LD structured data.", path));
                return;
            }
            for (int i = 0; i < matches.Count; i++)
            {
                string json = matches[i].Groups["json"].Value.Trim();
                try
                {
                    using JsonDocument document = JsonDocument.Parse(json);
                    JsonElement root = document.RootElement;
                    bool hasContext = root.ValueKind == JsonValueKind.Object
                        && (root.TryGetProperty("@context", out _) || root.TryGetProperty("@graph", out _));
                    bool hasType = root.ValueKind == JsonValueKind.Object
                        && (root.TryGetProperty("@type", out _) || root.TryGetProperty("@graph", out _));
                    if (!hasContext || !hasType)
                    {
                        report.Add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Warning, "A JSON-LD block has no @context or @type.", path));
                    }
                }
                catch (JsonException)
                {
                    report.Add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Error, "A JSON-LD block is not valid JSON.", path));
                }
            }
        }

        private static string ReadCapped(string path, int maxChars = 4000000)
        {
            try
            {
                using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                using StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 8192);
                char[] buffer = new char[maxChars];
                int read = 0;
                while (read < buffer.Length)
                {
                    int count = reader.Read(buffer, read, buffer.Length - read);
                    if (count == 0)
                    {
                        break;
                    }
                    read += count;
                }
                return new string(buffer, 0, read);
            }
            catch (IOException)
            {
                return string.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }
    }
}
