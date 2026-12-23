// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import {
  addSoftNotFound,
  checkJsonLd,
  checkLlms,
  checkLlmsJson,
  checkRobots,
  checkSitemap,
  isHtmlResponse,
} from "./agent-files.js";
import { SeoSeverity, SeoFinding, SeoReport } from "./severity.js";
import { isAbsoluteHttpUrl } from "./url.js";
import { checkMeta, checkMetaPages, checkXRibots } from "./meta.js";
import { checkLinkIntegrity, collectPageUrls } from "./link-integrity.js";
import { createGuardedFetch, resolveWithDns, DEFAULT_USER_AGENT } from "./host-guard.js";
import { createGuardedFetcher, planCrawl } from "./crawling.js";

const DEFAULT_MAX_PAGE_BYTES = 400_000;
const DEFAULT_MAX_FILE_BYTES = 4_000_000;
const DEFAULT_MAX_REDIRECTS = 5;
const DEFAULT_MAX_URLS = 50;
const DEFAULT_CONCURRENCY = 4;
const DEFAULT_TIMEOUT_MS = 30_000;

const REDIRECT_STATUSES = new Set([301, 302, 303, 307, 308]);

/** Only these statuses mean a file is absent. Any other non-200 answer says nothing about whether it exists. */
const NOT_FOUND_STATUSES = new Set([404, 410]);

/** One resource the audit fetched, and what came back. */
export class AuditResource {
  constructor(path, statusCode, contentType) {
    this.path = path;
    this.statusCode = statusCode;
    this.contentType = contentType;
  }

  get found() {
    return this.statusCode === 200;
  }
}

/** Conventional paths the audit asks for. */
export const AUDIT_DEFAULT_PATHS = Object.freeze({
  robots: "/robots.txt",
  sitemap: "/sitemap.xml",
  llms: "/llms.txt",
  llmsJson: "/llms.json",
  feeds: Object.freeze(["/openai.json", "/feed.json", "/products.jsonl"]),
});

/** The audit's answer: the scored report, the resources it read, and readable or JSON output. */
export class SeoAuditResult {
  constructor(url, report, resources) {
    this.url = url;
    this.report = report;
    this.resources = resources;
  }

  toText() {
    const lines = [
      `SEO audit ${this.url}: ${this.report.score}/100 (${this.report.passed ? "passed" : "failed"})`,
      ...this.report.findings.map((finding) => finding.toString()),
      "Resources:",
      ...this.resources.map(
        (resource) =>
          `  ${resource.path} -> ${resource.statusCode}${resource.contentType ? ` (${resource.contentType})` : ""}`,
      ),
    ];
    return `${lines.join("\n")}\n`;
  }

  toJson() {
    return JSON.stringify(
      {
        url: this.url,
        passed: this.report.passed,
        score: this.report.score,
        errors: this.report.errorCount,
        warnings: this.report.warningCount,
        info: this.report.infoCount,
        findings: this.report.findings.map((finding) => ({
          code: finding.code,
          severity: finding.severity,
          message: finding.message,
          ...(finding.page ? { page: finding.page } : {}),
        })),
        resources: this.resources.map((resource) => ({
          path: resource.path,
          status: resource.statusCode,
          contentType: resource.contentType ?? null,
          found: resource.found,
        })),
      },
      null,
      2,
    );
  }
}

function originOf(value) {
  const parsed = new URL(value);
  return parsed.origin;
}

function combine(origin, path) {
  return path.startsWith("/") ? `${origin}${path}` : `${origin}/${path}`;
}

/**
 * The guarded fetcher options one run needs, built from the resolved settings. A caller that injects its own fetch
 * owns the User-Agent, so none is added for it; the default transport sends this kit's own name.
 */
function fetchOptions(settings, fetchImpl, injectedFetch) {
  return {
    maxBytes: settings.maxFileBytes,
    maxRedirects: settings.maxRedirects,
    timeoutMs: DEFAULT_TIMEOUT_MS,
    allowPrivateHosts: settings.allowPrivateHosts,
    userAgent: injectedFetch ? "" : DEFAULT_USER_AGENT,
    resolveHost: settings.resolveHost,
    fetchImpl,
  };
}

