// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { closeSync, openSync, readdirSync, readFileSync, readSync, statSync } from "node:fs";
import { basename, dirname, extname, isAbsolute, join, relative, resolve } from "node:path";
import { checkJsonLd, checkLlms, checkLlmsJson, checkRobots } from "./agent-files.js";
import { logError, logWarning } from "./log.js";
import { checkMeta } from "./meta.js";
import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";

const PAGE_EXTENSIONS = new Set([".js", ".jsx", ".ts", ".tsx", ".mdx", ".md"]);
const HTML_ROOTS = new Set(["public", "static", "www", "dist", "build", "out"]);
const STATIC_ROOTS = ["", "public", "static", "www", "dist", "build", "out"];
const CANONICAL_ORIGIN_PATTERN = /<link[^>]*rel\s*=\s*["']canonical["'][^>]*href\s*=\s*["'](https?:\/\/[^/"']+)/i;
const JSX_ROUTE_PATTERN = /<Route\b[^>]*\bpath\s*=\s*["']([^"']+)["']/gi;
const OBJECT_ROUTE_PATTERN = /\bpath\s*:\s*["']([^"']+)["']/g;
const ROUTE_CALL_PATTERN = /\b(?:route|createFileRoute)\s*\(\s*["']([^"']+)["']/g;
const ROUTER_OBJECT_CONTEXT = /createBrowserRouter|createRouter|createMemoryRouter|RouterProvider|useRoutes|\broutes\s*=/i;

const REPOSITORY_DEFAULTS = Object.freeze({
  excludeDirectories: Object.freeze([
    ".git", ".hg", ".svn", ".next", ".nuxt", ".output", ".svelte-kit", ".astro", ".turbo", ".cache",
    "node_modules", "bower_components", "vendor", "bin", "obj", "dist", "build", "out", "coverage",
    "target", ".venv", "venv", "__pycache__", "Pods",
  ]),
  maxFiles: 50000,
  feedPaths: Object.freeze(["openai.json", "feed.json", "products.jsonl"]),
  baseUrl: null,
});

/**
 * Audits a local repository instead of a live site: maps page and API routes from framework conventions (Next.js app
 * and pages, SvelteKit, Astro, Nuxt, Remix, React Router/TanStack route config, Vite HTML and static HTML), then checks the repository's robots.txt, sitemap, llms files,
 * product feeds and any static HTML. It makes no network requests.
 *
 * @param {string} root The repository directory.
 * @param {Partial<typeof REPOSITORY_DEFAULTS> & {reader?: {readdirSync: Function, readFileSync: Function}}} [options] `reader` replaces the
 *   directory and file reads (for a virtual file system or a test).
 * @returns {{root: string, endpoints: Array<{path: string, kind: string, file: string, framework: string}>, report: SeoReport, resources: Array<{path: string, file: string, found: boolean}>, toText: () => string, toJson: () => string}}
 */
export function auditRepository(root, options = {}) {
  if (typeof root !== "string" || root.trim() === "") {
    throw new TypeError("auditRepository() needs a repository directory.");
  }
  const fullRoot = resolve(root);
  let stats;
  try {
    stats = statSync(fullRoot);
  } catch (error) {
    logError("repository.auditRepository", `The repository directory ${fullRoot} could not be read, so the audit stops.`, error);
    throw new TypeError(`The repository directory does not exist: ${fullRoot}`, { cause: error });
  }
  if (!stats.isDirectory()) {
    throw new TypeError(`The repository path is not a directory: ${fullRoot}`);
  }

  const settings = createRepositorySettings(options);
  validateRepositoryReader(settings);
  validateRepositoryMaxFiles(settings);

  const report = new SeoReport();
  const files = walk(fullRoot, settings, report);
  const endpoints = scanRoutes(files, fullRoot, report, settings.reader);
  if (endpoints.length === 0) {
    report.add(new SeoFinding("repository.endpoints.missing", SeoSeverity.Warning, "No page or API routes matched a known convention.", null));
  }

  const resources = [];
  auditRepositoryResources(fullRoot, settings, report, resources, endpoints);
  auditRepositoryHtmlEndpoints(fullRoot, settings, report, endpoints);

  return {
    root: fullRoot,
    endpoints,
    report,
    resources,
    toText() {
      const lines = [`SEO code audit ${fullRoot}: ${report.score}/100 (${report.passed ? "passed" : "failed"})`, "Endpoints:"];
      if (endpoints.length === 0) {
        lines.push("  (none found)");
      }
      for (const endpoint of endpoints) {
        lines.push(`  ${endpoint.kind.padEnd(5)} ${endpoint.path}  ${endpoint.file} (${endpoint.framework})`);
      }
      lines.push("Findings:");
      for (const finding of report.findings) {
        lines.push(`  ${finding.toString()}`);
      }
      lines.push("Resources:");
      for (const resource of resources) {
        lines.push(`  ${resource.path} -> ${resource.found ? resource.file : "(missing)"}`);
      }
      return `${lines.join("\n")}\n`;
    },
    toJson() {
      return JSON.stringify({
        root: fullRoot,
        passed: report.passed,
        score: report.score,
        errors: report.errorCount,
        warnings: report.warningCount,
        info: report.infoCount,
        endpoints,
        findings: report.findings.map((finding) => ({
          code: finding.code,
          severity: finding.severity,
          message: finding.message,
          page: finding.page,
        })),
        resources,
      }, null, 2);
    },
  };
}

function createRepositorySettings(options) {
  return {
    excludeDirectories: options.excludeDirectories ?? REPOSITORY_DEFAULTS.excludeDirectories,
    maxFiles: options.maxFiles ?? REPOSITORY_DEFAULTS.maxFiles,
    feedPaths: options.feedPaths ?? REPOSITORY_DEFAULTS.feedPaths,
    baseUrl: options.baseUrl ?? null,
    reader: options.reader ?? { readdirSync, readFileSync },
  };
}

function validateRepositoryReader(settings) {
  if (typeof settings.reader.readdirSync !== "function" || typeof settings.reader.readFileSync !== "function") {
    throw new TypeError("auditRepository() reader needs readdirSync and readFileSync functions.");
  }
}

function validateRepositoryMaxFiles(settings) {
  if (!Number.isInteger(settings.maxFiles) || settings.maxFiles <= 0) {
    throw new TypeError("auditRepository() needs a positive maxFiles.");
  }
}

function auditRepositoryResources(fullRoot, settings, report, resources, endpoints) {
  checkRepositoryRobots(fullRoot, report, resources);
  const locations = new Set();
  const sitemapRead = checkRepositorySitemap(fullRoot, report, resources, locations);
  checkRepositoryLlms(fullRoot, report, resources);
  checkRepositoryLlmsJson(fullRoot, report, resources);
  checkRepositoryFeeds(fullRoot, settings, report, resources);
  checkRepositorySitemapRoutes(endpoints, locations, sitemapRead, report);
}

function checkRepositoryRobots(fullRoot, report, resources) {
  const robots = findResource(fullRoot, "robots.txt", resources);
  if (robots.found) {
    checkRobots(readCapped(join(fullRoot, robots.file)), robots.path, report);
  } else {
    report.add(new SeoFinding("repository.robots.missing", SeoSeverity.Warning, "No robots.txt in the repository or a static root.", robots.path));
  }
}

function checkRepositorySitemap(fullRoot, report, resources, locations) {
  const sitemap = findResource(fullRoot, "sitemap.xml", resources);
  if (!sitemap.found) {
    report.add(new SeoFinding("repository.sitemap.missing", SeoSeverity.Warning, "No sitemap.xml in the repository or a static root.", sitemap.path));
    return false;
  }
  const sitemapRead = readSitemap(join(fullRoot, sitemap.file), fullRoot, locations, report, sitemap.path, new Set());
  if (sitemapRead && locations.size === 0) {
    report.add(new SeoFinding("repository.sitemap.empty", SeoSeverity.Warning, "The sitemap lists no URLs.", sitemap.path));
  }
  return sitemapRead;
}

function checkRepositoryLlms(fullRoot, report, resources) {
  const llms = findResource(fullRoot, "llms.txt", resources);
  if (llms.found) {
    checkLlms(readCapped(join(fullRoot, llms.file)), llms.path, report);
  } else {
    report.add(new SeoFinding("repository.llms.missing", SeoSeverity.Info, "No llms.txt in the repository or a static root.", llms.path));
  }
}

function checkRepositoryLlmsJson(fullRoot, report, resources) {
  const llmsJson = findResource(fullRoot, "llms.json", resources);
  if (llmsJson.found) {
    checkLlmsJson(readCapped(join(fullRoot, llmsJson.file)), llmsJson.path, report);
  } else {
    report.add(new SeoFinding("repository.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", llmsJson.path));
  }
}

function checkRepositoryFeeds(fullRoot, settings, report, resources) {
  let feedFound = false;
  for (const feedPath of settings.feedPaths) {
    const feed = findResource(fullRoot, feedPath, resources);
    if (feed.found) {
      feedFound = true;
      break;
    }
  }
  if (!feedFound) {
    report.add(new SeoFinding("repository.feed.missing", SeoSeverity.Info, "No agent product feed in the repository or a static root.", null));
  }
}

function checkRepositorySitemapRoutes(endpoints, locations, sitemapRead, report) {
  if (!sitemapRead) {
    return;
  }
  for (const endpoint of endpoints) {
    if (endpoint.kind !== "page" || endpoint.path.includes(":") || endpoint.path.includes("*")) {
      continue;
    }
    if (!locations.has(normalizePath(endpoint.path))) {
      report.add(new SeoFinding("sitemap.route.missing", SeoSeverity.Warning, `The sitemap does not list ${endpoint.path} (${endpoint.file}).`, endpoint.path));
    }
  }
}

function auditRepositoryHtmlEndpoints(fullRoot, settings, report, endpoints) {
  for (const endpoint of endpoints) {
    if (endpoint.framework !== "html" && endpoint.framework !== "vite") {
      continue;
    }
    const html = readCapped(join(fullRoot, endpoint.file.split("/").join("/")));
    const page = pageUrl(html, endpoint.path, settings.baseUrl);
    report.addRange(checkMeta(html, page));
    checkJsonLd(html, page, report);
  }
}

function walk(root, settings, report) {
  const excluded = new Set(settings.excludeDirectories.map((name) => name.toLowerCase()));
  const files = [];
  const pending = [root];
  while (pending.length > 0) {
    const directory = pending.pop();
    let entries;
    try {
      entries = settings.reader.readdirSync(directory, { withFileTypes: true });
    } catch (error) {
      logWarning("repository.walk", `The directory ${directory} could not be read, so it is skipped and reported.`, error);
      report.add(new SeoFinding("repository.scan.unreadable", SeoSeverity.Warning, `The audit could not read ${directory}: ${error.message}`, null));
      continue;
    }
    for (const entry of entries) {
      if (!processEntry(entry, directory, excluded, files, settings, report, pending)) {
        return files;
      }
    }
  }
  files.sort();
  return files;
}

function processEntry(entry, directory, excluded, files, settings, report, pending) {
  const full = join(directory, entry.name);
  if (entry.isDirectory()) {
    if (!excluded.has(entry.name.toLowerCase())) {
      pending.push(full);
    }
  } else if (entry.isFile()) {
    if (files.length >= settings.maxFiles) {
      report.add(new SeoFinding("repository.scan.truncated", SeoSeverity.Warning, `The scan stopped at ${settings.maxFiles} files, so later routes were not inspected.`, null));
      files.sort();
      return false;
    }
    files.push(full);
  }
  return true;
}

function scanRoutes(files, root, report, reader) {
  const siteRoots = findSiteRoots(files, root, report, reader);
  const best = new Map();
  for (const file of files) {
    const relativePath = relative(root, file).split("\\").join("/");
    const candidates = [];
    const endpoint = matchRoute(relativePath.split("/"));
    if (endpoint !== null) {
      candidates.push(endpoint);
    }
    const vite = matchViteHtml(relativePath, siteRoots);
    if (vite !== null) {
      candidates.push(vite);
    }
    if (isRouterConfig(relativePath)) {
      candidates.push(...readRouterConfig(file, relativePath, report, reader));
    }
    for (const candidate of candidates) {
      const priority = candidate.framework === "html" ? 1 : 0;
      const key = `${candidate.kind}|${candidate.path}`;
      const existing = best.get(key);
      if (!existing || priority < existing.priority) {
        best.set(key, { endpoint: candidate, priority });
      }
    }
  }
  return [...best.values()]
    .map((entry) => entry.endpoint)
    .sort((left, right) => (left.path === right.path ? left.kind.localeCompare(right.kind) : left.path.localeCompare(right.path)));
}

function matchRoute(segments) {
  const file = segments[segments.length - 1];
  const extension = extname(file).toLowerCase();
  return matchNextApp(segments, file, extension)
    ?? matchRemix(segments, file, extension)
    ?? matchSvelteKit(segments, file)
    ?? matchAstro(segments, file, extension)
    ?? matchNextPages(segments, file, extension)
    ?? matchNuxt(segments, file, extension)
    ?? matchHtml(segments, file, extension);
}

function matchNextApp(segments, file, extension) {
  const app = lastIndexOf(segments, "app", segments.length - 2);
  if (app < 0) {
    return null;
  }
  const name = basename(file, extension);
  const page = name.toLowerCase() === "page" && PAGE_EXTENSIONS.has(extension);
  const route = name.toLowerCase() === "route" && [".js", ".jsx", ".ts", ".tsx"].includes(extension);
  if (!page && !route) {
    return null;
  }
  const path = buildPath(segments.slice(app + 1, -1), null);
  return path === null ? null : { path, kind: route ? "api" : "page", file: segments.join("/"), framework: "next-app" };
}

function matchNextPages(segments, file, extension) {
  const pages = lastIndexOf(segments, "pages", segments.length - 2);
  if (pages < 0 || !PAGE_EXTENSIONS.has(extension)) {
    return null;
  }
  const name = basename(file, extension);
  if (name.startsWith("_") || ["404", "500", "middleware"].includes(name.toLowerCase())) {
    return null;
  }
  const directories = segments.slice(pages + 1, -1);
  const api = directories.some((segment) => segment.toLowerCase() === "api");
  const path = buildPath(directories, name, true);
  return path === null ? null : { path, kind: api ? "api" : "page", file: segments.join("/"), framework: "next-pages" };
}

function matchRemix(segments, file, extension) {
  if (![".js", ".jsx", ".ts", ".tsx"].includes(extension)) {
    return null;
  }
  const routes = lastIndexOf(segments, "routes", segments.length - 2);
  if (!isRemixRoutesSegment(segments, routes)) {
    return null;
  }
  const name = basename(file, extension);
  if (name.startsWith("__")) {
    return null;
  }

  const directoryParts = collectRemixParts(segments, routes + 1);
  if (directoryParts === null) {
    return null;
  }
  const parts = appendRemixNameParts(name, directoryParts);
  if (parts === null) {
    return null;
  }

  const api = parts.length > 0 && parts[0].toLowerCase() === "api";
  return {
    path: parts.length === 0 ? "/" : `/${parts.join("/")}`,
    kind: api ? "api" : "page",
    file: segments.join("/"),
    framework: "remix",
  };
}

function isRemixRoutesSegment(segments, routes) {
  return routes >= 1 && routes < segments.length - 1 && segments[routes - 1].toLowerCase() === "app";
}

function collectRemixParts(segments, start) {
  const parts = [];
  for (const segment of segments.slice(start, -1)) {
    const converted = convertRemixSegment(segment);
    if (converted === null) {
      return null;
    }
    if (converted !== "") {
      parts.push(converted);
    }
  }
  return parts;
}

function appendRemixNameParts(name, parts) {
  const combined = [...parts];
  let index = false;
  for (const part of name.split(".")) {
    if (part.toLowerCase() === "_index" || part.toLowerCase() === "index") {
      index = true;
      continue;
    }
    const converted = convertRemixSegment(part);
    if (converted === null) {
      return null;
    }
    if (converted !== "") {
      combined.push(converted);
    }
  }
  if (combined.length === 0 && !index) {
    return null;
  }
  return combined;
}

function convertRemixSegment(segment) {
  if (segment === "") {
    return "";
  }
  if (segment.startsWith("_")) {
    return "";
  }
  if (segment === "$") {
    return "*";
  }
  if (segment.startsWith("$")) {
    return `:${segment.slice(1)}`;
  }
  return segment;
}

function matchSvelteKit(segments, file) {
  const routes = lastIndexOf(segments, "routes", segments.length - 2);
  if (routes < 1 || segments[routes - 1].toLowerCase() !== "src") {
    return null;
  }
  const page = file.toLowerCase() === "+page.svelte";
  const api = ["+server.js", "+server.ts"].includes(file.toLowerCase());
  if (!page && !api) {
    return null;
  }
  const path = buildPath(segments.slice(routes + 1, -1), null);
  return path === null ? null : { path, kind: api ? "api" : "page", file: segments.join("/"), framework: "sveltekit" };
}

function matchAstro(segments, file, extension) {
  const pages = lastIndexOf(segments, "pages", segments.length - 2);
  if (pages < 1 || segments[pages - 1].toLowerCase() !== "src") {
    return null;
  }
  const name = basename(file, extension);
  if (name.startsWith("_")) {
    return null;
  }
  const page = [".astro", ".md", ".mdx"].includes(extension);
  const api = segments[pages + 1]?.toLowerCase() === "api" && [".js", ".ts"].includes(extension);
  if (!page && !api) {
    return null;
  }
  const path = buildPath(segments.slice(pages + 1, -1), name, true);
  return path === null ? null : { path, kind: api ? "api" : "page", file: segments.join("/"), framework: "astro" };
}

function matchNuxt(segments, file, extension) {
  if (extension !== ".vue") {
    return null;
  }
  const pages = lastIndexOf(segments, "pages", segments.length - 2);
  if (pages < 0) {
    return null;
  }
  const name = basename(file, extension);
  const path = buildPath(segments.slice(pages + 1, -1), name, true);
  return path === null ? null : { path, kind: "page", file: segments.join("/"), framework: "nuxt" };
}

function matchHtml(segments, file, extension) {
  if (extension !== ".html") {
    return null;
  }
  let start = 0;
  if (segments.length > 1 && HTML_ROOTS.has(segments[0].toLowerCase())) {
    start = 1;
  } else if (segments.length > 1) {
    return null;
  }
  const name = basename(file, extension);
  if (name.startsWith("_") || ["404", "500"].includes(name.toLowerCase())) {
    return null;
  }
  const path = buildPath(segments.slice(start, -1), name.toLowerCase() === "index" ? null : file, false);
  return path === null ? null : { path, kind: "page", file: segments.join("/"), framework: "html" };
}

function isRouterConfig(relativePath) {
  const name = basename(relativePath).toLowerCase();
  const extension = extname(name);
  if ([".js", ".jsx", ".ts", ".tsx"].includes(extension)) {
    const segments = relativePath.split("/");
    for (let i = 0; i < segments.length - 1; i += 1) {
      if (segments[i].toLowerCase() === "router" || segments[i].toLowerCase() === "routes") {
        return true;
      }
    }
  }
  if (/\.routes\.(js|jsx|ts|tsx)$/.test(name)) {
    return true;
  }
  return [
    "routes.js", "routes.jsx", "routes.ts", "routes.tsx",
    "router.js", "router.jsx", "router.ts", "router.tsx",
    "app-router.js", "app-router.jsx", "app-router.ts", "app-router.tsx",
    "router-config.js", "router-config.jsx", "router-config.ts", "router-config.tsx",
    "app.jsx", "app.tsx", "main.jsx", "main.tsx",
  ].includes(name);
}

function readRouterConfig(file, relativePath, report, reader) {
  let text;
  try {
    if (statSync(file).size > 2000000) {
      return [];
    }
    text = reader.readFileSync(file, "utf8");
  } catch (error) {
    logWarning("repository.readRouterConfig", `The router file ${relativePath} could not be read, so it is skipped and reported.`, error);
    report.add(new SeoFinding("repository.routes.unreadable", SeoSeverity.Warning, `The route scanner could not read ${relativePath}: ${error.message}`, null));
    return [];
  }

  const endpoints = [];
  const seen = new Set();
  addRouterMatches(JSX_ROUTE_PATTERN, text, relativePath, seen, endpoints);
  if (ROUTER_OBJECT_CONTEXT.test(text)) {
    addRouterMatches(OBJECT_ROUTE_PATTERN, text, relativePath, seen, endpoints);
  }
  addRouterMatches(ROUTE_CALL_PATTERN, text, relativePath, seen, endpoints);
  return endpoints;
}

function addRouterMatches(pattern, text, relativePath, seen, endpoints) {
  for (const match of text.matchAll(pattern)) {
    let value = match[1].trim();
    if (value === "" || value === "*" || value === "**" || /^https?:/i.test(value)) {
      continue;
    }
    if (!value.startsWith("/")) {
      value = `/${value}`;
    }
    value = normalizeDynamicSegments(value);
    value = value.length > 1 ? value.replace(/\/+$/, "") : value;
    if (!seen.has(value)) {
      seen.add(value);
      endpoints.push({ path: value, kind: "page", file: relativePath, framework: "router-config" });
    }
  }
}

function normalizeDynamicSegments(value) {
  return value
    .split("/")
    .map((part) => (part.startsWith("$") ? (part === "$" ? "*" : `:${part.slice(1)}`) : part))
    .join("/");
}

function findSiteRoots(files, root, report, reader) {
  const roots = new Set();
  for (const file of files) {
    const relativePath = relative(root, file).split("\\").join("/");
    const name = basename(relativePath).toLowerCase();
    if (name.startsWith("vite.config.")) {
      roots.add(packageRoot(relativePath));
    } else if (name === "package.json" && packageUsesVite(file, relativePath, report, reader)) {
      roots.add(packageRoot(relativePath));
    }
  }
  return roots;
}

function packageRoot(relativePath) {
  const directory = dirname(relativePath);
  return directory === "." ? "" : directory;
}

function packageUsesVite(file, relativePath, report, reader) {
  try {
    if (statSync(file).size > 1000000) {
      return false;
    }
    const text = reader.readFileSync(file, "utf8");
    return text.includes('"vite"') || text.includes("@vitejs/plugin-");
  } catch (error) {
    logWarning("repository.findViteRoots", `The package file ${relativePath} could not be read, so it is skipped and reported.`, error);
    report.add(new SeoFinding("repository.routes.unreadable", SeoSeverity.Warning, `The route scanner could not read ${relativePath}: ${error.message}`, null));
    return false;
  }
}

function matchViteHtml(relativePath, siteRoots) {
  if (extname(relativePath).toLowerCase() !== ".html" || siteRoots.size === 0) {
    return null;
  }
  const matchedRoot = findViteRoot(relativePath, siteRoots);
  if (matchedRoot === null) {
    return null;
  }
  const path = viteHtmlPath(relativePath, matchedRoot);
  return path === null ? null : { path, kind: "page", file: relativePath, framework: "vite" };
}

function findViteRoot(relativePath, siteRoots) {
  let matchedRoot = null;
  for (const siteRoot of siteRoots) {
    if (siteRoot === "" || (relativePath.startsWith(`${siteRoot}/`) && (matchedRoot === null || siteRoot.length > matchedRoot.length))) {
      matchedRoot = siteRoot;
    }
  }
  return matchedRoot;
}

function viteHtmlPath(relativePath, matchedRoot) {
  const underRoot = matchedRoot === "" ? relativePath : relativePath.slice(matchedRoot.length + 1);
  const parts = underRoot.split("/");
  const start = parts.length > 1 && ["public", "static", "www"].includes(parts[0].toLowerCase()) ? 1 : 0;
  const name = basename(parts[parts.length - 1], ".html");
  if (name.startsWith("_") || ["404", "500"].includes(name.toLowerCase())) {
    return null;
  }
  return buildPath(parts.slice(start, -1), name.toLowerCase() === "index" ? null : parts[parts.length - 1], false);
}

function buildPath(directories, file, dropIndex = false) {
  const parts = [];
  for (const segment of directories) {
    const converted = convertPathDirectory(segment);
    if (converted === null) {
      return null;
    }
    if (converted !== "") {
      parts.push(converted);
    }
  }
  if (file !== null && !(dropIndex && file.toLowerCase() === "index")) {
    const converted = convertSegment(file);
    if (converted === null) {
      return null;
    }
    parts.push(converted);
  }
  return parts.length === 0 ? "/" : `/${parts.join("/")}`;
}

function convertPathDirectory(segment) {
  if (!segment || (segment.startsWith("(") && segment.endsWith(")")) || segment.startsWith("@")) {
    return "";
  }
  if (segment.startsWith("_")) {
    return null;
  }
  return convertSegment(segment);
}

function convertSegment(segment) {
  if (segment.length > 4 && segment.startsWith("[[") && segment.endsWith("]]")) {
    const name = segment.slice(2, -2);
    return name.startsWith("...") ? `*${name.slice(3)}?` : `:${name}?`;
  }
  if (segment.length > 3 && segment.startsWith("[") && segment.endsWith("]")) {
    const name = segment.slice(1, -1);
    return name.startsWith("...") ? `*${name.slice(3)}` : `:${name}`;
  }
  return segment;
}

function lastIndexOf(segments, value, start) {
  for (let i = Math.min(start, segments.length - 1); i >= 0; i -= 1) {
    if (segments[i].toLowerCase() === value) {
      return i;
    }
  }
  return -1;
}

function findResource(root, name, resources) {
  const normalized = name.replaceAll("\\", "/").replace(/^\/+/, "");
  for (const staticRoot of STATIC_ROOTS) {
    const relativePath = staticRoot === "" ? normalized : `${staticRoot}/${normalized}`;
    try {
      if (statSync(join(root, relativePath)).isFile()) {
        const found = { path: `/${normalized}`, file: relativePath, found: true };
        resources.push(found);
        return found;
      }
    } catch (error) {
      logWarning("repository.findResource", `The resource ${relativePath} could not be read, so the next static root is tried.`, error);
      // Try the next static root.
    }
  }
  const missing = { path: `/${normalized}`, file: "", found: false };
  resources.push(missing);
  return missing;
}

function readSitemap(path, root, locations, report, reportPath, visited) {
  const fullPath = resolve(path);
  if (visited.has(fullPath)) {
    return true;
  }
  visited.add(fullPath);
  let text;
  try {
    text = readCapped(fullPath);
  } catch (error) {
    logWarning("repository.readSitemap", `The sitemap file ${fullPath} could not be read, so it is reported as invalid.`, error);
    report.add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not readable.", reportPath));
    return false;
  }
  const trimmed = text.trimStart();
  if (!trimmed.startsWith("<") || !/<\/[a-z]/i.test(trimmed)) {
    report.add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not valid XML.", reportPath));
    return false;
  }

  if (/<sitemapindex[\s>]/i.test(text)) {
    return readSitemapIndex(text, root, locations, report, reportPath, visited);
  }
  if (!/<urlset[\s>]/i.test(text)) {
    report.add(new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", reportPath));
    return false;
  }
  addSitemapUrlLocations(text, locations);
  return true;
}

function readSitemapIndex(text, root, locations, report, reportPath, visited) {
  const childLocations = extractLocations(text, "sitemap");
  for (const location of childLocations) {
    const local = resolveSitemapFile(root, location);
    if (local === null) {
      report.add(new SeoFinding("repository.sitemap.child-missing", SeoSeverity.Info, `A child sitemap is not in the repository: ${location}.`, reportPath));
    } else {
      readSitemap(local, root, locations, report, reportPath, visited);
    }
  }
  return childLocations.length > 0 || locations.size > 0;
}

function addSitemapUrlLocations(text, locations) {
  for (const location of extractLocations(text, "url")) {
    // A relative loc is used as a path.
    const pathValue = URL.canParse(location) ? new URL(location).pathname : location;
    locations.add(normalizePath(pathValue));
  }
}

function extractLocations(text, block) {
  const pattern = new RegExp(`<${block}[\\s>][\\s\\S]*?<loc>([^<]+)</loc>[\\s\\S]*?</${block}>`, "gi");
  const locations = [];
  for (const match of text.matchAll(pattern)) {
    locations.push(decodeXml(match[1].trim()));
  }
  return locations;
}

function resolveSitemapFile(root, location) {
  // A relative loc is used as a path.
  const pathValue = URL.canParse(location) ? new URL(location).pathname : location;
  const relativePath = pathValue.replace(/^\/+/, "");
  for (const staticRoot of STATIC_ROOTS) {
    const candidate = resolve(root, staticRoot, relativePath);
    const inside = relative(root, candidate);
    if (inside.startsWith("..") || isAbsolute(inside)) {
      return null;
    }
    try {
      if (statSync(candidate).isFile()) {
        return candidate;
      }
    } catch (error) {
      logWarning("repository.resolveSitemapFile", `The sitemap file ${candidate} could not be read, so the next static root is tried.`, error);
      // Try the next static root.
    }
  }
  return null;
}

function decodeXml(value) {
  return value
    .replaceAll("&amp;", "&")
    .replaceAll("&lt;", "<")
    .replaceAll("&gt;", ">")
    .replaceAll("&quot;", '"')
    .replaceAll("&apos;", "'");
}

function normalizePath(path) {
  const clean = path.split(/[?#]/, 1)[0].trim();
  if (clean === "") {
    return "/";
  }
  return clean.length > 1 ? clean.replace(/\/+$/, "") : clean;
}

function pageUrl(html, path, baseUrl) {
  let origin = typeof baseUrl === "string" ? baseUrl.trim().replace(/\/+$/, "") : "";
  if (origin === "") {
    const canonical = CANONICAL_ORIGIN_PATTERN.exec(html);
    if (canonical) {
      origin = canonical[1];
    }
  }
  return origin === "" ? path : `${origin}${path}`;
}

function readCapped(path, maxChars = 4000000) {
  let descriptor;
  try {
    const size = statSync(path).size;
    const length = Math.min(size, maxChars * 4);
    const buffer = Buffer.allocUnsafe(length);
    descriptor = openSync(path, "r");
    const read = readSync(descriptor, buffer, 0, length, 0);
    return buffer.toString("utf8", 0, read).slice(0, maxChars);
  } catch (error) {
    logWarning("repository.readCapped", `The file ${path} could not be read, so it is treated as empty.`, error);
    return "";
  } finally {
    if (descriptor !== undefined) {
      closeSync(descriptor);
    }
  }
}

export { REPOSITORY_DEFAULTS };
