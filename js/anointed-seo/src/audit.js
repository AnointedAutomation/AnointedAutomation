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

const DEFAULT_MAX_PAGE_BYTES = 400_000;
const DEFAULT_MAX_FILE_BYTES = 4_000_000;
const DEFAULT_MAX_REDIRECTS = 5;

const REDIRECT_STATUSES = new Set([301, 302, 303, 307, 308]);
const BLOCKED_HOST_NAMES = new Set(["localhost", "localhost.localdomain", "ip6-localhost", "ip6-loopback", "metadata"]);
const BLOCKED_HOST_SUFFIXES = [".localhost", ".local", ".localdomain", ".internal", ".home.arpa", ".lan"];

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

function ipv4Bytes(value) {
  const parts = value.split(".");
  if (parts.length !== 4) {
    return null;
  }
  const bytes = [];
  for (const part of parts) {
    if (!/^\d{1,3}$/.test(part)) {
      return null;
    }
    const octet = Number(part);
    if (octet > 255) {
      return null;
    }
    bytes.push(octet);
  }
  return bytes;
}

function ipv6Groups(value) {
  const halves = value.split("::");
  if (halves.length > 2) {
    return null;
  }
  const parseSide = (side) => {
    if (!side) {
      return [];
    }
    const groups = [];
    for (const part of side.split(":")) {
      if (part.includes(".")) {
        const v4 = ipv4Bytes(part);
        if (!v4) {
          return null;
        }
        groups.push(((v4[0] << 8) | v4[1]).toString(16), ((v4[2] << 8) | v4[3]).toString(16));
      } else {
        groups.push(part);
      }
    }
    return groups;
  };
  const head = parseSide(halves[0]);
  const tail = halves.length === 2 ? parseSide(halves[1]) : [];
  if (!head || !tail) {
    return null;
  }
  const groups = [...head, ...tail];
  if (groups.some((group) => !/^[0-9a-f]{1,4}$/.test(group))) {
    return null;
  }
  if (halves.length === 2) {
    const missing = 8 - groups.length;
    if (missing < 1) {
      return null;
    }
    return [...head, ...Array(missing).fill("0"), ...tail];
  }
  return groups.length === 8 ? groups : null;
}

/** The address as bytes, or null when the value is not an IPv4 or IPv6 literal. */
function ipBytes(value) {
  const host = String(value).trim().toLowerCase().replace(/^\[|\]$/g, "").split("%")[0];
  if (!host) {
    return null;
  }
  const v4 = ipv4Bytes(host);
  if (v4) {
    return v4;
  }
  if (!host.includes(":")) {
    return null;
  }
  const groups = ipv6Groups(host);
  if (!groups) {
    return null;
  }
  const bytes = [];
  for (const group of groups) {
    const half = parseInt(group, 16);
    bytes.push((half >> 8) & 0xff, half & 0xff);
  }
  return bytes;
}

/** True for loopback, private, link-local, multicast and other addresses a scan must not reach. */
function isBlockedAddress(value) {
  const bytes = ipBytes(value);
  if (!bytes) {
    return false;
  }
  if (bytes.length === 4) {
    const [a, b, c] = bytes;
    return (
      a === 0 ||
      a === 10 ||
      a === 127 ||
      (a === 100 && (b & 0xc0) === 64) ||
      (a === 169 && b === 254) ||
      (a === 172 && (b & 0xf0) === 16) ||
      (a === 192 && b === 168) ||
      (a === 192 && b === 0 && (c === 0 || c === 2)) ||
      (a === 198 && (b & 0xfe) === 18) ||
      (a === 198 && b === 51 && c === 100) ||
      (a === 203 && b === 0 && c === 113) ||
      a >= 224
    );
  }
  if (bytes.every((byte) => byte === 0)) {
    return true;
  }
  if (bytes.slice(0, 15).every((byte) => byte === 0) && bytes[15] === 1) {
    return true;
  }
  if ((bytes[0] & 0xfe) === 0xfc) {
    return true;
  }
  if (bytes[0] === 0xfe && (bytes[1] & 0xc0) === 0x80) {
    return true;
  }
  if (bytes[0] === 0xfe && (bytes[1] & 0xc0) === 0xc0) {
    return true;
  }
  if (bytes[0] === 0xff) {
    return true;
  }
  if (bytes.slice(0, 10).every((byte) => byte === 0) && bytes[10] === 0xff && bytes[11] === 0xff) {
    return isBlockedAddress(bytes.slice(12).join("."));
  }
  return false;
}

/** True for names that never identify a public site. */
function isBlockedHostName(host) {
  const name = host.toLowerCase().replace(/\.$/, "");
  if (!name) {
    return true;
  }
  return (
    BLOCKED_HOST_NAMES.has(name) || BLOCKED_HOST_SUFFIXES.some((suffix) => name.endsWith(suffix))
  );
}

/**
 * Resolves a host through the system resolver. Browsers have no resolver to reach and already refuse private
 * network requests, so a runtime without `node:dns` falls back to the browser's own policy.
 */
async function resolveWithDns(host) {
  try {
    const specifier = `node:${"dns/promises"}`;
    const { lookup } = await import(specifier);
    const answers = await lookup(host, { all: true });
    return answers.map((answer) => answer.address);
  } catch {
    return null;
  }
}