/**
 * Fetches a child sitemap, returning `{ body, blockedReason, failure }`: the body when it was read, or why it was
 * not, so the link integrity step can report the cause instead of dropping the child's URLs silently.
 */
async function getChildSitemap(fetchPage, url, settings) {
  const answer = await fetchPage(url, null, settings.maxFileBytes);
  if (answer.blocked) {
    return { body: null, blockedReason: answer.error ?? "the target is not public", failure: null };
  }
  if (answer.error) {
    return { body: null, blockedReason: null, failure: answer.error };
  }
  if (answer.statusCode !== 200) {
    return { body: null, blockedReason: null, failure: `it answered ${answer.statusCode}` };
  }
  if (answer.truncated) {
    return { body: null, blockedReason: null, failure: `it is larger than the ${settings.maxFileBytes} byte read cap` };
  }
  return { body: answer.body, blockedReason: null, failure: null };
}

async function getAgentFile(fetchPage, origin, path, resources, settings) {
  const answer = await fetchPage(combine(origin, path), null, settings.maxFileBytes);
  resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
  return answer;
}

function blockedFinding(url, reason) {
  return new SeoFinding(
    "audit.fetch.blocked",
    SeoSeverity.Error,
    `The audit refused to fetch ${url} because it is not a public http or https address.${reason ? ` ${reason}` : ""}`,
    url,
  );
}

function failedFinding(path, error) {
  return new SeoFinding("audit.fetch.failed", SeoSeverity.Error, `The audit could not fetch ${path}: ${error}`, path);
}

/**
 * A file that answered with a status other than 200, 404 or 410: it may exist and only be refused, rate limited or
 * broken, so the audit must not claim it is missing. The finding takes the missing code with "unavailable" in place of
 * "missing" and names the status, for example "audit.robots.unavailable".
 */
function unavailableFinding(missingCode, severity, path, statusCode) {
  const file = path.slice(path.lastIndexOf("/") + 1) || path;
  return new SeoFinding(
    missingCode.replace(/\.missing$/, ".unavailable"),
    severity,
    `${file} could not be read (HTTP ${statusCode}), so the audit cannot tell whether it is missing.`,
    path,
  );
}

async function checkAgentFile(
  fetchPage,
  origin,
  path,
  resources,
  report,
  settings,
  kind,
  missingCode,
  missingSeverity,
  missingMessage,
  check,
) {
  const answer = await getAgentFile(fetchPage, origin, path, resources, settings);
  if (answer.blocked) {
    report.add(
      answer.resolutionFailed ? failedFinding(path, answer.error) : blockedFinding(answer.blocked, answer.error),
    );
    return null;
  }
  if (answer.error) {
    report.add(failedFinding(path, answer.error));
    return null;
  }
  if (answer.statusCode !== 200) {
    if (NOT_FOUND_STATUSES.has(answer.statusCode)) {
      report.add(new SeoFinding(missingCode, missingSeverity, missingMessage, path));
    } else {
      report.add(unavailableFinding(missingCode, missingSeverity, path, answer.statusCode));
    }
    return null;
  }
  if (isHtmlResponse(answer.contentType, answer.body)) {
    addSoftNotFound(report, kind, path);
    return null;
  }
  check(answer.body, path, report);
  return answer.body;
}

/**
 * Checks the site-wide files once for a URL audit or a multi-page audit: robots, sitemap, link integrity, llms files,
 * product feeds and Markdown negotiation. Returns the sitemap body when it was read, so the page crawl reads the
 * sitemap once.
 */
