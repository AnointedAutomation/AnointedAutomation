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
import { SeoSeverity, SeoFinding, SeoReport, findingJson, reportJson } from "./severity.js";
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
        ...reportJson(this.report),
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

async function getAgentFile(ctx, path) {
  const answer = await ctx.fetchPage(combine(ctx.origin, path), null, ctx.settings.maxFileBytes);
  ctx.resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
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

function addFetchFailure(report, path, answer) {
  if (answer.blocked) {
    report.add(answer.resolutionFailed ? failedFinding(path, answer.error) : blockedFinding(answer.blocked, answer.error));
    return true;
  }
  if (answer.error) {
    report.add(failedFinding(path, answer.error));
    return true;
  }
  return false;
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

async function checkAgentFile(ctx, spec) {
  const answer = await getAgentFile(ctx, spec.path);
  if (addFetchFailure(ctx.report, spec.path, answer)) {
    return null;
  }
  if (answer.statusCode !== 200) {
    if (NOT_FOUND_STATUSES.has(answer.statusCode)) {
      ctx.report.add(new SeoFinding(spec.missingCode, spec.missingSeverity, spec.missingMessage, spec.path));
    } else {
      ctx.report.add(unavailableFinding(spec.missingCode, spec.missingSeverity, spec.path, answer.statusCode));
    }
    return null;
  }
  if (isHtmlResponse(answer.contentType, answer.body)) {
    addSoftNotFound(ctx.report, spec.kind, spec.path);
    return null;
  }
  spec.check(answer.body, spec.path, ctx.report);
  return answer.body;
}

async function checkFeeds(ctx) {
  let feedFound = false;
  for (const path of ctx.paths.feeds) {
    const answer = await ctx.fetchPage(combine(ctx.origin, path), null, ctx.settings.maxFileBytes);
    ctx.resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
    if (addFetchFailure(ctx.report, path, answer)) {
      continue;
    }
    if (answer.statusCode === 200) {
      feedFound = true;
      break;
    }
  }
  if (!feedFound) {
    ctx.report.add(new SeoFinding("feed.missing", SeoSeverity.Info, "No agent product feed at the conventional paths.", null));
  }
}

async function checkMarkdownNegotiation(ctx, pageUrl, pageStatusCode, enabled) {
  if (!enabled || pageStatusCode !== 200) {
    return;
  }
  const markdown = await ctx.fetchPage(pageUrl, "text/markdown", ctx.settings.maxPageBytes);
  if (addFetchFailure(ctx.report, pageUrl, markdown)) {
    return;
  }
  const served = (markdown.contentType || "").toLowerCase().includes("text/markdown");
  if (!served) {
    ctx.report.add(new SeoFinding("markdown.negotiation.missing", SeoSeverity.Info, "Accept: text/markdown is not served a Markdown representation.", pageUrl));
    return;
  }
  if (!markdown.vary || !/accept/i.test(markdown.vary)) {
    ctx.report.add(new SeoFinding("markdown.vary.missing", SeoSeverity.Warning, "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.", pageUrl));
  }
}

async function checkSitemapLinks(ctx, sitemapXml, options) {
  if (!options.checkLinks || sitemapXml === null || !ctx.settings.checkLinks || ctx.settings.maxUrls <= 0) {
    return;
  }
  await checkLinkIntegrity(
    options.getOnceFn,
    ctx.origin,
    sitemapXml,
    {
      ...ctx.settings,
      fetchSitemap: (child) => getChildSitemap(ctx.fetchPage, child, ctx.settings),
      isBlocked: (target) => ctx.fetcher.isBlocked(target),
    },
    ctx.report,
  );
}

async function checkSite(ctx, options) {
  await checkAgentFile(ctx, {
    path: ctx.paths.robots, kind: "robots", missingCode: "audit.robots.missing", missingSeverity: SeoSeverity.Warning,
    missingMessage: "robots.txt is missing, so crawlers get no policy.", check: checkRobots,
  });
  const sitemapXml = await checkAgentFile(ctx, {
    path: ctx.paths.sitemap, kind: "sitemap", missingCode: "audit.sitemap.missing", missingSeverity: SeoSeverity.Warning,
    missingMessage: "No XML sitemap at the conventional path.", check: checkSitemap,
  });
  await checkSitemapLinks(ctx, sitemapXml, options);
  await checkAgentFile(ctx, {
    path: ctx.paths.llms, kind: "llms", missingCode: "audit.llms.missing", missingSeverity: SeoSeverity.Info,
    missingMessage: "No llms.txt, so agents get no curated index.", check: checkLlms,
  });
  await checkAgentFile(ctx, {
    path: ctx.paths.llmsJson, kind: "llmsJson", missingCode: "audit.llms-json.missing", missingSeverity: SeoSeverity.Info,
    missingMessage: "No llms.json beside llms.txt.", check: checkLlmsJson,
  });
  await checkFeeds(ctx);
  await checkMarkdownNegotiation(ctx, options.pageUrl, options.pageStatusCode, options.checkMarkdown);
  return sitemapXml;
}

function checkMaxUrls(name, options) {
  const maxUrls = options.maxUrls === undefined ? DEFAULT_MAX_URLS : options.maxUrls;
  if (!Number.isInteger(maxUrls) || maxUrls < 0) {
    throw new RangeError(`${name}() maxUrls must be a whole number that is 0 or more.`);
  }
  return maxUrls;
}

function checkConcurrency(name, options) {
  const concurrency = options.concurrency === undefined ? DEFAULT_CONCURRENCY : options.concurrency;
  if (!Number.isInteger(concurrency) || concurrency < 1 || concurrency > 16) {
    throw new RangeError(`${name}() concurrency must be a whole number from 1 to 16.`);
  }
  return concurrency;
}

function validateSiteOptions(name, options, concurrencyFirst) {
  if (options.resolveHost !== undefined && typeof options.resolveHost !== "function") {
    throw new TypeError(`${name}() resolveHost must be a function.`);
  }
  if (concurrencyFirst) {
    return { concurrency: checkConcurrency(name, options), maxUrls: checkMaxUrls(name, options) };
  }
  return { maxUrls: checkMaxUrls(name, options), concurrency: checkConcurrency(name, options) };
}

function buildSettings(options, limits) {
  return {
    resolveHost: options.resolveHost ?? resolveWithDns,
    allowPrivateHosts: options.allowPrivateHosts === true,
    maxPageBytes: options.maxPageBytes ?? DEFAULT_MAX_PAGE_BYTES,
    maxFileBytes: options.maxFileBytes ?? DEFAULT_MAX_FILE_BYTES,
    maxRedirects: Number.isFinite(options.maxRedirects) ? Math.max(0, options.maxRedirects) : DEFAULT_MAX_REDIRECTS,
    maxUrls: limits.maxUrls,
    concurrency: limits.concurrency,
    checkLinks: options.checkLinks !== false,
  };
}

async function createContext(siteUrl, options, name, following, concurrencyFirst) {
  if (!isAbsoluteHttpUrl(siteUrl)) {
    throw new TypeError(`${name}() needs an absolute http or https URL.`);
  }
  const limits = validateSiteOptions(name, options, concurrencyFirst);
  const settings = buildSettings(options, limits);
  const paths = { ...AUDIT_DEFAULT_PATHS, ...(options.paths || {}) };
  const fetchImpl = options.fetch ?? (await createGuardedFetch(settings.resolveHost, settings.allowPrivateHosts));
  if (typeof fetchImpl !== "function") {
    throw new TypeError(`${name}() needs a fetch function.`);
  }
  const fetcher = createGuardedFetcher(fetchOptions(settings, fetchImpl, options.fetch !== undefined));
  const report = new SeoReport();
  const resources = [];
  const fetchPage = following
    ? (target, accept, maxBytes) => fetcher.getFollowing(target, accept, maxBytes)
    : (target, accept, maxBytes) => fetcher.get(target, accept, maxBytes);
  return {
    siteUrl,
    origin: originOf(siteUrl),
    settings,
    paths,
    fetcher,
    report,
    resources,
    fetchPage,
    getOnce: (target) => fetcher.getOnce(target, null, settings.maxPageBytes),
  };
}

function checkPageAnswer(report, page, url) {
  if (page.blocked && page.resolutionFailed) {
    report.add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, page.error, url));
    return;
  }
  if (page.blocked) {
    report.add(blockedFinding(page.blocked, page.error));
    return;
  }
  if (page.statusCode !== 200) {
    const detail = page.error ? `The audited page could not be fetched: ${page.error}` : `The audited page answered ${page.statusCode}.`;
    report.add(new SeoFinding("audit.page.unreachable", SeoSeverity.Error, detail, url));
    return;
  }
  report.addRange(checkMeta(page.body, url));
  if (page.xRobotsTag) {
    checkXRibots([page.xRobotsTag], url, report);
  }
  checkJsonLd(page.body, url, report);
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
  const ctx = await createContext(url, options, "auditSite", false);
  const page = await ctx.fetcher.get(url, null, ctx.settings.maxPageBytes);
  ctx.resources.push(new AuditResource(url, page.statusCode, page.contentType));
  checkPageAnswer(ctx.report, page, url);
  if (page.blocked && page.resolutionFailed) {
    return new SeoAuditResult(url, ctx.report, ctx.resources);
  }
  await checkSite(ctx, { pageUrl: url, pageStatusCode: page.statusCode, checkMarkdown: options.checkMarkdown !== false, checkLinks: true, getOnceFn: ctx.getOnce });
  return new SeoAuditResult(url, ctx.report, ctx.resources);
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

function findingsJson(findings, includePageAlways = true) {
  return findings.map((finding) => findingJson(finding, includePageAlways));
}

function pageJson(page) {
  return {
    url: page.url,
    finalUrl: page.finalUrl,
    statusCode: page.statusCode,
    redirectCount: page.redirectCount,
    score: page.score,
    findings: findingsJson(page.findings),
  };
}

function pageSummaryJson(summary) {
  return {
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
  };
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
    const summary = this.summary;
    const lines = [
      `SEO audit ${this.url}: ${this.report.score}/100 (${this.report.passed ? "passed" : "failed"})`,
      ...this.report.findings.map((finding) => finding.toString()),
      "Pages:",
    ];
    for (const page of this.pages) {
      const counts = countSeverities(page.findings);
      const status = page.statusCode === null ? "-" : page.statusCode;
      lines.push(`  ${page.score} ${status} ${page.url} ${counts.error}/${counts.warning}/${counts.info}`);
      for (const finding of page.findings) {
        lines.push(`    ${finding.toString()}`);
      }
    }
    lines.push("Summary:");
    lines.push(`  Pages audited: ${summary.pagesAudited} (skipped by cap: ${summary.pagesSkippedByCap}, failed: ${summary.pagesFailed})`);
    lines.push(`  Findings: ${summary.errors} errors, ${summary.warnings} warnings, ${summary.info} info`);
    lines.push(`  Page score average: ${summary.pageScoreAverage === null ? "none" : summary.pageScoreAverage.toFixed(1)}, minimum: ${summary.pageScoreMin === null ? "none" : summary.pageScoreMin}`);
    lines.push("  Worst pages:");
    for (const page of summary.worstPages) {
      lines.push(`    ${page.score} ${page.url}`);
    }
    lines.push("  Top findings:");
    for (const entry of summary.topFindingCodes) {
      lines.push(`    ${entry.count} ${entry.code}`);
    }
    lines.push("  Cross-page findings:");
    for (const finding of summary.crossPageFindings) {
      lines.push(`    ${finding.toString()}`);
    }
    return `${lines.join("\n")}\n`;
  }

  toJson() {
    const summary = this.summary;
    return JSON.stringify(
      {
        url: this.url,
        score: this.report.score,
        findings: findingsJson(this.report.findings),
        pages: this.pages.map((page) => pageJson(page)),
        summary: pageSummaryJson(summary),
      },
      null,
      2,
    );
  }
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

function buildPageSummary(pages, bodies, skipped) {
  let errors = 0;
  let warnings = 0;
  let info = 0;
  let failed = 0;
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

  const topFindingCodes = [...codes.entries()]
    .map(([code, count]) => ({ code, count }))
    .sort((left, right) => {
      if (right.count !== left.count) {
        return right.count - left.count;
      }
      return left.code < right.code ? -1 : left.code > right.code ? 1 : 0;
    })
    .slice(0, 10);

  const worstPages = pages
    .map((page) => ({ url: page.url, score: page.score }))
    .sort((left, right) => {
      if (left.score !== right.score) {
        return left.score - right.score;
      }
      return left.url < right.url ? -1 : left.url > right.url ? 1 : 0;
    })
    .slice(0, 5);

  let pageScoreAverage = null;
  let pageScoreMin = null;
  if (pages.length > 0) {
    let total = 0;
    let low = pages[0].score;
    for (const page of pages) {
      total += page.score;
      if (page.score < low) {
        low = page.score;
      }
    }
    pageScoreAverage = Math.round((total / pages.length) * 10) / 10;
    pageScoreMin = low;
  }

  const metaPages = [];
  for (let index = 0; index < pages.length; index += 1) {
    if (typeof bodies[index] === "string") {
      metaPages.push({ url: pages[index].url, html: bodies[index] });
    }
  }
  const crossReport = checkMetaPages(metaPages);
  const seenCross = new Set();
  const crossPageFindings = crossReport.findings.filter((finding) => {
    if (!CROSS_PAGE_CODES.has(finding.code)) {
      return false;
    }
    const key = `${finding.code}\n${finding.message}`;
    if (seenCross.has(key)) {
      return false;
    }
    seenCross.add(key);
    return true;
  });

  return {
    pagesAudited: pages.length,
    pagesSkippedByCap: skipped,
    pagesFailed: failed,
    errors,
    warnings,
    info,
    topFindingCodes,
    worstPages,
    pageScoreAverage,
    pageScoreMin,
    crossPageFindings,
  };
}

function validatePagesSource(pages) {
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
  if (!Number.isInteger(maxPages) || maxPages < 1 || maxPages > 500) {
    throw new RangeError("auditPages() pages.maxPages must be a whole number from 1 to 500.");
  }
  const pageConcurrency = pages.concurrency === undefined ? 4 : pages.concurrency;
  if (!Number.isInteger(pageConcurrency) || pageConcurrency < 1 || pageConcurrency > 16) {
    throw new RangeError("auditPages() pages.concurrency must be a whole number from 1 to 16.");
  }
  return { maxPages, pageConcurrency };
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

function validatePagesOptions(options) {
  const pages = validatePagesSource(options.pages);
  const limits = validatePageLimits(pages);
  const listed = pages.source === "list" ? validatePageList(pages) : [];
  return { pages, ...limits, listed };
}

function pageFailureFinding(answer, url) {
  if (answer.blocked) {
    return answer.resolutionFailed ? failedFinding(url, answer.error) : blockedFinding(answer.blocked, answer.error);
  }
  if (answer.error) {
    return new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page could not be fetched: ${answer.error}`, url);
  }
  if (answer.statusCode !== 200) {
    return new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page answered ${answer.statusCode}.`, url);
  }
  return null;
}

function addPageFindings(pageReport, answer, url, finalUrl, failure) {
  if (failure) {
    pageReport.add(failure);
  }
  if (answer.redirectCount > 0 && finalUrl !== url) {
    pageReport.add(new SeoFinding("audit.page.redirected", SeoSeverity.Info, `The page redirected to ${finalUrl}.`, url));
  }
  if (failure || answer.statusCode !== 200) {
    return null;
  }
  pageReport.addRange(checkMeta(answer.body, url));
  if (answer.xRobotsTag) {
    checkXRibots([answer.xRobotsTag], url, pageReport);
  }
  checkJsonLd(answer.body, url, pageReport);
  return answer.body;
}

async function fetchPageEntry(ctx, url) {
  const answer = await ctx.fetchPage(url, null, ctx.settings.maxPageBytes);
  const pageReport = new SeoReport();
  const finalUrl = answer.finalUrl;
  if (finalUrl === null) {
    throw new TypeError(`The page ${url} was fetched without a final URL.`);
  }
  const failure = pageFailureFinding(answer, url);
  const body = addPageFindings(pageReport, answer, url, finalUrl, failure);
  const statusCode = failure && (answer.blocked || answer.error) ? null : answer.statusCode;
  return { entry: new PageAuditEntry(url, finalUrl, statusCode, answer.redirectCount, pageReport.score, pageReport.findings), body };
}

async function collectPageEntries(ctx, urls, pageConcurrency) {
  const entries = new Array(urls.length);
  const bodies = new Array(urls.length);
  let next = 0;
  const worker = async () => {
    for (;;) {
      const index = next;
      next += 1;
      if (index >= urls.length) {
        return;
      }
      const result = await fetchPageEntry(ctx, urls[index]);
      entries[index] = result.entry;
      bodies[index] = result.body;
    }
  };
  await Promise.all(Array.from({ length: Math.min(pageConcurrency, urls.length) }, () => worker()));
  return { entries, bodies };
}

async function checkPageLinks(ctx, sitemapXml, plan, getSitemap) {
  if (plan.urls.length === 0 || !ctx.settings.checkLinks || ctx.settings.maxUrls <= 0) {
    return;
  }
  await checkLinkIntegrity(
    ctx.getOnce,
    ctx.origin,
    sitemapXml,
    { ...ctx.settings, urls: plan.urls, fetchSitemap: getSitemap, isBlocked: (target) => ctx.fetcher.isBlocked(target) },
    ctx.report,
  );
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
export async function auditPages(siteUrl, options = {}) {
  if (!isAbsoluteHttpUrl(siteUrl)) {
    throw new TypeError("auditPages() needs an absolute http or https URL.");
  }
  const pageOptions = validatePagesOptions(options);
  const ctx = await createContext(siteUrl, options, "auditPages", true, true);
  const getSitemap = (child) => getChildSitemap(ctx.fetchPage, child, ctx.settings);

  const sitemapXml = await checkSite(ctx, {
    pageUrl: siteUrl,
    pageStatusCode: 200,
    checkMarkdown: options.checkMarkdown !== false,
    checkLinks: false,
    getOnceFn: ctx.getOnce,
  });

  let collected = [];
  if (pageOptions.pages.source === "list") {
    collected = pageOptions.listed;
  } else if (sitemapXml !== null) {
    collected = await collectPageUrls(ctx.origin, sitemapXml, { ...ctx.settings, fetchSitemap: getSitemap }, ctx.report);
  }

  const plan = planCrawl(siteUrl, collected, pageOptions.maxPages);
  if (pageOptions.pages.source === "list") {
    for (const url of plan.foreignHostUrls) {
      ctx.report.add(new SeoFinding("audit.page.foreign-host", SeoSeverity.Warning, `The page URL ${url} is on another host, so the audit did not fetch it.`, url));
    }
  }

  const take = plan.urls.length;
  if (plan.skippedByCap > 0) {
    ctx.report.add(new SeoFinding("audit.pages.capped", SeoSeverity.Info, `Audited ${take} of ${take + plan.skippedByCap} page URLs; ${plan.skippedByCap} were skipped because MaxPages is ${pageOptions.maxPages}.`));
  }

  await checkPageLinks(ctx, sitemapXml, plan, getSitemap);

  const { entries, bodies } = await collectPageEntries(ctx, plan.urls, pageOptions.pageConcurrency);
  const summary = buildPageSummary(entries, bodies, plan.skippedByCap);
  return new SitePageAuditResult(siteUrl, ctx.report, entries, summary);
}