/**
 * Returns the URL to report when a target is not public, or null when it may be requested. A literal address is
 * checked directly; a name is resolved and every answer must be public, so one private answer blocks it.
 */
async function blockedTarget(url, settings) {
  if (settings.allowPrivateHosts) {
    return null;
  }
  let parsed;
  try {
    parsed = new URL(url);
  } catch {
    return url;
  }
  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    return url;
  }
  const host = parsed.hostname.replace(/^\[|\]$/g, "");
  if (!host) {
    return url;
  }
  if (ipBytes(host)) {
    return isBlockedAddress(host) ? url : null;
  }
  if (isBlockedHostName(host)) {
    return url;
  }
  let addresses;
  try {
    addresses = await settings.resolveHost(host);
  } catch {
    return null;
  }
  if (!Array.isArray(addresses) || addresses.length === 0) {
    return null;
  }
  return addresses.some((address) => isBlockedAddress(address)) ? url : null;
}

/** Reads at most maxBytes from the response stream, so an oversized answer is never buffered whole. */
async function readCapped(response, maxBytes) {
  if (maxBytes <= 0) {
    return "";
  }
  const stream = response.body;
  if (!stream || typeof stream.getReader !== "function") {
    const text = await response.text();
    return text.slice(0, maxBytes);
  }
  const reader = stream.getReader();
  const decoder = new TextDecoder();
  let bytes = 0;
  let text = "";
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
        break;
      }
    }
    text += decoder.decode();
    return text;
  } finally {
    try {
      await reader.cancel();
    } catch {
      // The stream was already released.
    }
  }
}

function emptyAnswer(blocked = null) {
  return { statusCode: 0, body: "", contentType: null, vary: null, xRobotsTag: null, blocked };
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
      return emptyAnswer(blocked);
    }
    let response;
    try {
      response = await fetchImpl(current, {
        headers: accept ? { accept } : {},
        redirect: "manual",
      });
    } catch {
      return emptyAnswer();
    }
    if (REDIRECT_STATUSES.has(response.status)) {
      const location = response.headers.get("location");
      if (location) {
        try {
          current = new URL(location, current).href;
        } catch {
          return emptyAnswer();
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
      const body = await readCapped(response, maxBytes);
      return {
        statusCode: response.status,
        body,
        contentType: response.headers.get("content-type"),
        vary: response.headers.get("vary"),
        xRobotsTag: response.headers.get("x-robots-tag"),
        blocked: null,
      };
    } catch {
      return emptyAnswer();
    }
  }
  return emptyAnswer();
}

async function getAgentFile(fetchImpl, origin, path, resources, settings) {
  const answer = await get(fetchImpl, combine(origin, path), null, settings, settings.maxFileBytes);
  resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
  return answer;
}

function blockedFinding(url) {
  return new SeoFinding(
    "audit.fetch.blocked",
    SeoSeverity.Error,
    `The audit refused to fetch ${url} because it is not a public http or https address.`,
    url,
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
    report.add(blockedFinding(answer.blocked));
    return;
  }
  if (answer.statusCode !== 200) {
    report.add(new SeoFinding(missingCode, missingSeverity, missingMessage, path));
    return;
  }
  if (isHtmlResponse(answer.contentType, answer.body)) {
    addSoftNotFound(report, kind, path);
    return;
  }
  check(answer.body, path, report);
}

/**
 * Fetches a page and the agent facing files beside it, runs every checker that applies and returns one scored report.
 *
 * Every target is checked before it is requested: literal loopback, private, link-local and multicast addresses are
 * refused, host names are resolved and refused when any answer is private, and each redirect is checked the same way.
 * Bodies are read only up to the byte limits, so an oversized answer is never buffered whole.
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
 * }} [options]
 * @returns {Promise<SeoAuditResult>}
 */
export async function auditSite(url, options = {}) {
  if (!isAbsoluteHttpUrl(url)) {
    throw new TypeError("auditSite() needs an absolute http or https URL.");
  }
  const fetchImpl = options.fetch ?? globalThis.fetch;
  if (typeof fetchImpl !== "function") {
    throw new TypeError("auditSite() needs a fetch function.");
  }
  if (options.resolveHost !== undefined && typeof options.resolveHost !== "function") {
    throw new TypeError("auditSite() resolveHost must be a function.");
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
  };
  const report = new SeoReport();
  const resources = [];

  const page = await get(fetchImpl, url, null, settings, settings.maxPageBytes);
  resources.push(new AuditResource(url, page.statusCode, page.contentType));
  if (page.blocked) {
    report.add(blockedFinding(page.blocked));
  } else if (page.statusCode !== 200) {
    report.add(
      new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page answered ${page.statusCode}.`, url),
    );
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
  await checkAgentFile(
    fetchImpl, origin, paths.sitemap, resources, report, settings, "sitemap",
    "audit.sitemap.missing", SeoSeverity.Warning, "No XML sitemap at the conventional path.", checkSitemap,
  );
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
      report.add(blockedFinding(answer.blocked));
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
      report.add(blockedFinding(markdown.blocked));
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