async function checkSite(
  fetchPage,
  getOnceFn,
  origin,
  pageUrl,
  resources,
  report,
  settings,
  fetcher,
  paths,
  pageStatusCode,
  checkMarkdown,
  checkLinks,
) {
  await checkAgentFile(
    fetchPage, origin, paths.robots, resources, report, settings, "robots",
    "audit.robots.missing", SeoSeverity.Warning, "robots.txt is missing, so crawlers get no policy.", checkRobots,
  );
  const sitemapXml = await checkAgentFile(
    fetchPage, origin, paths.sitemap, resources, report, settings, "sitemap",
    "audit.sitemap.missing", SeoSeverity.Warning, "No XML sitemap at the conventional path.", checkSitemap,
  );
  if (checkLinks && sitemapXml !== null && settings.checkLinks && settings.maxUrls > 0) {
    await checkLinkIntegrity(
      getOnceFn,
      origin,
      sitemapXml,
      {
        ...settings,
        fetchSitemap: (child) => getChildSitemap(fetchPage, child, settings),
        isBlocked: (target) => fetcher.isBlocked(target),
      },
      report,
    );
  }
  await checkAgentFile(
    fetchPage, origin, paths.llms, resources, report, settings, "llms",
    "audit.llms.missing", SeoSeverity.Info, "No llms.txt, so agents get no curated index.", checkLlms,
  );
  await checkAgentFile(
    fetchPage, origin, paths.llmsJson, resources, report, settings, "llmsJson",
    "audit.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", checkLlmsJson,
  );

  let feedFound = false;
  for (const path of paths.feeds) {
    const answer = await fetchPage(combine(origin, path), null, settings.maxFileBytes);
    resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
    if (answer.blocked) {
      report.add(
        answer.resolutionFailed ? failedFinding(path, answer.error) : blockedFinding(answer.blocked, answer.error),
      );
      continue;
    }
    if (answer.error) {
      report.add(failedFinding(path, answer.error));
      continue;
    }
    if (answer.statusCode === 200) {
      feedFound = true;
      break;
    }
  }
  if (!feedFound) {
    report.add(new SeoFinding("feed.missing", SeoSeverity.Info, "No agent product feed at the conventional paths.", null));
  }

  if (checkMarkdown && pageStatusCode === 200) {
    const markdown = await fetchPage(pageUrl, "text/markdown", settings.maxPageBytes);
    const served = (markdown.contentType || "").toLowerCase().includes("text/markdown");
    if (markdown.blocked) {
      report.add(
        markdown.resolutionFailed ? failedFinding(pageUrl, markdown.error) : blockedFinding(markdown.blocked, markdown.error),
      );
    } else if (markdown.error) {
      report.add(failedFinding(pageUrl, markdown.error));
    } else if (!served) {
      report.add(
        new SeoFinding(
          "markdown.negotiation.missing",
          SeoSeverity.Info,
          "Accept: text/markdown is not served a Markdown representation.",
          pageUrl,
        ),
      );
    } else if (!markdown.vary || !/accept/i.test(markdown.vary)) {
      report.add(
        new SeoFinding(
          "markdown.vary.missing",
          SeoSeverity.Warning,
          "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.",
          pageUrl,
        ),
      );
    }
  }

  return sitemapXml;
}

/**
 * Fetches a page and the agent facing files beside it, runs every checker that applies and returns one scored report.
 *
 * Every target is checked before it is requested: literal loopback, private, link-local and multicast addresses are
 * refused, host names are resolved and refused when any answer is private, and each redirect is checked the same way.
 * Bodies are read only up to the byte limits, so an oversized answer is never buffered whole. A page whose host cannot
 * be resolved ends the audit with one `audit.page.unreachable` finding, because every path on that host fails alike.
 *
 * @param {string} url Absolute http or https URL of the page to audit.
 * @param {{
 *   fetch?: typeof fetch,
 *   paths?: Partial<typeof AUDIT_DEFAULT_PATHS>,
 *   checkMarkdown?: boolean,
 *   resolveHost?: (host: string) => Promise<string[]|null>,
 *   allowPrivateHosts?: boolean,
 *   maxPageBytes?: number,
 *   maxFileBytes?: number,
 *   maxRedirects?: number,
 *   maxUrls?: number,
 *   concurrency?: number,
 *   checkLinks?: boolean,
 * }} [options]
 * @returns {Promise<SeoAuditResult>}
 */
