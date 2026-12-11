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
import { checkMeta, checkMetaPages, checkXRibots } from "./meta.js";
import { checkLinkIntegrity, collectPageUrls } from "./link-integrity.js";
import {
  createGuardedFetch,
  resolveWithDns,
  ipBytes,
  isBlockedAddress,
  isBlockedHostName,
  resolutionFailure,
} from "./host-guard.js";

const DEFAULT_MAX_PAGE_BYTES = 400_000;
const DEFAULT_MAX_FILE_BYTES = 4_000_000;
const DEFAULT_MAX_REDIRECTS = 5;
const DEFAULT_MAX_URLS = 50;
const DEFAULT_CONCURRENCY = 4;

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

function isAbsoluteHttpUrl(value) {
  try {
    const parsed = new URL(value);
    return parsed.protocol === "http:" || parsed.protocol === "https:";
  } catch {
    return false;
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
 * Returns `{ url, reason, resolutionFailed }` when a target is not public, or null when it may be requested. A literal
 * address is checked directly; a name is resolved and every answer must be public, so one private answer blocks it. A
 * name that cannot be resolved is marked `resolutionFailed`, so the caller reports a DNS failure instead of claiming
 * the target is not a public address.
 */
async function blockedTarget(url, settings) {
  if (settings.allowPrivateHosts) {
    return null;
  }
  let parsed;
  try {
    parsed = new URL(url);
  } catch (error) {
    return { url, reason: `The address could not be parsed: ${error.message}` };
  }
  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    return { url, reason: null };
  }
  const host = parsed.hostname.replace(/^\[|\]$/g, "");
  if (!host) {
    return { url, reason: null };
  }
  if (ipBytes(host)) {
    return isBlockedAddress(host) ? { url, reason: null } : null;
  }
  if (isBlockedHostName(host)) {
    return { url, reason: null };
  }
  let addresses;
  try {
    addresses = await settings.resolveHost(host);
  } catch (error) {
    return { url, reason: resolutionFailure(host, error), resolutionFailed: true };
  }
  if (!Array.isArray(addresses) || addresses.length === 0) {
    return { url, reason: `The host ${host} did not resolve to an address.`, resolutionFailed: true };
  }
  return addresses.some((address) => isBlockedAddress(address))
    ? { url, reason: null, resolutionFailed: false }
    : null;
}

/**
 * Reads at most maxBytes from the response stream, so an oversized answer is never buffered whole, and says whether
 * the body went over the cap instead of passing a cut body off as complete.
 *
 * @returns {Promise<{text: string, truncated: boolean}>}
 */
async function readCapped(response, maxBytes) {
  if (maxBytes <= 0) {
    return { text: "", truncated: false };
  }
  const stream = response.body;
  if (!stream || typeof stream.getReader !== "function") {
    const text = await response.text();
    return { text: text.slice(0, maxBytes), truncated: text.length > maxBytes };
  }
  const reader = stream.getReader();
  const decoder = new TextDecoder();
  let bytes = 0;
  let text = "";
  let truncated = false;
  try {
    while (bytes < maxBytes) {
      const { done, value } = await reader.read();
      if (done) {
        break;
      }
      const chunk = value instanceof Uint8Array ? value : new Uint8Array(value);
      const remaining = maxBytes - bytes;
      const slice = chunk.length > remaining ? chunk.subarray(0, remaining) : chunk;
      bytes += slice.length;
      text += decoder.decode(slice, { stream: true });
      if (chunk.length > remaining) {
        truncated = true;
        break;
      }
    }
    if (!truncated && bytes >= maxBytes) {
      // One more byte is probed at the cap, so a body that ends exactly there is not called oversized.
      const extra = await reader.read();
      truncated = !extra.done && typeof extra.value !== "undefined" && extra.value.length > 0;
    }
    text += decoder.decode();
    return { text, truncated };
  } finally {
    try {
      await reader.cancel();
    } catch {
      // The stream was already released.
    }
  }
}

function emptyAnswer(blocked = null, error = null, resolutionFailed = false) {
  return {
    statusCode: 0,
    body: "",
    contentType: null,
    vary: null,
    xRobotsTag: null,
    blocked,
    error,
    resolutionFailed,
  };
}

/**
 * Sends one GET and returns the answer, following redirects itself so every target can be checked before it is
 * requested. A refused target is reported as blocked instead of being fetched.
 */
async function get(fetchImpl, url, accept, settings, maxBytes) {
  let current = url;
  for (let hop = 0; hop <= settings.maxRedirects; hop += 1) {
    const blocked = await blockedTarget(current, settings);
    if (blocked) {
      return emptyAnswer(blocked.url, blocked.reason, blocked.resolutionFailed === true);
    }
    let response;
    try {
      response = await fetchImpl(current, {
        headers: accept ? { accept } : {},
        redirect: "manual",
      });
    } catch (error) {
      return emptyAnswer(null, `The request to ${current} failed: ${error.message}`);
    }
    if (REDIRECT_STATUSES.has(response.status)) {
      const location = response.headers.get("location");
      if (location) {
        try {
          current = new URL(location, current).href;
        } catch (error) {
          return emptyAnswer(null, `The redirect from ${current} to ${location} is not a valid address: ${error.message}`);
        }
        try {
          await response.body?.cancel();
        } catch {
          // The redirect body was already released.
        }
        continue;
      }
    }
    try {
      const capped = await readCapped(response, maxBytes);
      return {
        statusCode: response.status,
        body: capped.text,
        truncated: capped.truncated,
        contentType: response.headers.get("content-type"),
        vary: response.headers.get("vary"),
        xRobotsTag: response.headers.get("x-robots-tag"),
        blocked: null,
        error: null,
      };
    } catch (error) {
      return emptyAnswer(null, `The answer from ${current} could not be read: ${error.message}`);
    }
  }
  return emptyAnswer(null, `More than ${settings.maxRedirects} redirects were followed from ${url}.`);
}

/**
 * Sends one GET and returns the answer without following a redirect, so the caller sees the 3xx and its Location.
 * The host guard runs first and the body is capped exactly like get().
 */
async function getOnce(fetchImpl, url, settings, maxBytes, accept = null) {
  const blocked = await blockedTarget(url, settings);
  if (blocked) {
    return {
      statusCode: null,
      location: null,
      contentType: null,
      body: null,
      vary: null,
      xRobotsTag: null,
      error: null,
      blocked: blocked.url,
      blockedReason: blocked.reason ?? "The target is not a public http or https address.",
    };
  }
  let response;
  try {
    response = await fetchImpl(url, { headers: accept ? { accept } : {}, redirect: "manual" });
  } catch (error) {
    return failedOnce(`The request to ${url} failed: ${error.message}`);
  }
  const statusCode = response.status;
  let location = null;
  if (REDIRECT_STATUSES.has(statusCode)) {
    const header = response.headers.get("location");
    if (header) {
      try {
        location = new URL(header, url).href;
      } catch (error) {
        return failedOnce(`The redirect from ${url} to ${header} is not a valid address: ${error.message}`);
      }
    }
    try {
      await response.body?.cancel();
    } catch {
      // The redirect body was already released.
    }
  }
  let body = null;
  if (statusCode === 200) {
    try {
      body = (await readCapped(response, maxBytes)).text;
    } catch (error) {
      return failedOnce(`The answer from ${url} could not be read: ${error.message}`);
    }
  }
  return {
    statusCode,
    location,
    contentType: response.headers.get("content-type"),
    body,
    vary: response.headers.get("vary"),
    xRobotsTag: response.headers.get("x-robots-tag"),
    error: null,
    blocked: null,
    blockedReason: null,
  };
}

function failedOnce(error) {
  return {
    statusCode: null,
    location: null,
    contentType: null,
    body: null,
    vary: null,
    xRobotsTag: null,
    error,
    blocked: null,
    blockedReason: null,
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
        isBlocked: (target) => blockedTarget(target, settings),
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
  const report = new SeoReport();
  const resources = [];

  const page = await get(fetchImpl, url, null, settings, settings.maxPageBytes);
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

  const fetchPage = (target, accept, maxBytes) => get(fetchImpl, target, accept, settings, maxBytes);
  await checkSite(
    fetchPage,
    (target) => getOnce(fetchImpl, target, settings, settings.maxPageBytes),
    originOf(url),
    url,
    resources,
    report,
    settings,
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
      const counts = { error: 0, warning: 0, info: 0 };
      for (const finding of page.findings) {
        if (finding.severity === SeoSeverity.Error) {
          counts.error += 1;
        } else if (finding.severity === SeoSeverity.Warning) {
          counts.warning += 1;
        } else if (finding.severity === SeoSeverity.Info) {
          counts.info += 1;
        }
      }
      const status = page.statusCode === null ? "-" : page.statusCode;
      lines.push(`  ${page.score} ${status} ${page.url} ${counts.error}/${counts.warning}/${counts.info}`);
      for (const finding of page.findings) {
        lines.push(`    ${finding.toString()}`);
      }
    }
    lines.push("Summary:");
    lines.push(
      `  Pages audited: ${summary.pagesAudited} (skipped by cap: ${summary.pagesSkippedByCap}, failed: ${summary.pagesFailed})`,
    );
    lines.push(
      `  Findings: ${summary.errors} errors, ${summary.warnings} warnings, ${summary.info} info`,
    );
    lines.push(
      `  Page score average: ${summary.pageScoreAverage === null ? "none" : summary.pageScoreAverage.toFixed(1)}, minimum: ${summary.pageScoreMin === null ? "none" : summary.pageScoreMin}`,
    );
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

/** Follows redirects through the one-hop cache, so a URL both the link step and the page crawl need is read once. */
async function getFollowing(hop, url, accept, maxBytes, maxRedirects) {
  let current = url;
  const limit = Math.max(0, maxRedirects);
  for (let index = 0; index <= limit; index += 1) {
    const answer = await hop(current, accept, maxBytes);
    if (answer.blocked) {
      return { ...emptyAnswer(answer.blocked, answer.blockedReason), finalUrl: current, redirectCount: index };
    }
    if (answer.error) {
      return { ...emptyAnswer(null, answer.error), finalUrl: current, redirectCount: index };
    }
    const statusCode = answer.statusCode;
    if (statusCode === null) {
      return { ...emptyAnswer(null, `The request for ${current} returned no HTTP status.`), finalUrl: current, redirectCount: index };
    }
    if (REDIRECT_STATUSES.has(statusCode) && answer.location) {
      current = answer.location;
      continue;
    }
    return {
      statusCode,
      body: answer.body,
      contentType: answer.contentType,
      vary: answer.vary,
      xRobotsTag: answer.xRobotsTag,
      blocked: null,
      error: null,
      finalUrl: current,
      redirectCount: index,
    };
  }
  return { ...emptyAnswer(null, `More than ${limit} redirects were followed from ${url}.`), finalUrl: current, redirectCount: limit };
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
    for (const finding of page.findings) {
      if (finding.severity === SeoSeverity.Error) {
        errors += 1;
      } else if (finding.severity === SeoSeverity.Warning) {
        warnings += 1;
      } else if (finding.severity === SeoSeverity.Info) {
        info += 1;
      }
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
  const pages = options.pages;
  if (!pages || typeof pages !== "object") {
    throw new TypeError("auditPages() needs options.pages.");
  }
  if (pages.source !== "sitemap" && pages.source !== "list") {
    throw new TypeError("auditPages() pages.source must be \"sitemap\" or \"list\".");
  }
  const maxPages = pages.maxPages === undefined ? 25 : pages.maxPages;
  if (!Number.isInteger(maxPages) || maxPages < 1 || maxPages > 500) {
    throw new RangeError("auditPages() pages.maxPages must be a whole number from 1 to 500.");
  }
  const pageConcurrency = pages.concurrency === undefined ? 4 : pages.concurrency;
  if (!Number.isInteger(pageConcurrency) || pageConcurrency < 1 || pageConcurrency > 16) {
    throw new RangeError("auditPages() pages.concurrency must be a whole number from 1 to 16.");
  }
  let listed = [];
  if (pages.source === "list") {
    if (!Array.isArray(pages.urls) || pages.urls.length === 0) {
      throw new TypeError("auditPages() list mode needs pages.urls with at least one URL.");
    }
    for (const value of pages.urls) {
      if (typeof value !== "string" || !isAbsoluteHttpUrl(value)) {
        throw new TypeError(`auditPages() page URLs must be absolute http or https URLs: ${value}`);
      }
    }
    listed = [...new Set(pages.urls)];
  }

  const concurrency = options.concurrency === undefined ? DEFAULT_CONCURRENCY : options.concurrency;
  if (!Number.isInteger(concurrency) || concurrency < 1 || concurrency > 16) {
    throw new RangeError("auditPages() concurrency must be a whole number from 1 to 16.");
  }
  const maxUrls = options.maxUrls === undefined ? DEFAULT_MAX_URLS : options.maxUrls;
  if (!Number.isInteger(maxUrls) || maxUrls < 0) {
    throw new RangeError("auditPages() maxUrls must be a whole number that is 0 or more.");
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
    throw new TypeError("auditPages() needs a fetch function.");
  }

  const report = new SeoReport();
  const resources = [];
  const origin = originOf(siteUrl);
  const cache = new Map();
  const hop = (target, accept, maxBytes) => {
    const key = `${accept ?? ""}\n${target}`;
    if (!cache.has(key)) {
      cache.set(key, getOnce(fetchImpl, target, settings, maxBytes, accept));
    }
    return cache.get(key);
  };
  const fetchPage = (target, accept, maxBytes) => getFollowing(hop, target, accept, maxBytes, settings.maxRedirects);
  const getOnceCached = (target) => hop(target, null, settings.maxPageBytes);
  const getSitemap = (child) => getChildSitemap(fetchPage, child, settings);

  const sitemapXml = await checkSite(
    fetchPage,
    getOnceCached,
    origin,
    siteUrl,
    resources,
    report,
    settings,
    paths,
    200,
    options.checkMarkdown !== false,
    false,
  );

  let collected = [];
  if (pages.source === "list") {
    collected = listed;
  } else if (sitemapXml !== null) {
    collected = await collectPageUrls(
      origin,
      sitemapXml,
      { ...settings, fetchSitemap: getSitemap },
      report,
    );
  }

  const siteHost = new URL(siteUrl).hostname.toLowerCase();
  const candidates = [];
  for (const url of collected) {
    if (new URL(url).hostname.toLowerCase() !== siteHost) {
      if (pages.source === "list") {
        report.add(
          new SeoFinding(
            "audit.page.foreign-host",
            SeoSeverity.Warning,
            `The page URL ${url} is on another host, so the audit did not fetch it.`,
            url,
          ),
        );
      }
      continue;
    }
    candidates.push(url);
  }

  const skipped = candidates.length > maxPages ? candidates.length - maxPages : 0;
  const take = Math.min(candidates.length, maxPages);
  if (skipped > 0) {
    report.add(
      new SeoFinding(
        "audit.pages.capped",
        SeoSeverity.Info,
        `Audited ${take} of ${candidates.length} page URLs; ${skipped} were skipped because MaxPages is ${maxPages}.`,
      ),
    );
  }

  if (candidates.length > 0 && settings.checkLinks && settings.maxUrls > 0) {
    await checkLinkIntegrity(
      getOnceCached,
      origin,
      sitemapXml,
      {
        ...settings,
        urls: candidates.slice(0, take),
        fetchSitemap: getSitemap,
        isBlocked: (target) => blockedTarget(target, settings),
      },
      report,
    );
  }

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
      const url = candidates[index];
      const answer = await fetchPage(url, null, settings.maxPageBytes);
      const pageReport = new SeoReport();
      const finalUrl = answer.finalUrl;
      if (finalUrl === null) {
        throw new TypeError(`The page ${url} was fetched without a final URL.`);
      }
      let statusCode = answer.statusCode;
      if (answer.blocked) {
        statusCode = null;
        pageReport.add(
          answer.resolutionFailed ? failedFinding(url, answer.error) : blockedFinding(answer.blocked, answer.error),
        );
      } else if (answer.error) {
        statusCode = null;
        pageReport.add(
          new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page could not be fetched: ${answer.error}`, url),
        );
      } else if (answer.statusCode !== 200) {
        pageReport.add(
          new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page answered ${answer.statusCode}.`, url),
        );
      }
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
  };
  await Promise.all(Array.from({ length: Math.min(pageConcurrency, take) }, () => worker()));

  const summary = buildPageSummary(entries, bodies, skipped);
  return new SitePageAuditResult(siteUrl, report, entries, summary);
}
