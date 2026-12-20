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

        private static readonly Regex RouterObjectContext = new Regex(
            "createBrowserRouter|createRouter|createMemoryRouter|RouterProvider|useRoutes|\\broutes\\s*=",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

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
                PublicEndpoint? vite = MatchViteHtml(relative, segments, siteRoots);
                if (vite != null)
                {
                    candidates.Add(vite);
                }
                if (IsRouterConfig(relative))
                {
                    candidates.AddRange(ReadRouterConfig(files[i], relative, report));
                }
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
                string segment = directories[i];
                if (segment.Length == 0)
                {
                    continue;
                }
                if (segment.StartsWith("(", StringComparison.Ordinal) && segment.EndsWith(")", StringComparison.Ordinal))
                {
                    continue;
                }
                if (segment.StartsWith("@", StringComparison.Ordinal))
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

            return parts.Count == 0 ? "/" : "/" + string.Join("/", parts);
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

        private static HashSet<string> FindSiteRoots(IReadOnlyList<string> files, string root, SeoReport report)
        {
            HashSet<string> roots = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
            {
                string relative = Path.GetRelativePath(root, files[i]).Replace('\\', '/');
                string name = Path.GetFileName(relative).ToLowerInvariant();
                if (name.StartsWith("vite.config.", StringComparison.Ordinal))
                {
                    string directory = string.Empty;
                    string? parent = Path.GetDirectoryName(relative);
                    if (parent != null)
                    {
                        directory = parent.Replace('\\', '/');
                    }
                    roots.Add(directory);
                }
                else if (string.Equals(name, "package.json", StringComparison.Ordinal))
                {
                    try
                    {
                        FileInfo info = new FileInfo(files[i]);
                        if (info.Length <= 1000000)
                        {
                            string text = File.ReadAllText(files[i]);
                            if (text.IndexOf("\"vite\"", StringComparison.Ordinal) >= 0
                                || text.IndexOf("@vitejs/plugin-", StringComparison.Ordinal) >= 0)
                            {
                                string directory = string.Empty;
                                string? parent = Path.GetDirectoryName(relative);
                                if (parent != null)
                                {
                                    directory = parent.Replace('\\', '/');
                                }
                                roots.Add(directory);
                            }
                        }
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
                }
            }
            return roots;
        }

        private static bool IsRouterConfig(string relative)
        {
            string name = Path.GetFileName(relative).ToLowerInvariant();
            string extension = Path.GetExtension(relative).ToLowerInvariant();
            if (string.Equals(extension, ".js", StringComparison.Ordinal) || string.Equals(extension, ".jsx", StringComparison.Ordinal) || string.Equals(extension, ".ts", StringComparison.Ordinal) || string.Equals(extension, ".tsx", StringComparison.Ordinal))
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
            }
            if (name.EndsWith(".routes.js", StringComparison.Ordinal)
                || name.EndsWith(".routes.jsx", StringComparison.Ordinal)
                || name.EndsWith(".routes.ts", StringComparison.Ordinal)
                || name.EndsWith(".routes.tsx", StringComparison.Ordinal))
            {
                return true;
            }
            return string.Equals(name, "routes.js", StringComparison.Ordinal) || string.Equals(name, "routes.jsx", StringComparison.Ordinal) || string.Equals(name, "routes.ts", StringComparison.Ordinal) || string.Equals(name, "routes.tsx", StringComparison.Ordinal)
                || string.Equals(name, "router.js", StringComparison.Ordinal) || string.Equals(name, "router.jsx", StringComparison.Ordinal) || string.Equals(name, "router.ts", StringComparison.Ordinal) || string.Equals(name, "router.tsx", StringComparison.Ordinal)
                || string.Equals(name, "app-router.js", StringComparison.Ordinal) || string.Equals(name, "app-router.jsx", StringComparison.Ordinal) || string.Equals(name, "app-router.ts", StringComparison.Ordinal) || string.Equals(name, "app-router.tsx", StringComparison.Ordinal)
                || string.Equals(name, "router-config.js", StringComparison.Ordinal) || string.Equals(name, "router-config.jsx", StringComparison.Ordinal) || string.Equals(name, "router-config.ts", StringComparison.Ordinal) || string.Equals(name, "router-config.tsx", StringComparison.Ordinal)
                || string.Equals(name, "app.jsx", StringComparison.Ordinal) || string.Equals(name, "app.tsx", StringComparison.Ordinal) || string.Equals(name, "main.jsx", StringComparison.Ordinal) || string.Equals(name, "main.tsx", StringComparison.Ordinal);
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
            bool api = pages + 1 < segments.Length - 1
                && string.Equals(segments[pages + 1], "api", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase));
            if (!page && !api)
            {
                return null;
            }
            List<string> directories = new List<string>();
            for (int i = pages + 1; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
            string? path = BuildPath(directories, name, true);
            return path == null ? null : new PublicEndpoint(path, api ? "api" : "page", Relative(segments), "astro");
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
            if (name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            List<string> directories = new List<string>();
            for (int i = start; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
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
                && (string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".jsx", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(extension, ".tsx", StringComparison.OrdinalIgnoreCase));
            if (!page && !route)
            {
                return null;
            }

            List<string> directories = new List<string>();
            for (int i = app + 1; i < segments.Length - 1; i++)
            {
                directories.Add(segments[i]);
            }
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
            if (name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "middleware", StringComparison.OrdinalIgnoreCase))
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
            return path == null ? null : new PublicEndpoint(path, api ? "api" : "page", Relative(segments), "next-pages");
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
            if (!string.Equals(extension, ".js", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".jsx", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".ts", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".tsx", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            int routes = LastIndexOf(segments, "routes", segments.Length - 2);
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
                string? segment = ConvertRemixSegment(segments[i]);
                if (segment == null)
                {
                    return null;
                }
                if (segment.Length > 0)
                {
                    parts.Add(segment);
                }
            }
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
                string? converted = ConvertRemixSegment(part);
                if (converted == null)
                {
                    return null;
                }
                if (converted.Length > 0)
                {
                    parts.Add(converted);
                }
            }
            if (parts.Count == 0 && !index)
            {
                return null;
            }
            bool api = parts.Count > 0 && string.Equals(parts[0], "api", StringComparison.OrdinalIgnoreCase);
            return new PublicEndpoint(parts.Count == 0 ? "/" : "/" + string.Join("/", parts), api ? "api" : "page", Relative(segments), "remix");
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
            return path == null ? null : new PublicEndpoint(path, api ? "api" : "page", Relative(segments), "sveltekit");
        }

        private static PublicEndpoint? MatchViteHtml(string relative, string[] segments, HashSet<string> siteRoots)
        {
            if (!string.Equals(Path.GetExtension(relative), ".html", StringComparison.OrdinalIgnoreCase) || siteRoots.Count == 0)
            {
                return null;
            }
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
            if (matchedRoot == null)
            {
                return null;
            }
            string underRoot = matchedRoot.Length == 0 ? relative : relative.Substring(matchedRoot.Length + 1);
            string[] parts = underRoot.Split('/');
            int start = 0;
            if (parts.Length > 1 && (string.Equals(parts[0], "public", StringComparison.Ordinal) || string.Equals(parts[0], "static", StringComparison.Ordinal) || string.Equals(parts[0], "www", StringComparison.Ordinal)))
            {
                start = 1;
            }
            string name = Path.GetFileNameWithoutExtension(parts[parts.Length - 1]);
            if (name.StartsWith("_", StringComparison.Ordinal)
                || string.Equals(name, "404", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "500", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            List<string> directories = new List<string>();
            for (int i = start; i < parts.Length - 1; i++)
            {
                directories.Add(parts[i]);
            }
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
            if (RouterObjectContext.IsMatch(text))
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
    }
}