export async function auditSite(url, options = {}) {
  if (!isAbsoluteHttpUrl(url)) {
    throw new TypeError("auditSite() needs an absolute http or https URL.");
  }
  if (options.resolveHost !== undefined && typeof options.resolveHost !== "function") {
    throw new TypeError("auditSite() resolveHost must be a function.");
  }
  const maxUrls = options.maxUrls === undefined ? DEFAULT_MAX_URLS : options.maxUrls;
  if (!Number.isInteger(maxUrls) || maxUrls < 0) {
    throw new RangeError("auditSite() maxUrls must be a whole number that is 0 or more.");
  }
  const concurrency = options.concurrency === undefined ? DEFAULT_CONCURRENCY : options.concurrency;
  if (!Number.isInteger(concurrency) || concurrency < 1 || concurrency > 16) {
    throw new RangeError("auditSite() concurrency must be a whole number from 1 to 16.");
  }
  const paths = { ...AUDIT_DEFAULT_PATHS, ...(options.paths || {}) };
  const settings = {
    resolveHost: options.resolveHost ?? resolveWithDns,
    allowPrivateHosts: options.allowPrivateHosts === true,
    maxPageBytes: options.maxPageBytes ?? DEFAULT_MAX_PAGE_BYTES,
    maxFileBytes: options.maxFileBytes ?? DEFAULT_MAX_FILE_BYTES,
    maxRedirects: Number.isFinite(options.maxRedirects)
      ? Math.max(0, options.maxRedirects)
      : DEFAULT_MAX_REDIRECTS,
    maxUrls,
    concurrency,
    checkLinks: options.checkLinks !== false,
  };
  const fetchImpl = options.fetch ?? (await createGuardedFetch(settings.resolveHost, settings.allowPrivateHosts));
  if (typeof fetchImpl !== "function") {
    throw new TypeError("auditSite() needs a fetch function.");
  }
  const fetcher = createGuardedFetcher(fetchOptions(settings, fetchImpl, options.fetch !== undefined));
  const report = new SeoReport();
  const resources = [];

  const page = await fetcher.get(url, null, settings.maxPageBytes);
  resources.push(new AuditResource(url, page.statusCode, page.contentType));
  if (page.blocked && page.resolutionFailed) {
    report.add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, page.error, url));
    return new SeoAuditResult(url, report, resources);
  }
  if (page.blocked) {
    report.add(blockedFinding(page.blocked, page.error));
  } else if (page.statusCode !== 200) {
    const detail = page.error ? `The audited page could not be fetched: ${page.error}` : `The audited page answered ${page.statusCode}.`;
    report.add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, detail, url));
  } else {
    report.addRange(checkMeta(page.body, url));
    if (page.xRobotsTag) {
      checkXRibots([page.xRobotsTag], url, report);
    }
    checkJsonLd(page.body, url, report);
  }

  const fetchPage = (target, accept, maxBytes) => fetcher.get(target, accept, maxBytes);
  await checkSite(
    fetchPage,
    (target) => fetcher.getOnce(target, null, settings.maxPageBytes),
    originOf(url),
    url,
    resources,
    report,
    settings,
    fetcher,
    paths,
    page.statusCode,
    options.checkMarkdown !== false,
    true,
  );

  return new SeoAuditResult(url, report, resources);
}

/** One audited page: what was requested, where the request ended, and the findings for that page. */
export class PageAuditEntry {
  constructor(url, finalUrl, statusCode, redirectCount, score, findings) {
    this.url = url;
    this.finalUrl = finalUrl;
    this.statusCode = statusCode;
    this.redirectCount = redirectCount;
    this.score = score;
    this.findings = findings;
  }
}

const CROSS_PAGE_CODES = new Set([
  "meta.title.duplicate",
  "meta.description.duplicate",
  "meta.hreflang.not-reciprocal",
]);

function findingsJson(findings) {
  return findings.map((finding) => ({
    code: finding.code,
    severity: finding.severity,
    message: finding.message,
    page: finding.page ?? null,
  }));
}

function countSeverities(findings) {
  const counts = { error: 0, warning: 0, info: 0 };
  for (const finding of findings) {
    if (finding.severity === SeoSeverity.Error) {
      counts.error += 1;
    } else if (finding.severity === SeoSeverity.Warning) {
      counts.warning += 1;
    } else if (finding.severity === SeoSeverity.Info) {
      counts.info += 1;
    }
  }
  return counts;
}

