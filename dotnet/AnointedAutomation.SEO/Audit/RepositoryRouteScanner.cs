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
        private const string IndexName = "index";
        private const string RouteReadFailurePrefix = "The route scanner could not read ";
        private const string RoutesName = "routes";
        private const string UnreadableRouteCode = "repository.routes.unreadable";

        private static readonly HashSet<string> HtmlRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "public", "static", "www", "dist", "build", "out",
        };

        private static readonly Regex JsxRoutePattern = new Regex(
            "<Route\\b[^>]*\\bpath\\s*=\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        private static readonly Regex ObjectRoutePattern = new Regex(
            "\\bpath\\s*:\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        private static readonly HashSet<string> PageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".js", ".jsx", ".ts", ".tsx", ".mdx", ".md",
        };

        private static readonly Regex RouteCallPattern = new Regex(
            "\\b(?:route|createFileRoute)\\s*\\(\\s*[\"'](?<path>[^\"']+)[\"']",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        private static readonly HashSet<string> RouterNames = new HashSet<string>(StringComparer.Ordinal)
        {
            RoutesName, "router", "app-router", "router-config",
        };

        private static readonly Regex RouterObjectContext = new Regex(
            "createBrowserRouter|createRouter|createMemoryRouter|RouterProvider|useRoutes|\\broutes\\s*=",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        private static readonly HashSet<string> ViteRoots = new HashSet<string>(StringComparer.Ordinal)
        {
            "public", "static", "www",
        };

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
                    candidates.AddRange(ReadRouterConfig(files[i], relative, report));
                }
                AddCandidates(best, candidates);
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

        private static void AddCandidates(Dictionary<string, KeyValuePair<PublicEndpoint, int>> best, List<PublicEndpoint> candidates)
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

        private static void AddRouterMatches(Regex pattern, string text, string relative, HashSet<string> seen, List<PublicEndpoint> endpoints)
        {
            IReadOnlyList<Match> matches = new List<Match>(pattern.ReadMatches(text));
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
                string segment = directories[i];
                if (IsRouteGroup(segment))
                {
                    continue;
                }
                if (segment.StartsWith("_", StringComparison.Ordinal))
                {
                    return null;
                }
                string? converted = ConvertSegment(segment);
                if (converted == null)
                {
                    return null;
                }
                parts.Add(converted);
            }

            if (file != null && !(dropIndex && string.Equals(file, IndexName, StringComparison.OrdinalIgnoreCase)))
            {
                string? converted = ConvertSegment(file);
                if (converted == null)
                {
                    return null;
                }
                parts.Add(converted);
            }

            return RoutePath(parts);
        }

        private static List<string> CollectDirectories(string[] segments, int start)
        {
            List<string> directories = new List<string>();
            for (int i = start; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
            return directories;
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

        private static PublicEndpoint? CreateEndpoint(string? path, string kind, string[] segments, string framework)
        {
            return path == null ? null : new PublicEndpoint(path, kind, Relative(segments), framework);
        }

        private static string DirectoryOf(string relative)
        {
            string? parent = Path.GetDirectoryName(relative);
            return parent == null ? string.Empty : parent.Replace('\\', '/');
        }

        private static string? FindMatchingRoot(string relative, HashSet<string> siteRoots)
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

        private static HashSet<string> FindSiteRoots(IReadOnlyList<string> files, string root, SeoReport report)
        {
            HashSet<string> roots = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
            {
                string relative = Path.GetRelativePath(root, files[i]).Replace('\\', '/');
                string name = Path.GetFileName(relative).ToLowerInvariant();
                if (name.StartsWith("vite.config.", StringComparison.Ordinal)
                    || (string.Equals(name, "package.json", StringComparison.Ordinal) && UsesVite(files[i], relative, report)))
                {
                    roots.Add(DirectoryOf(relative));
                }
            }
            return roots;
        }

        private static bool IsAstroApi(string[] segments, int pages, string extension)
        {
            return pages + 1 < segments.Length - 1
                && string.Equals(segments[pages + 1], "api", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsHiddenPage(string name)
        {
            return name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRouteGroup(string segment)
        {
            return segment.Length == 0 || segment.StartsWith("@", StringComparison.Ordinal)
                || (segment.StartsWith("(", StringComparison.Ordinal) && segment.EndsWith(")", StringComparison.Ordinal));
        }

        private static bool IsRouterConfig(string relative)
        {
            string name = Path.GetFileName(relative).ToLowerInvariant();
            string extension = Path.GetExtension(relative).ToLowerInvariant();
            if (!IsScript(extension))
            {
                return false;
            }
            string[] segments = relative.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                if (string.Equals(segments[i], "router", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segments[i], RoutesName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            string stem = Path.GetFileNameWithoutExtension(name);
            if (stem.EndsWith(".routes", StringComparison.Ordinal) || RouterNames.Contains(stem))
            {
                return true;
            }
            return IsRouterEntry(stem, extension);
        }

        private static bool IsRouterEntry(string stem, string extension)
        {
            return (string.Equals(stem, "app", StringComparison.Ordinal) || string.Equals(stem, "main", StringComparison.Ordinal))
                && (string.Equals(extension, ".jsx", StringComparison.Ordinal) || string.Equals(extension, ".tsx", StringComparison.Ordinal));
        }

        private static bool IsScript(string extension)
        {
            return string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".jsx", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".tsx", StringComparison.OrdinalIgnoreCase);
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

            bool page = string.Equals(extension, ".astro", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".mdx", StringComparison.OrdinalIgnoreCase);
            bool api = IsAstroApi(segments, pages, extension);
            if (!page && !api)
            {
                return null;
            }
            List<string> directories = CollectDirectories(segments, pages + 1);
            string? path = BuildPath(directories, name, true);
            return CreateEndpoint(path, api ? "api" : "page", segments, "astro");
        }

        private static PublicEndpoint? MatchHtml(string[] segments, string file, string extension)
        {
            if (!string.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int start = 0;
            if (segments.Length > 1 && HtmlRoots.Contains(segments[0]))
            {
                start = 1;
            }
            else if (segments.Length > 1)
            {
                return null;
            }

            string name = Path.GetFileNameWithoutExtension(file);
            if (IsHiddenPage(name))
            {
                return null;
            }
            List<string> directories = CollectDirectories(segments, start);
            string? path = BuildPath(directories, string.Equals(name, IndexName, StringComparison.OrdinalIgnoreCase) ? null : file, false);
            return path == null ? null : new PublicEndpoint(path, "page", Relative(segments), "html");
        }

        private static PublicEndpoint? MatchNextApp(string[] segments, string file, string extension)
        {
            int app = LastIndexOf(segments, "app", segments.Length - 2);
            if (app < 0)
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            bool page = string.Equals(name, "page", StringComparison.OrdinalIgnoreCase)
                && (PageExtensions.Contains(extension) || string.Equals(extension, ".mdx", StringComparison.OrdinalIgnoreCase));
            bool route = string.Equals(name, "route", StringComparison.OrdinalIgnoreCase)
                && IsScript(extension);
            if (!page && !route)
            {
                return null;
            }

            List<string> directories = CollectDirectories(segments, app + 1);
            string? path = BuildPath(directories, null);
            if (path == null)
            {
                return null;
            }
            return new PublicEndpoint(path, route ? "api" : "page", Relative(segments), "next-app");
        }

        private static PublicEndpoint? MatchNextPages(string[] segments, string file, string extension)
        {
            int pages = LastIndexOf(segments, "pages", segments.Length - 2);
            if (pages < 0 || !PageExtensions.Contains(extension))
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            if (IsHiddenPage(name) || string.Equals(name, "middleware", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            List<string> directories = new List<string>();
            bool api = false;
            for (int i = pages + 1; i < segments.Length - 1; i++)
            {
                if (!api && string.Equals(segments[i], "api", StringComparison.OrdinalIgnoreCase))
                {
                    api = true;
                }
                directories.Add(segments[i]);
            }
            string? path = BuildPath(directories, name, true);
            return CreateEndpoint(path, api ? "api" : "page", segments, "next-pages");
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
            List<string> directories = CollectDirectories(segments, pages + 1);
            string? path = BuildPath(directories, name, true);
            return path == null ? null : new PublicEndpoint(path, "page", Relative(segments), "nuxt");
        }

        private static PublicEndpoint? MatchRemix(string[] segments, string file, string extension)
        {
            if (!IsScript(extension))
            {
                return null;
            }
            int routes = LastIndexOf(segments, RoutesName, segments.Length - 2);
            if (routes < 1
                || routes >= segments.Length - 1
                || !string.Equals(segments[routes - 1], "app", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith("__", StringComparison.Ordinal))
            {
                return null;
            }

            List<string> parts = new List<string>();
            for (int i = routes + 1; i < segments.Length - 1; i++)
            {
                if (!TryAddRemixSegment(parts, segments[i]))
                {
                    return null;
                }
            }
            return MatchRemixFile(segments, name, parts);
        }

        private static PublicEndpoint? MatchRemixFile(string[] segments, string name, List<string> parts)
        {
            string[] routeParts = name.Split('.');
            bool index = false;
            for (int i = 0; i < routeParts.Length; i++)
            {
                string part = routeParts[i];
                if (string.Equals(part, "_index", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(part, IndexName, StringComparison.OrdinalIgnoreCase))
                {
                    index = true;
                    continue;
                }
                if (!TryAddRemixSegment(parts, part))
                {
                    return null;
                }
            }
            if (parts.Count == 0 && !index)
            {
                return null;
            }
            bool api = parts.Count > 0 && string.Equals(parts[0], "api", StringComparison.OrdinalIgnoreCase);
            return new PublicEndpoint(RoutePath(parts), api ? "api" : "page", Relative(segments), "remix");
        }

        private static PublicEndpoint? MatchSvelteKit(string[] segments, string file)
        {
            int routes = LastIndexOf(segments, RoutesName, segments.Length - 2);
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
            List<string> directories = CollectDirectories(segments, routes + 1);
            string? path = BuildPath(directories, null);
            return CreateEndpoint(path, api ? "api" : "page", segments, "sveltekit");
        }

        private static PublicEndpoint? MatchViteHtml(string relative, HashSet<string> siteRoots)
        {
            if (!string.Equals(Path.GetExtension(relative), ".html", StringComparison.OrdinalIgnoreCase) || siteRoots.Count == 0)
            {
                return null;
            }
            string? matchedRoot = FindMatchingRoot(relative, siteRoots);
            if (matchedRoot == null)
            {
                return null;
            }
            string underRoot = matchedRoot.Length == 0 ? relative : relative.Substring(matchedRoot.Length + 1);
            string[] parts = underRoot.Split('/');
            int start = parts.Length > 1 && ViteRoots.Contains(parts[0]) ? 1 : 0;
            string name = Path.GetFileNameWithoutExtension(parts[parts.Length - 1]);
            if (IsHiddenPage(name))
            {
                return null;
            }
            List<string> directories = CollectDirectories(parts, start);
            string? path = BuildPath(directories, string.Equals(name, IndexName, StringComparison.OrdinalIgnoreCase) ? null : parts[parts.Length - 1], false);
            return path == null ? null : new PublicEndpoint(path, "page", relative, "vite");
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
                LogMessage.Warning(RouteReadFailurePrefix + relative + ".", ex);
                report.Add(new SeoFinding(UnreadableRouteCode, SeoSeverity.Warning, RouteReadFailurePrefix + relative + ": " + ex.Message, null));
                return endpoints;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning(RouteReadFailurePrefix + relative + ": access denied.", ex);
                report.Add(new SeoFinding(UnreadableRouteCode, SeoSeverity.Warning, RouteReadFailurePrefix + relative + ": " + ex.Message, null));
                return endpoints;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            AddRouterMatches(JsxRoutePattern, text, relative, seen, endpoints);
            if (RouterObjectContext.CheckedIsMatch(text))
            {
                AddRouterMatches(ObjectRoutePattern, text, relative, seen, endpoints);
            }
            AddRouterMatches(RouteCallPattern, text, relative, seen, endpoints);
            return endpoints;
        }

        private static string Relative(string[] segments)
        {
            return string.Join("/", segments);
        }

        private static string RoutePath(List<string> parts) => "/" + string.Join("/", parts);

        private static bool TryAddRemixSegment(List<string> parts, string part)
        {
            string? converted = ConvertRemixSegment(part);
            if (converted == null)
            {
                return false;
            }
            if (converted.Length > 0)
            {
                parts.Add(converted);
            }
            return true;
        }

        private static bool UsesVite(string file, string relative, SeoReport report)
        {
            try
            {
                FileInfo info = new FileInfo(file);
                if (info.Length > 1000000)
                {
                    return false;
                }
                string text = File.ReadAllText(file);
                return text.IndexOf("\"vite\"", StringComparison.Ordinal) >= 0
                    || text.IndexOf("@vitejs/plugin-", StringComparison.Ordinal) >= 0;
            }
            catch (IOException ex)
            {
                LogMessage.Warning(RouteReadFailurePrefix + relative + ".", ex);
                report.Add(new SeoFinding(UnreadableRouteCode, SeoSeverity.Warning, RouteReadFailurePrefix + relative + ": " + ex.Message, null));
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning(RouteReadFailurePrefix + relative + ": access denied.", ex);
                report.Add(new SeoFinding(UnreadableRouteCode, SeoSeverity.Warning, RouteReadFailurePrefix + relative + ": " + ex.Message, null));
            }
            return false;
        }
    }
}
