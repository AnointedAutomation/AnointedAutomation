// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.Audit
{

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
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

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

            CheckAgentResource(fullRoot, robots, report, AgentFileChecks.CheckRobots,
                "repository.robots.missing", SeoSeverity.Warning, "No robots.txt in the repository or a static root.");
            HashSet<string> locations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool sitemapRead = CheckSitemap(fullRoot, sitemap, report, locations);
            CheckAgentResource(fullRoot, llms, report, AgentFileChecks.CheckLlms,
                "repository.llms.missing", SeoSeverity.Info, "No llms.txt in the repository or a static root.");
            CheckAgentResource(fullRoot, llmsJson, report, AgentFileChecks.CheckLlmsJson,
                "repository.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.");
            CheckFeeds(fullRoot, options, resources, report);
            if (sitemapRead)
            {
                CheckRouteCoverage(endpoints, locations, report);
            }
            CheckHtmlPages(fullRoot, options, endpoints, report);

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

        private static void CheckAgentResource(string fullRoot, RepositoryResource resource, SeoReport report,
            Action<string, string, SeoReport> check, string code, SeoSeverity severity, string message)
        {
            if (!resource.Found)
            {
                report.Add(new SeoFinding(code, severity, message, resource.Path));
                return;
            }
            if (TryReadFile(Path.Combine(fullRoot, resource.File), resource.Path, MaxFileBytes, report, out string? text))
            {
                check(text, resource.Path, report);
            }
        }

        private static void CheckFeeds(string fullRoot, RepositoryAuditOptions options, List<RepositoryResource> resources, SeoReport report)
        {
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
        }

        private static void CheckHtmlPages(string fullRoot, RepositoryAuditOptions options, List<PublicEndpoint> endpoints, SeoReport report)
        {
            for (int i = 0; i < endpoints.Count; i++)
            {
                PublicEndpoint endpoint = endpoints[i];
                if (!string.Equals(endpoint.Framework, "html", StringComparison.Ordinal)
                    && !string.Equals(endpoint.Framework, "vite", StringComparison.Ordinal))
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

        private static void CheckRouteCoverage(List<PublicEndpoint> endpoints, HashSet<string> locations, SeoReport report)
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

        private static bool CheckSitemap(string fullRoot, RepositoryResource sitemap, SeoReport report, HashSet<string> locations)
        {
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
            return sitemapRead;
        }

        private static string? ChildValue(XElement parent, string name)
        {
            XElement? child = parent.Elements().FirstOrDefault(child =>
                string.Equals(child.Name.LocalName, name, StringComparison.OrdinalIgnoreCase));
            if (child != null)
            {
                string value = child.Value.Trim();
                return value.Length == 0 ? null : value;
            }
            return null;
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
            // Resource paths are site-relative URLs on every platform.
            string resourcePath = string.Concat("/", normalized);
            for (int i = 0; i < StaticRoots.Length; i++)
            {
                string relative = StaticRoots[i].Length == 0 ? normalized : StaticRoots[i] + resourcePath;
                if (File.Exists(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))))
                {
                    RepositoryResource found = new RepositoryResource(resourcePath, relative);
                    resources.Add(found);
                    return found;
                }
            }
            RepositoryResource missing = new RepositoryResource(resourcePath, string.Empty);
            resources.Add(missing);
            return missing;
        }

        private static bool IsWithinRoot(string root, string candidate)
        {
            string prefix = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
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
                Match canonical = CanonicalOriginPattern.CheckedMatch(html);
                if (canonical.Success)
                {
                    origin = canonical.Groups["href"].Value;
                }
            }
            return origin.Length == 0 ? path : origin + path;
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

            ReadUrlSet(rootElement, locations);
            return true;
        }

        private static bool ReadSitemapIndex(XElement rootElement, string root, HashSet<string> locations,
            SeoReport report, string reportPath, HashSet<string> visited)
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
                string? local = ResolveSitemapFile(root, location);
                if (local == null)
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

        private static void ReadUrlSet(XElement rootElement, HashSet<string> locations)
        {
            foreach (XElement url in rootElement.Elements())
            {
                if (!string.Equals(url.Name.LocalName, "url", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string? location = ChildValue(url, "loc");
                if (location == null)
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

        private static SeoFinding UnreadableFinding(string reportPath, Exception exception)
        {
            return new SeoFinding("repository.file.unreadable", SeoSeverity.Warning, "The audit could not read " + reportPath + ": " + exception.Message, reportPath);
        }
    }
}