function formatPageLines(page) {
  const counts = countSeverities(page.findings);
  const status = page.statusCode === null ? "-" : page.statusCode;
  return [
    `  ${page.score} ${status} ${page.url} ${counts.error}/${counts.warning}/${counts.info}`,
    ...page.findings.map((finding) => `    ${finding.toString()}`),
  ];
}

function formatSummaryLines(summary) {
  const lines = [
    "Summary:",
    `  Pages audited: ${summary.pagesAudited} (skipped by cap: ${summary.pagesSkippedByCap}, failed: ${summary.pagesFailed})`,
    `  Findings: ${summary.errors} errors, ${summary.warnings} warnings, ${summary.info} info`,
    `  Page score average: ${summary.pageScoreAverage === null ? "none" : summary.pageScoreAverage.toFixed(1)}, minimum: ${summary.pageScoreMin === null ? "none" : summary.pageScoreMin}`,
    "  Worst pages:",
    ...summary.worstPages.map((page) => `    ${page.score} ${page.url}`),
    "  Top findings:",
    ...summary.topFindingCodes.map((entry) => `    ${entry.count} ${entry.code}`),
    "  Cross-page findings:",
    ...summary.crossPageFindings.map((finding) => `    ${finding.toString()}`),
  ];
  return lines;
}

/** The multi-page answer: the site-wide report, one entry per page, and the run summary. */
export class SitePageAuditResult {
  constructor(url, report, pages, summary) {
    this.url = url;
    this.report = report;
    this.pages = pages;
    this.summary = summary;
  }

  get score() {
    return this.report.score;
  }

  get findings() {
    return this.report.findings;
  }

  toText() {
    const lines = [
      `SEO audit ${this.url}: ${this.report.score}/100 (${this.report.passed ? "passed" : "failed"})`,
      ...this.report.findings.map((finding) => finding.toString()),
      "Pages:",
      ...this.pages.flatMap(formatPageLines),
      ...formatSummaryLines(this.summary),
    ];
    return `${lines.join("\n")}\n`;
  }

  toJson() {
    const summary = this.summary;
    return JSON.stringify(
      {
        url: this.url,
        score: this.report.score,
        findings: findingsJson(this.report.findings),
        pages: this.pages.map((page) => ({
          url: page.url,
          finalUrl: page.finalUrl,
          statusCode: page.statusCode,
          redirectCount: page.redirectCount,
          score: page.score,
          findings: findingsJson(page.findings),
        })),
        summary: {
          pagesAudited: summary.pagesAudited,
          pagesSkippedByCap: summary.pagesSkippedByCap,
          pagesFailed: summary.pagesFailed,
          findingsBySeverity: {
            error: summary.errors,
            warning: summary.warnings,
            info: summary.info,
          },
          topFindingCodes: summary.topFindingCodes.map((entry) => ({ code: entry.code, count: entry.count })),
          worstPages: summary.worstPages.map((page) => ({ url: page.url, score: page.score })),
          pageScoreAverage: summary.pageScoreAverage,
          pageScoreMin: summary.pageScoreMin,
          crossPageFindings: findingsJson(summary.crossPageFindings),
        },
      },
      null,
      2,
    );
  }
}

function summarizePageFindings(pages) {
  let failed = 0;
  let errors = 0;
  let warnings = 0;
  let info = 0;
  const codes = new Map();
  for (const page of pages) {
    if (page.statusCode !== 200) {
      failed += 1;
    }
    const counts = countSeverities(page.findings);
    errors += counts.error;
    warnings += counts.warning;
    info += counts.info;
    for (const finding of page.findings) {
      codes.set(finding.code, (codes.get(finding.code) ?? 0) + 1);
    }
  }
  return { failed, errors, warnings, info, codes };
}

function compareCodeCounts(left, right) {
  if (right.count !== left.count) {
    return right.count - left.count;
  }
  return left.code < right.code ? -1 : left.code > right.code ? 1 : 0;
}

function comparePageScores(left, right) {
  if (left.score !== right.score) {
    return left.score - right.score;
  }
  return left.url < right.url ? -1 : left.url > right.url ? 1 : 0;
}

