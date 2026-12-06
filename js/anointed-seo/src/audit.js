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
import { addressFamily, ipBytes, isBlockedAddress, isBlockedHostName } from "./host-guard.js";

const DEFAULT_MAX_PAGE_BYTES = 400_000;
const DEFAULT_MAX_FILE_BYTES = 4_000_000;
const DEFAULT_MAX_REDIRECTS = 5;

const REDIRECT_STATUSES = new Set([301, 302, 303, 307, 308]);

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
    return url;
  }
  if (!Array.isArray(addresses) || addresses.length === 0) {
    return url;
  }
  return addresses.some((address) => isBlockedAddress(address)) ? url : null;
}

/**
 * Builds a fetch that resolves through the guarded resolver in the socket's own lookup, so the address that was
 * validated is the address that is connected to. A second resolution after the pre-check cannot rebind it.
 */
function createPinnedFetch({ https, http, Readable }, settings) {
  return async function pinnedFetch(url, init = {}) {
    const parsed = new URL(url);
    const transport = parsed.protocol === "http:" ? http : https;
    const lookup = (hostname, options, callback) => {
      settings
        .resolveHost(hostname)
        .then((addresses) => {
          if (!Array.isArray(addresses) || addresses.length === 0) {
            callback(new Error(`No public address was found for ${hostname}.`));
            return;
          }
          if (addresses.some((address) => isBlockedAddress(address))) {
            callback(new Error(`Refusing to connect to a non-public address for ${hostname}.`));
            return;
          }
          if (options && options.all) {
            callback(null, addresses.map((address) => ({ address, family: addressFamily(address) })));
            return;
          }
          callback(null, addresses[0], addressFamily(addresses[0]));
        })
        .catch((error) => callback(error));
    };
    const incoming = await new Promise((resolve, reject) => {
      const request = transport.request(
        url,
        { method: "GET", headers: init.headers || {}, lookup, signal: AbortSignal.timeout(30000) },
        resolve,
      );
      request.on("error", reject);
      request.end();
    });
    const headers = new Headers();
    for (const [name, value] of Object.entries(incoming.headers)) {
      if (value !== undefined) {
        headers.set(name, Array.isArray(value) ? value.join(", ") : value);
      }
    }
    const nullBody = incoming.statusCode === 204 || incoming.statusCode === 205 || incoming.statusCode === 304;
    return new Response(nullBody ? null : Readable.toWeb(incoming), {
      status: incoming.statusCode,
      statusText: incoming.statusMessage,
      headers,
    });
  };
}

/**
 * The default transport. Node gets a fetch whose connect lookup is the guarded resolver; a runtime without the
 * Node modules falls back to the platform fetch, and allowPrivateHosts opts out for a local target.
 */
async function defaultFetch(settings) {
  if (settings.allowPrivateHosts || typeof globalThis.fetch !== "function") {
    return globalThis.fetch;
  }
  try {
    const [https, http, stream] = await Promise.all([import("node:https"), import("node:http"), import("node:stream")]);
    return createPinnedFetch({ https, http, Readable: stream.Readable }, settings);
  } catch {
    return globalThis.fetch;
  }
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
  const fetchImpl = options.fetch ?? (await defaultFetch(settings));
  if (typeof fetchImpl !== "function") {
    throw new TypeError("auditSite() needs a fetch function.");
  }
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
