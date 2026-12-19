// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>Maps source files to the public routes they expose, using framework conventions.</summary>
    internal static class RepositoryRouteScanner
    {

        private const string IndexSegment = "index";
        private const string ReadFailurePrefix = "The route scanner could not read ";
        private const string UnreadableFindingCode = "repository.routes.unreadable";

        private static readonly HashSet<string> HtmlRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "public", "static", "www", "dist", "build", "out",
        };

        private static readonly Regex JsxRoutePattern = new Regex(
            "<Route\\b[^>]*\\bpath\\s*=\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly Regex ObjectRoutePattern = new Regex(
            "\\bpath\\s*:\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly HashSet<string> PageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".js", ".jsx", ".ts", ".tsx", ".mdx", ".md",
        };

        private static readonly Regex RouteCallPattern = new Regex(
            "\\b(?:route|createFileRoute)\\s*\\(\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly Regex RouterObjectContext = new Regex(
            "createBrowserRouter|createRouter|createMemoryRouter|RouterProvider|useRoutes|\\broutes\\s*=",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>Scans the files and returns the routes they expose, deduplicated and sorted.</summary>
        /// <param name="files">The full paths of the files to inspect.</param>
        /// <param name="root">The repository root.</param>
        /// <param name="report">The report that records files the scanner could not read, or null to stay silent.</param>
        /// <returns>The public endpoints.</returns>
        internal static List<PublicEndpoint> Scan(IReadOnlyList<string> files, string root, SeoReport report)
        {
            HashSet<string> siteRoots = FindSiteRoots(files, root, report);
            Dictionary<string, KeyValuePair<PublicEndpoint, int>> best = new Dictionary<string, KeyValuePair<PublicEndpoint, int>>(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
            {
                string relative = Path.GetRelativePath(root, files[i]).Replace('\\', '/');
                string[] segments = relative.Split('/');
                List<PublicEndpoint> candidates = CollectCandidates(files[i], relative, segments, siteRoots, report);
                RecordCandidates(candidates, best);
            }

            List<PublicEndpoint> endpoints = new List<PublicEndpoint>(best.Count);
            foreach (KeyValuePair<PublicEndpoint, int> entry in best.Values)
            {
                endpoints.Add(entry.Key);
            }
            endpoints.Sort(static (left, right) =>
            {
                int path = string.CompareOrdinal(left.Path, right.Path);
                return path != 0 ? path : string.CompareOrdinal(left.Kind, right.Kind);
            });
            return endpoints;
        }

        private static void AddPackageRoot(string path, string relative, HashSet<string> roots, SeoReport report)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length <= 1000000)
                {
                    string text = File.ReadAllText(path);
                    if (text.IndexOf("\"vite\"", StringComparison.Ordinal) >= 0
                        || text.IndexOf("@vitejs/plugin-", StringComparison.Ordinal) >= 0)
                    {
                        roots.Add(GetRelativeDirectory(relative));
                    }
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning(ReadFailurePrefix + relative + ".", ex);
                report.Add(CreateUnreadableFinding(relative, ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning(ReadFailurePrefix + relative + ": access denied.", ex);
                report.Add(CreateUnreadableFinding(relative, ex));
            }
        }

        private static void AddRouterMatches(Regex pattern, string text, string relative, HashSet<string> seen, List<PublicEndpoint> endpoints)
        {
            MatchCollection matches = pattern.Matches(text);
            for (int i = 0; i < matches.Count; i++)
            {
                string value = matches[i].Groups["path"].Value.Trim();
                if (value.Length == 0 || string.Equals(value, "*", StringComparison.Ordinal) || string.Equals(value, "**", StringComparison.Ordinal) || value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!value.StartsWith("/", StringComparison.Ordinal))
                {
                    value = "/" + value;
                }
                value = NormalizeDynamicSegments(value);
                if (value.Length > 1)
                {
                    value = value.TrimEnd('/');
                }
                if (seen.Add(value))
                {
                    endpoints.Add(new PublicEndpoint(value, "page", relative, "router-config"));
                }
            }
        }

        private static string? BuildPath(List<string> directories, string? file, bool dropIndex = false)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < directories.Count; i++)
            {
                if (!TryConvertDirectory(directories[i], out string converted))
                {
                    return null;
                }
                if (converted.Length > 0)
                {
                    parts.Add(converted);
                }
            }

            if (file != null && !(dropIndex && string.Equals(file, IndexSegment, StringComparison.OrdinalIgnoreCase)))
            {
                string? converted = ConvertSegment(file);
                if (converted == null)
                {
                    return null;
                }
                parts.Add(converted);
            }
            return JoinUrlParts(parts);
        }

        private static List<PublicEndpoint> CollectCandidates(string path, string relative, string[] segments, HashSet<string> siteRoots, SeoReport report)
        {
            List<PublicEndpoint> candidates = new List<PublicEndpoint>();
            PublicEndpoint? endpoint = Match(segments);
            if (endpoint != null)
            {
                candidates.Add(endpoint);
            }
            PublicEndpoint? vite = MatchViteHtml(relative, siteRoots);
            if (vite != null)
            {
                candidates.Add(vite);
            }
            if (IsRouterConfig(relative))
            {
                candidates.AddRange(ReadRouterConfig(path, relative, report));
            }
            return candidates;
        }

        private static bool CollectRemixDirectoryParts(string[] segments, int routes, List<string> parts)
        {
            for (int i = routes + 1; i < segments.Length - 1; i++)
            {
                string? segment = ConvertRemixSegment(segments[i]);
                if (segment == null)
                {
                    return false;
                }
                if (segment.Length > 0)
                {
                    parts.Add(segment);
                }
            }
            return true;
        }

        private static bool CollectRemixFileParts(string name, List<string> parts, out bool index)
        {
            index = false;
            string[] routeParts = name.Split('.');
            for (int i = 0; i < routeParts.Length; i++)
            {
                string part = routeParts[i];
                if (string.Equals(part, "_index", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(part, IndexSegment, StringComparison.OrdinalIgnoreCase))
                {
                    index = true;
                    continue;
                }
                string? converted = ConvertRemixSegment(part);
                if (converted == null)
                {
                    return false;
                }
                if (converted.Length > 0)
                {
                    parts.Add(converted);
                }
            }
            return true;
        }

        private static string? ConvertRemixSegment(string segment)
        {
            if (segment.Length == 0)
            {
                return string.Empty;
            }
            if (segment.StartsWith("_", StringComparison.Ordinal))
            {
                return string.Empty;
            }
            if (string.Equals(segment, "$", StringComparison.Ordinal))
            {
                return "*";
            }
            if (segment.StartsWith("$", StringComparison.Ordinal))
            {
                return ":" + segment.Substring(1);
            }
            return segment;
        }

        private static string? ConvertSegment(string segment)
        {
            if (segment.Length > 4 && segment.StartsWith("[[", StringComparison.Ordinal) && segment.EndsWith("]]", StringComparison.Ordinal))
            {
                string name = segment.Substring(2, segment.Length - 4);
                return name.StartsWith("...", StringComparison.Ordinal) ? "*" + name.Substring(3) + "?" : ":" + name + "?";
            }
            if (segment.Length > 3 && segment.StartsWith("[", StringComparison.Ordinal) && segment.EndsWith("]", StringComparison.Ordinal))
            {
                string name = segment.Substring(1, segment.Length - 2);
                return name.StartsWith("...", StringComparison.Ordinal) ? "*" + name.Substring(3) : ":" + name;
            }
            return segment;
        }

        private static PublicEndpoint? CreateHtmlEndpoint(string? path, string relative, string framework)
        {
            return path == null ? null : new PublicEndpoint(path, "page", relative, framework);
        }

        private static SeoFinding CreateUnreadableFinding(string relative, Exception exception)
        {
            return new SeoFinding(UnreadableFindingCode, SeoSeverity.Warning, ReadFailurePrefix + relative + ": " + exception.Message, null);
        }

        private static List<string> DirectorySegments(string[] segments, int start)
        {
            List<string> directories = new List<string>();
            for (int i = start; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
            return directories;
        }

        private static int FindHtmlStart(string[] segments)
        {
            if (segments.Length <= 1)
            {
                return 0;
            }
            return HtmlRoots.Contains(segments[0]) ? 1 : -1;
        }

        private static HashSet<string> FindSiteRoots(IReadOnlyList<string> files, string root, SeoReport report)
        {
            HashSet<string> roots = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
            {
                string relative = Path.GetRelativePath(root, files[i]).Replace('\\', '/');
                string name = Path.GetFileName(relative).ToLowerInvariant();
                if (name.StartsWith("vite.config.", StringComparison.Ordinal))
                {
                    roots.Add(GetRelativeDirectory(relative));
                }
                else if (string.Equals(name, "package.json", StringComparison.Ordinal))
                {
                    AddPackageRoot(files[i], relative, roots, report);
                }
            }
            return roots;
        }

        private static string? FindViteRoot(string relative, HashSet<string> siteRoots)
        {
            string? matchedRoot = null;
            foreach (string siteRoot in siteRoots)
            {
                if (siteRoot.Length == 0
                    || (relative.StartsWith(siteRoot + "/", StringComparison.Ordinal)
                        && (matchedRoot == null || siteRoot.Length > matchedRoot.Length)))
                {
                    matchedRoot = siteRoot;
                }
            }
            return matchedRoot;
        }

        private static string GetRelativeDirectory(string relative)
        {
            string? parent = Path.GetDirectoryName(relative);
            if (parent == null)
            {
                return string.Empty;
            }
            return parent.Replace('\\', '/');
        }

        private static bool HasApiSegment(string[] segments, int pages)
        {
            for (int i = pages + 1; i < segments.Length - 1; i++)
            {
                if (string.Equals(segments[i], "api", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasRemixPath(List<string> parts, bool index)
        {
            return parts.Count > 0 || index;
        }

        private static bool HasRouterDirectory(string relative)
        {
            string[] segments = relative.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                if (string.Equals(segments[i], "router", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segments[i], "routes", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasRoutesSuffix(string name)
        {
            return name.EndsWith(".routes.js", StringComparison.Ordinal)
                || name.EndsWith(".routes.jsx", StringComparison.Ordinal)
                || name.EndsWith(".routes.ts", StringComparison.Ordinal)
                || name.EndsWith(".routes.tsx", StringComparison.Ordinal);
        }

        private static bool IsAppEntryName(string name)
        {
            return string.Equals(name, "app.jsx", StringComparison.Ordinal) || string.Equals(name, "app.tsx", StringComparison.Ordinal) || string.Equals(name, "main.jsx", StringComparison.Ordinal) || string.Equals(name, "main.tsx", StringComparison.Ordinal);
        }

        private static bool IsAstroApi(string[] segments, string extension, int pages)
        {
            return pages + 1 < segments.Length - 1
                && string.Equals(segments[pages + 1], "api", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsAstroPage(string extension)
        {
            return string.Equals(extension, ".astro", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".mdx", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsGroupOrSlotSegment(string segment)
        {
            if (segment.StartsWith("@", StringComparison.Ordinal))
            {
                return true;
            }
            return segment.StartsWith("(", StringComparison.Ordinal) && segment.EndsWith(")", StringComparison.Ordinal);
        }

        private static bool IsHtmlRelativePath(string relative)
        {
            return string.Equals(Path.GetExtension(relative), ".html", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsHtmlRootSegment(string[] parts)
        {
            return parts.Length > 1
                && (string.Equals(parts[0], "public", StringComparison.Ordinal)
                    || string.Equals(parts[0], "static", StringComparison.Ordinal)
                    || string.Equals(parts[0], "www", StringComparison.Ordinal));
        }

        private static bool IsIgnoredHtmlFile(string name)
        {
            return name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsIgnoredNextPagesName(string name)
        {
            return name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "middleware", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNextAppPage(string name, string extension)
        {
            return string.Equals(name, "page", StringComparison.OrdinalIgnoreCase) && PageExtensions.Contains(extension);
        }

        private static bool IsNextAppRoute(string name, string extension)
        {
            return string.Equals(name, "route", StringComparison.OrdinalIgnoreCase) && IsRouterScriptExtension(extension);
        }

        private static bool IsRemixApi(List<string> parts)
        {
            return parts.Count > 0 && string.Equals(parts[0], "api", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRemixRoutes(string[] segments, int routes)
        {
            return routes >= 1
                && routes < segments.Length - 1
                && string.Equals(segments[routes - 1], "app", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRouteEntryName(string name)
        {
            return string.Equals(name, "routes.js", StringComparison.Ordinal) || string.Equals(name, "routes.jsx", StringComparison.Ordinal) || string.Equals(name, "routes.ts", StringComparison.Ordinal) || string.Equals(name, "routes.tsx", StringComparison.Ordinal)
                || string.Equals(name, "router.js", StringComparison.Ordinal) || string.Equals(name, "router.jsx", StringComparison.Ordinal) || string.Equals(name, "router.ts", StringComparison.Ordinal) || string.Equals(name, "router.tsx", StringComparison.Ordinal);
        }

        private static bool IsRouterConfig(string relative)
        {
            string name = Path.GetFileName(relative).ToLowerInvariant();
            string extension = Path.GetExtension(relative).ToLowerInvariant();
            if (IsRouterScriptExtension(extension) && HasRouterDirectory(relative))
            {
                return true;
            }
            if (HasRoutesSuffix(name))
            {
                return true;
            }
            return IsRouterConfigFileName(name);
        }

        private static bool IsRouterConfigFileName(string name)
        {
            return IsRouteEntryName(name) || IsRouterEntryName(name) || IsAppEntryName(name);
        }

        private static bool IsRouterEntryName(string name)
        {
            return string.Equals(name, "app-router.js", StringComparison.Ordinal) || string.Equals(name, "app-router.jsx", StringComparison.Ordinal) || string.Equals(name, "app-router.ts", StringComparison.Ordinal) || string.Equals(name, "app-router.tsx", StringComparison.Ordinal)
                || string.Equals(name, "router-config.js", StringComparison.Ordinal) || string.Equals(name, "router-config.jsx", StringComparison.Ordinal) || string.Equals(name, "router-config.ts", StringComparison.Ordinal) || string.Equals(name, "router-config.tsx", StringComparison.Ordinal);
        }

        private static bool IsRouterScriptExtension(string extension)
        {
            return string.Equals(extension, ".js", StringComparison.Ordinal) || string.Equals(extension, ".jsx", StringComparison.Ordinal) || string.Equals(extension, ".ts", StringComparison.Ordinal) || string.Equals(extension, ".tsx", StringComparison.Ordinal);
        }

        private static string JoinUrlParts(List<string> parts)
        {
            string separator = Path.AltDirectorySeparatorChar.ToString();
            return parts.Count == 0 ? separator : separator + string.Join(separator, parts);
        }

        private static int LastIndexOf(string[] segments, string value, int start)
        {
            for (int i = Math.Min(start, segments.Length - 1); i >= 0; i--)
            {
                if (string.Equals(segments[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static PublicEndpoint? Match(string[] segments)
        {
            string file = segments[segments.Length - 1];
            string extension = Path.GetExtension(file);

            PublicEndpoint? endpoint = MatchNextApp(segments, file, extension);
            if (endpoint != null)
            {
                return endpoint;
            }
            endpoint = MatchRemix(segments, file, extension);
            if (endpoint != null)
            {
                return endpoint;
            }
            endpoint = MatchSvelteKit(segments, file);
            if (endpoint != null)
            {
                return endpoint;
            }
            endpoint = MatchAstro(segments, file, extension);
            if (endpoint != null)
            {
                return endpoint;
            }
            endpoint = MatchNextPages(segments, file, extension);
            if (endpoint != null)
            {
                return endpoint;
            }
            endpoint = MatchNuxt(segments, file, extension);
            if (endpoint != null)
            {
                return endpoint;
            }
            return MatchHtml(segments, file, extension);
        }

        private static PublicEndpoint? MatchAstro(string[] segments, string file, string extension)
        {
            int pages = LastIndexOf(segments, "pages", segments.Length - 2);
            if (pages < 1 || !string.Equals(segments[pages - 1], "src", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith("_", StringComparison.Ordinal))
            {
                return null;
            }

            bool page = IsAstroPage(extension);
            bool api = IsAstroApi(segments, extension, pages);
            if (!page && !api)
            {
                return null;
            }
            List<string> directories = DirectorySegments(segments, pages + 1);
            string? path = BuildPath(directories, name, true);
            string kind = api ? "api" : "page";
            return path == null ? null : new PublicEndpoint(path, kind, Relative(segments), "astro");
        }

        private static PublicEndpoint? MatchHtml(string[] segments, string file, string extension)
        {
            if (!string.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int start = FindHtmlStart(segments);
            if (start < 0)
            {
                return null;
            }

            string name = Path.GetFileNameWithoutExtension(file);
            if (IsIgnoredHtmlFile(name))
            {
                return null;
            }
            List<string> directories = DirectorySegments(segments, start);
            string? path = BuildPath(directories, string.Equals(name, IndexSegment, StringComparison.OrdinalIgnoreCase) ? null : file, false);
            return CreateHtmlEndpoint(path, Relative(segments), "html");
        }

        private static PublicEndpoint? MatchNextApp(string[] segments, string file, string extension)
        {
            int app = LastIndexOf(segments, "app", segments.Length - 2);
            if (app < 0)
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            bool page = IsNextAppPage(name, extension);
            bool route = IsNextAppRoute(name, extension);
            if (!page && !route)
            {
                return null;
            }

            List<string> directories = DirectorySegments(segments, app + 1);
            string? path = BuildPath(directories, null);
            string kind = route ? "api" : "page";
            return path == null ? null : new PublicEndpoint(path, kind, Relative(segments), "next-app");
        }

        private static PublicEndpoint? MatchNextPages(string[] segments, string file, string extension)
        {
            int pages = LastIndexOf(segments, "pages", segments.Length - 2);
            if (pages < 0 || !PageExtensions.Contains(extension))
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            if (IsIgnoredNextPagesName(name))
            {
                return null;
            }

            List<string> directories = DirectorySegments(segments, pages + 1);
            bool api = HasApiSegment(segments, pages);
            string? path = BuildPath(directories, name, true);
            string kind = api ? "api" : "page";
            return path == null ? null : new PublicEndpoint(path, kind, Relative(segments), "next-pages");
        }

        private static PublicEndpoint? MatchNuxt(string[] segments, string file, string extension)
        {
            if (!string.Equals(extension, ".vue", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int pages = LastIndexOf(segments, "pages", segments.Length - 2);
            if (pages < 0)
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            List<string> directories = new List<string>();
            for (int i = pages + 1; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
            string? path = BuildPath(directories, name, true);
            return path == null ? null : new PublicEndpoint(path, "page", Relative(segments), "nuxt");
        }

        private static PublicEndpoint? MatchRemix(string[] segments, string file, string extension)
        {
            if (!IsRouterScriptExtension(extension))
            {
                return null;
            }
            int routes = LastIndexOf(segments, "routes", segments.Length - 2);
            if (!IsRemixRoutes(segments, routes))
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith("__", StringComparison.Ordinal))
            {
                return null;
            }

            List<string> parts = new List<string>();
            if (!CollectRemixDirectoryParts(segments, routes, parts) || !CollectRemixFileParts(name, parts, out bool index))
            {
                return null;
            }
            if (!HasRemixPath(parts, index))
            {
                return null;
            }
            bool api = IsRemixApi(parts);
            string path = JoinUrlParts(parts);
            string kind = api ? "api" : "page";
            return new PublicEndpoint(path, kind, Relative(segments), "remix");
        }

        private static PublicEndpoint? MatchSvelteKit(string[] segments, string file)
        {
            int routes = LastIndexOf(segments, "routes", segments.Length - 2);
            if (routes < 1 || !string.Equals(segments[routes - 1], "src", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            bool page = string.Equals(file, "+page.svelte", StringComparison.OrdinalIgnoreCase);
            bool api = string.Equals(file, "+server.js", StringComparison.OrdinalIgnoreCase)
                || string.Equals(file, "+server.ts", StringComparison.OrdinalIgnoreCase);
            if (!page && !api)
            {
                return null;
            }
            List<string> directories = new List<string>();
            for (int i = routes + 1; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
            string? path = BuildPath(directories, null);
            string kind = api ? "api" : "page";
            return path == null ? null : new PublicEndpoint(path, kind, Relative(segments), "sveltekit");
        }

        private static PublicEndpoint? MatchViteHtml(string relative, HashSet<string> siteRoots)
        {
            if (!IsHtmlRelativePath(relative) || siteRoots.Count == 0)
            {
                return null;
            }
            string? matchedRoot = FindViteRoot(relative, siteRoots);
            if (matchedRoot == null)
            {
                return null;
            }
            string underRoot = matchedRoot.Length == 0 ? relative : relative.Substring(matchedRoot.Length + 1);
            string[] parts = underRoot.Split('/');
            int start = IsHtmlRootSegment(parts) ? 1 : 0;
            string name = Path.GetFileNameWithoutExtension(parts[parts.Length - 1]);
            if (IsIgnoredHtmlFile(name))
            {
                return null;
            }
            List<string> directories = DirectorySegments(parts, start);
            string? path = BuildPath(directories, string.Equals(name, IndexSegment, StringComparison.OrdinalIgnoreCase) ? null : parts[parts.Length - 1], false);
            return CreateHtmlEndpoint(path, relative, "vite");
        }

        private static string NormalizeDynamicSegments(string value)
        {
            string[] parts = value.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].StartsWith("$", StringComparison.Ordinal))
                {
                    parts[i] = string.Equals(parts[i], "$", StringComparison.Ordinal) ? "*" : ":" + parts[i].Substring(1);
                }
            }
            return string.Join("/", parts);
        }

        private static List<PublicEndpoint> ReadRouterConfig(string path, string relative, SeoReport report)
        {
            List<PublicEndpoint> endpoints = new List<PublicEndpoint>();
            string text;
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length > 2000000)
                {
                    return endpoints;
                }
                text = File.ReadAllText(path);
            }
            catch (IOException ex)
            {
                LogMessage.Warning(ReadFailurePrefix + relative + ".", ex);
                report.Add(CreateUnreadableFinding(relative, ex));
                return endpoints;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning(ReadFailurePrefix + relative + ": access denied.", ex);
                report.Add(CreateUnreadableFinding(relative, ex));
                return endpoints;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            AddRouterMatches(JsxRoutePattern, text, relative, seen, endpoints);
            if (RouterObjectContext.IsMatch(text))
            {
                AddRouterMatches(ObjectRoutePattern, text, relative, seen, endpoints);
            }
            AddRouterMatches(RouteCallPattern, text, relative, seen, endpoints);
            return endpoints;
        }

        private static void RecordCandidates(List<PublicEndpoint> candidates, Dictionary<string, KeyValuePair<PublicEndpoint, int>> best)
        {
            for (int c = 0; c < candidates.Count; c++)
            {
                PublicEndpoint candidate = candidates[c];
                int priority = string.Equals(candidate.Framework, "html", StringComparison.Ordinal) ? 1 : 0;
                string key = candidate.Kind + "|" + candidate.Path;
                if (!best.TryGetValue(key, out KeyValuePair<PublicEndpoint, int> existing) || priority < existing.Value)
                {
                    best[key] = new KeyValuePair<PublicEndpoint, int>(candidate, priority);
                }
            }
        }

        private static string Relative(string[] segments)
        {
            return string.Join("/", segments);
        }

        private static bool TryConvertDirectory(string segment, out string converted)
        {
            converted = string.Empty;
            if (segment.Length == 0 || IsGroupOrSlotSegment(segment))
            {
                return true;
            }
            if (segment.StartsWith("_", StringComparison.Ordinal))
            {
                return false;
            }
            string? value = ConvertSegment(segment);
            if (value == null)
            {
                return false;
            }
            converted = value;
            return true;
        }

    }
}