function topFindingCodes(codes) {
  return [...codes.entries()]
    .map(([code, count]) => ({ code, count }))
    .sort(compareCodeCounts)
    .slice(0, 10);
}

function worstPages(pages) {
  return pages
    .map((page) => ({ url: page.url, score: page.score }))
    .sort(comparePageScores)
    .slice(0, 5);
}

function pageScoreStats(pages) {
  if (pages.length === 0) {
    return { pageScoreAverage: null, pageScoreMin: null };
  }
  let total = 0;
  let low = pages[0].score;
  for (const page of pages) {
    total += page.score;
    if (page.score < low) {
      low = page.score;
    }
  }
  return {
    pageScoreAverage: Math.round((total / pages.length) * 10) / 10,
    pageScoreMin: low,
  };
}

function metaPagesFrom(pages, bodies) {
  const metaPages = [];
  for (let index = 0; index < pages.length; index += 1) {
    if (typeof bodies[index] === "string") {
      metaPages.push({ url: pages[index].url, html: bodies[index] });
    }
  }
  return metaPages;
}

function keepCrossFinding(finding, seen) {
  if (!CROSS_PAGE_CODES.has(finding.code)) {
    return false;
  }
  const key = `${finding.code}\n${finding.message}`;
  if (seen.has(key)) {
    return false;
  }
  seen.add(key);
  return true;
}

function crossPageFindings(pages, bodies) {
  const crossReport = checkMetaPages(metaPagesFrom(pages, bodies));
  const seen = new Set();
  return crossReport.findings.filter((finding) => keepCrossFinding(finding, seen));
}

function buildPageSummary(pages, bodies, skipped) {
  const totals = summarizePageFindings(pages);
  const scores = pageScoreStats(pages);
  return {
    pagesAudited: pages.length,
    pagesSkippedByCap: skipped,
    pagesFailed: totals.failed,
    errors: totals.errors,
    warnings: totals.warnings,
    info: totals.info,
    topFindingCodes: topFindingCodes(totals.codes),
    worstPages: worstPages(pages),
    pageScoreAverage: scores.pageScoreAverage,
    pageScoreMin: scores.pageScoreMin,
    crossPageFindings: crossPageFindings(pages, bodies),
  };
}

/**
 * Audits a site's pages from its sitemap or an explicit list, with the per-page meta, head and canonical checks, a page
 * cap and a summary. The site-wide files are checked once, exactly as auditSite().
 *
 * @param {string} siteUrl Absolute http or https site URL.
 * @param {{
 *   pages: {source: "sitemap"|"list", urls?: string[], maxPages?: number, concurrency?: number},
 *   fetch?: typeof fetch,
 *   paths?: Partial<typeof AUDIT_DEFAULT_PATHS>,
 *   checkMarkdown?: boolean,
 *   resolveHost?: (host: string) => Promise<string[]|null>,
 *   allowPrivateHosts?: boolean,
 *   maxPageBytes?: number,
 *   maxFileBytes?: number,
 *   maxRedirects?: number,
 *   maxUrls?: number,
 *   concurrency?: number,
 *   checkLinks?: boolean,
 * }} [options]
 * @returns {Promise<SitePageAuditResult>}
 */
function requireRange(value, min, max, message) {
  if (!Number.isInteger(value) || value < min || value > max) {
    throw new RangeError(message);
  }
}

function validatePageList(pages) {
  if (!Array.isArray(pages.urls) || pages.urls.length === 0) {
    throw new TypeError("auditPages() list mode needs pages.urls with at least one URL.");
  }
  for (const value of pages.urls) {
    if (typeof value !== "string" || !isAbsoluteHttpUrl(value)) {
      throw new TypeError(`auditPages() page URLs must be absolute http or https URLs: ${value}`);
    }
  }
  return [...new Set(pages.urls)];
}

function validatePagesSource(siteUrl, options) {
  if (!isAbsoluteHttpUrl(siteUrl)) {
    throw new TypeError("auditPages() needs an absolute http or https URL.");
  }
  const pages = options.pages;
  if (!pages || typeof pages !== "object") {
    throw new TypeError("auditPages() needs options.pages.");
  }
  if (pages.source !== "sitemap" && pages.source !== "list") {
    throw new TypeError("auditPages() pages.source must be \"sitemap\" or \"list\".");
  }
  return pages;
}

