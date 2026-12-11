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
import { checkMeta, checkXRibots } from "./meta.js";
import { checkLinkIntegrity } from "./link-integrity.js";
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
async function getOnce(fetchImpl, url, settings, maxBytes) {
  const blocked = await blockedTarget(url, settings);
  if (blocked) {
    return {
      statusCode: null,
      location: null,
      contentType: null,
      body: null,
      error: null,
      blocked: blocked.url,
      blockedReason: blocked.reason ?? "The target is not a public http or https address.",
    };
  }
  let response;
  try {
    response = await fetchImpl(url, { headers: {}, redirect: "manual" });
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
    error,
    blocked: null,
    blockedReason: null,
  };
}

/**
 * Fetches a child sitemap, returning `{ body, blockedReason, failure }`: the body when it was read, or why it was
 * not, so the link integrity step can report the cause instead of dropping the child's URLs silently.
 */
async function getChildSitemap(fetchImpl, url, settings) {
  const answer = await get(fetchImpl, url, null, settings, settings.maxFileBytes);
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

async function getAgentFile(fetchImpl, origin, path, resources, settings) {
  const answer = await get(fetchImpl, combine(origin, path), null, settings, settings.maxFileBytes);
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
  fetchImpl,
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
  const answer = await getAgentFile(fetchImpl, origin, path, resources, settings);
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

  const origin = originOf(url);

  await checkAgentFile(
    fetchImpl, origin, paths.robots, resources, report, settings, "robots",
    "audit.robots.missing", SeoSeverity.Warning, "robots.txt is missing, so crawlers get no policy.", checkRobots,
  );
  const sitemapXml = await checkAgentFile(
    fetchImpl, origin, paths.sitemap, resources, report, settings, "sitemap",
    "audit.sitemap.missing", SeoSeverity.Warning, "No XML sitemap at the conventional path.", checkSitemap,
  );
  if (sitemapXml !== null && settings.checkLinks && settings.maxUrls > 0) {
    await checkLinkIntegrity(
      (target) => getOnce(fetchImpl, target, settings, settings.maxPageBytes),
      origin,
      sitemapXml,
      {
        ...settings,
        fetchSitemap: (child) => getChildSitemap(fetchImpl, child, settings),
        isBlocked: (target) => blockedTarget(target, settings),
      },
      report,
    );
  }
  await checkAgentFile(
    fetchImpl, origin, paths.llms, resources, report, settings, "llms",
    "audit.llms.missing", SeoSeverity.Info, "No llms.txt, so agents get no curated index.", checkLlms,
  );
  await checkAgentFile(
    fetchImpl, origin, paths.llmsJson, resources, report, settings, "llmsJson",
    "audit.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", checkLlmsJson,
  );

  let feedFound = false;
  for (const path of paths.feeds) {
    const answer = await get(fetchImpl, combine(origin, path), null, settings, settings.maxFileBytes);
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

  if (options.checkMarkdown !== false && page.statusCode === 200) {
    const markdown = await get(fetchImpl, url, "text/markdown", settings, settings.maxPageBytes);
    const served = (markdown.contentType || "").toLowerCase().includes("text/markdown");
    if (markdown.blocked) {
      report.add(
        markdown.resolutionFailed ? failedFinding(url, markdown.error) : blockedFinding(markdown.blocked, markdown.error),
      );
    } else if (markdown.error) {
      report.add(failedFinding(url, markdown.error));
    } else if (!served) {
      report.add(
        new SeoFinding(
          "markdown.negotiation.missing",
          SeoSeverity.Info,
          "Accept: text/markdown is not served a Markdown representation.",
          url,
        ),
      );
    } else if (!markdown.vary || !/accept/i.test(markdown.vary)) {
      report.add(
        new SeoFinding(
          "markdown.vary.missing",
          SeoSeverity.Warning,
          "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.",
          url,
        ),
      );
    }
  }

  return new SeoAuditResult(url, report, resources);
}