function validatePageLimits(pages) {
  const maxPages = pages.maxPages === undefined ? 25 : pages.maxPages;
  requireRange(maxPages, 1, 500, "auditPages() pages.maxPages must be a whole number from 1 to 500.");
  const pageConcurrency = pages.concurrency === undefined ? 4 : pages.concurrency;
  requireRange(pageConcurrency, 1, 16, "auditPages() pages.concurrency must be a whole number from 1 to 16.");
  return { maxPages, pageConcurrency };
}

function validateRunLimits(options) {
  const concurrency = options.concurrency === undefined ? DEFAULT_CONCURRENCY : options.concurrency;
  requireRange(concurrency, 1, 16, "auditPages() concurrency must be a whole number from 1 to 16.");
  const maxUrls = options.maxUrls === undefined ? DEFAULT_MAX_URLS : options.maxUrls;
  if (!Number.isInteger(maxUrls) || maxUrls < 0) {
    throw new RangeError("auditPages() maxUrls must be a whole number that is 0 or more.");
  }
  return { concurrency, maxUrls };
}

function validatePagesArguments(siteUrl, options) {
  const pages = validatePagesSource(siteUrl, options);
  const pageLimits = validatePageLimits(pages);
  const listed = pages.source === "list" ? validatePageList(pages) : [];
  const runLimits = validateRunLimits(options);
  return {
    pages,
    maxPages: pageLimits.maxPages,
    pageConcurrency: pageLimits.pageConcurrency,
    listed,
    concurrency: runLimits.concurrency,
    maxUrls: runLimits.maxUrls,
  };
}

async function collectPageCandidates(pages, listed, sitemapXml, origin, settings, getSitemap, report) {
  if (pages.source === "list") {
    return listed;
  }
  if (sitemapXml === null) {
    return [];
  }
  return await collectPageUrls(
    origin,
    sitemapXml,
    { ...settings, fetchSitemap: getSitemap },
    report,
  );
}

function reportForeignHostPages(report, pages, plan) {
  if (pages.source !== "list") {
    return;
  }
  for (const url of plan.foreignHostUrls) {
    report.add(
      new SeoFinding(
        "audit.page.foreign-host",
        SeoSeverity.Warning,
        `The page URL ${url} is on another host, so the audit did not fetch it.`,
        url,
      ),
    );
  }
}

function reportCappedPages(report, plan, maxPages) {
  const skipped = plan.skippedByCap;
  if (skipped === 0) {
    return;
  }
  const take = plan.urls.length;
  report.add(
    new SeoFinding(
      "audit.pages.capped",
      SeoSeverity.Info,
      `Audited ${take} of ${take + skipped} page URLs; ${skipped} were skipped because MaxPages is ${maxPages}.`,
    ),
  );
}

async function checkPlannedPageLinks(plan, settings, sitemapXml, report, context) {
  const { getOnceCached, origin, getSitemap, fetcher } = context;
  if (!(plan.urls.length > 0 && settings.checkLinks && settings.maxUrls > 0)) {
    return;
  }
  await checkLinkIntegrity(
    getOnceCached,
    origin,
    sitemapXml,
    {
      ...settings,
      urls: plan.urls,
      fetchSitemap: getSitemap,
      isBlocked: (target) => fetcher.isBlocked(target),
    },
    report,
  );
}

function recordPageFetchFailure(answer, url, pageReport) {
  if (answer.blocked) {
    pageReport.add(
      answer.resolutionFailed ? failedFinding(url, answer.error) : blockedFinding(answer.blocked, answer.error),
    );
    return null;
  }
  if (answer.error) {
    pageReport.add(
      new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page could not be fetched: ${answer.error}`, url),
    );
    return null;
  }
  if (answer.statusCode !== 200) {
    pageReport.add(
      new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page answered ${answer.statusCode}.`, url),
    );
  }
  return answer.statusCode;
}

async function auditOnePage(url, index, entries, bodies, settings, fetchPage) {
  const answer = await fetchPage(url, null, settings.maxPageBytes);
  const pageReport = new SeoReport();
  const finalUrl = answer.finalUrl;
  if (finalUrl === null) {
    throw new TypeError(`The page ${url} was fetched without a final URL.`);
  }
  const statusCode = recordPageFetchFailure(answer, url, pageReport);
  if (answer.redirectCount > 0 && finalUrl !== url) {
    pageReport.add(
      new SeoFinding("audit.page.redirected", SeoSeverity.Info, `The page redirected to ${finalUrl}.`, url),
    );
  }
  if (statusCode === 200) {
    pageReport.addRange(checkMeta(answer.body, url));
    if (answer.xRobotsTag) {
      checkXRibots([answer.xRobotsTag], url, pageReport);
    }
    checkJsonLd(answer.body, url, pageReport);
    bodies[index] = answer.body;
  }
  entries[index] = new PageAuditEntry(
    url,
    finalUrl,
    statusCode,
    answer.redirectCount,
    pageReport.score,
    pageReport.findings,
  );
}

async function auditPageList(plan, take, pageConcurrency, settings, fetchPage) {
  const entries = new Array(take);
  const bodies = new Array(take);
  let next = 0;
  const worker = async () => {
    for (;;) {
      const index = next;
      next += 1;
      if (index >= take) {
        return;
      }
      await auditOnePage(plan.urls[index], index, entries, bodies, settings, fetchPage);
    }
  };
  await Promise.all(Array.from({ length: Math.min(pageConcurrency, take) }, () => worker()));
  return { entries, bodies };
}

export async function auditPages(siteUrl, options = {}) {
  const { pages, maxPages, pageConcurrency, listed, concurrency, maxUrls } = validatePagesArguments(
    siteUrl,
    options,
  );
  const paths = { ...AUDIT_DEFAULT_PATHS, ...(options.paths || {}) };
  const settings = {
    resolveHost: options.resolveHost ?? resolveWithDns,
    allowPrivateHosts: options.allowPrivateHosts === true,
    maxPageBytes: options.maxPageBytes ?? DEFAULT_MAX_PAGE_BYTES,
    maxFileBytes: options.maxFileBytes ?? DEFAULT_MAX_FILE_BYTES,
    maxRedirects: Number.isFinite(options.maxRedirects)
      ? Math.max(0, options.maxRedirects)
      : DEFAULT_MAX_REDIRECTS,
    maxUrls,
    concurrency,
    checkLinks: options.checkLinks !== false,
  };
  const fetchImpl = options.fetch ?? (await createGuardedFetch(settings.resolveHost, settings.allowPrivateHosts));
  if (typeof fetchImpl !== "function") {
    throw new TypeError("auditPages() needs a fetch function.");
  }

  const report = new SeoReport();
  const resources = [];
  const origin = originOf(siteUrl);
  const fetcher = createGuardedFetcher(fetchOptions(settings, fetchImpl, options.fetch !== undefined));
  const fetchPage = (target, accept, maxBytes) => fetcher.getFollowing(target, accept, maxBytes);
  const getOnceCached = (target) => fetcher.getOnce(target, null, settings.maxPageBytes);
  const getSitemap = (child) => getChildSitemap(fetchPage, child, settings);

  const sitemapXml = await checkSite(
    fetchPage,
    getOnceCached,
    origin,
    siteUrl,
    resources,
    report,
    settings,
    fetcher,
    paths,
    200,
    options.checkMarkdown !== false,
    false,
  );

  const collected = await collectPageCandidates(pages, listed, sitemapXml, origin, settings, getSitemap, report);
  const plan = planCrawl(siteUrl, collected, maxPages);
  reportForeignHostPages(report, pages, plan);
  reportCappedPages(report, plan, maxPages);
  await checkPlannedPageLinks(plan, settings, sitemapXml, report, {
    getOnceCached,
    origin,
    getSitemap,
    fetcher,
  });

  const { entries, bodies } = await auditPageList(
    plan,
    plan.urls.length,
    pageConcurrency,
    settings,
    fetchPage,
  );
  const summary = buildPageSummary(entries, bodies, plan.skippedByCap);
  return new SitePageAuditResult(siteUrl, report, entries, summary);
}
