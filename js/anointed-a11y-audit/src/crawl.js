// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The guarded fetcher and the crawler of the kit, one for one with the .NET crawler: an absolute http or https URL, a
 * host that is not loopback or private, at most one redirect on the same host, a byte cap, a timeout, robots.txt, a
 * same-host sitemap or page list, a page cap and one read per page, so two runs read the same pages in the same order.
 */

import { createGuardedFetcher as createSeoGuardedFetcher, planCrawl, readSitemapUrls } from "@anointedautomation/anointed-seo";
import { mergeAxeResults } from "./axe-import.js";
import { evaluatePage, evaluateSite, failedByImpact } from "./engine.js";
import { A11yImpact, A11ySource, A11yStatus } from "./model.js";
import { parseHtml } from "./html.js";
import { logError, logWarning } from "./log.js";

/** The default page cap of one crawl. */
export const DEFAULT_MAX_PAGES = 50;

/** The largest page cap a crawl accepts, so a mistake cannot read a whole site. */
export const MAX_PAGE_CEILING = 500;

/** The default wait between two page reads, in milliseconds: the politeness floor of #860. */
export const DEFAULT_DELAY_MS = 250;

/** The longest wait between two page reads, in milliseconds. */
export const MAX_DELAY_MS = 600000;

/** The default byte cap of one page. */
export const DEFAULT_MAX_BYTES = 2 * 1024 * 1024;

/** The default timeout of one read, in milliseconds. */
export const DEFAULT_TIMEOUT_MS = 10000;

/** The agent token the crawler names itself with. */
const AGENT_NAME = "anointed-a11y-audit";

const PAGE_EXTENSIONS = new Set(["html", "htm", "xhtml", "php", "asp"]);

/**
 * Waits the given milliseconds. This is the real sleeper; a test injects its own through `options.sleep`, so no test
 * waits.
 * @param {number} ms The milliseconds to wait.
 * @returns {Promise<void>} Resolves after the wait.
 */
function sleepMs(ms) {
  return new Promise((resolve) => {
    setTimeout(resolve, ms);
  });
}

const IPV4_PATTERN = /^\d{1,3}(\.\d{1,3}){3}$/;
const BLOCKED_FIRST_OCTETS = new Set([0, 10, 127]);

/** Tells whether a host is localhost or a subdomain of it. */
function isLocalHostname(host) {
  return host === "localhost" || host.endsWith(".localhost");
}

/** Tells whether a dotted-quad address is loopback, private, link-local or unspecified. */
function isBlockedIpv4Bytes(bytes) {
  const [first, second] = bytes;
  if (BLOCKED_FIRST_OCTETS.has(first)) {
    return true;
  }
  if (first === 169) {
    return second === 254;
  }
  if (first === 172) {
    return second >= 16 && second <= 31;
  }
  if (first === 192) {
    return second === 168;
  }
  if (first === 100) {
    return second >= 64 && second <= 127;
  }
  return false;
}

/** Blocks an IPv4 literal, or returns null when the host is not a dotted quad. */
function blockedIpv4(host) {
  if (!IPV4_PATTERN.test(host)) {
    return null;
  }
  const bytes = host.split(".").map(Number);
  if (bytes.some((byte) => byte > 255)) {
    return false;
  }
  return isBlockedIpv4Bytes(bytes);
}

/** Tells whether an IPv6 literal is loopback, unspecified or a private range. */
function isBlockedIpv6(host) {
  return host === "::1" || host === "::" || /^f[cd][0-9a-f]{2}:/.test(host) || /^fe[89ab][0-9a-f]:/.test(host);
}

/**
 * Tells whether a host is a loopback, private, link-local or unspecified address.
 * @param {string} host The host name or IP literal.
 * @returns {boolean} True when the crawler must not fetch it.
 */
export function isBlockedAddress(host) {
  if (typeof host !== "string" || host.trim() === "") {
    throw new TypeError("A host guard needs a host.");
  }

  const trimmed = host.trim().replace(/^\[|\]$/g, "").toLowerCase();
  if (isLocalHostname(trimmed)) {
    return true;
  }

  const ipv4 = blockedIpv4(trimmed);
  if (ipv4 !== null) {
    return ipv4;
  }

  if (trimmed.includes(":")) {
    return isBlockedIpv6(trimmed);
  }

  return false;
}

/**
 * Normalizes a URL, so two spellings of one page fetch once.
 * @param {string} url The absolute URL.
 * @returns {string} The normalized URL.
 */
export function normalizeUrl(url) {
  if (typeof url !== "string" || url.trim() === "") {
    throw new TypeError("A URL is needed.");
  }
  const parsed = new URL(url.trim());
  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    throw new TypeError(`The URL '${url}' is not http or https.`);
  }
  parsed.hash = "";
  return parsed.href;
}

/**
 * Resolves a link found in a page against the page URL.
 * @param {string} baseUrl The absolute URL of the page that holds the link.
 * @param {string} href The href value, which may be relative.
 * @returns {string|null} The normalized absolute URL, or null when the crawler may not fetch it.
 */
export function resolveLink(baseUrl, href) {
  let base;
  let target;
  try {
    base = new URL(baseUrl);
    target = new URL(href.trim(), base);
  } catch (error) {
    logWarning("crawl.resolveLink", `The link '${href}' on ${baseUrl} is not a URL, so the crawler skipped it.`, error);
    return null;
  }
  if (target.protocol !== "http:" && target.protocol !== "https:") {
    return null;
  }
  if (isBlockedAddress(target.hostname)) {
    return null;
  }
  if (target.hostname.toLowerCase() !== base.hostname.toLowerCase()) {
    return null;
  }
  const last = target.pathname.slice(target.pathname.lastIndexOf("/") + 1);
  const dot = last.lastIndexOf(".");
  if (dot > 0 && !PAGE_EXTENSIONS.has(last.slice(dot + 1).toLowerCase())) {
    return null;
  }
  return normalizeUrl(target.href);
}

/** The user agent every read names. */
const USER_AGENT = `${AGENT_NAME}/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)`;

/**
 * Resolves a host to its addresses through the system resolver, so the guarded fetcher can refuse a private answer.
 * @param {string} host The host name.
 * @returns {Promise<string[]>} The addresses.
 */
async function resolveHost(host) {
  const { lookup } = await import("node:dns/promises");
  const answers = await lookup(host, { all: true });
  return answers.map((answer) => answer.address);
}

/**
 * The guarded fetcher of `@anointedautomation/anointed-seo` (#850): it refuses a loopback or private target, follows one
 * redirect, caps the body and times out. Both tools read through one guarded transport this way.
 * @param {{maxBytes: number, timeoutMs: number}} limits The byte cap and the timeout.
 * @param {Function} fetchImpl The transport below the guard; a test injects one, and a run uses fetch.
 * @param {Function} resolveHostImpl The host resolver; a test injects one, and a run uses the system resolver.
 * @returns {{getFollowing: Function}} The fetcher.
 */
function seoTransport(limits, fetchImpl, resolveHostImpl) {
  return createSeoGuardedFetcher({
    maxBytes: limits.maxBytes,
    maxRedirects: 1,
    timeoutMs: limits.timeoutMs,
    allowPrivateHosts: false,
    userAgent: USER_AGENT,
    resolveHost: resolveHostImpl,
    fetchImpl,
  });
}

/**
 * Checks the answer of the transport, so a broken transport fails fast instead of reading as a clean page.
 * @param {object} answer The answer to check.
 * @param {string} url The URL the transport answered.
 * @returns {void}
 * @throws {TypeError} The answer carries no status code, no content type, no body or no location.
 */
function validateAnswer(answer, url) {
  const problems = [];
  if (answer === null || typeof answer !== "object") {
    problems.push("it is not an object");
  } else {
    if (!Number.isInteger(answer.statusCode)) {
      problems.push("statusCode is not a whole number");
    }
    if (answer.contentType !== null && typeof answer.contentType !== "string") {
      problems.push("contentType is not a string or null");
    }
    if (!Buffer.isBuffer(answer.body)) {
      problems.push("body is not a Buffer");
    }
    if (answer.location !== null && typeof answer.location !== "string") {
      problems.push("location is not a string or null");
    }
  }
  if (problems.length > 0) {
    throw new TypeError(`The transport answered '${url}' with a malformed answer: ${problems.join("; ")}.`);
  }
}

const REDIRECT_CODES = new Set([301, 302, 303, 307, 308]);

function parseStart(normalized, original) {
  try {
    return new URL(normalized);
  } catch (error) {
    logError("crawl.createGuardedFetch", `The URL '${original}' is not an absolute URL, so the read cannot start.`, error);
    throw new TypeError(`The URL '${original}' is not an absolute URL.`);
  }
}

function blockedHostFailure(normalized, host) {
  return failed(normalized, `The host ${host} is a loopback or private address, so the crawler will not read it.`);
}

async function readTransportAnswer(read, url, limits, failurePrefix) {
  try {
    const answer = await read(url, limits);
    validateAnswer(answer, url);
    return { answer, failure: null };
  } catch (error) {
    if (error instanceof TypeError && error.message.startsWith("The transport answered")) {
      logError("crawl.createGuardedFetch", `The transport answered '${url}' with a malformed answer, so the read fails.`, error);
      throw error;
    }
    logWarning("crawl.createGuardedFetch", `${failurePrefix} ${url} failed, so the page is a typed failure.`, error);
    const detail = failurePrefix === "The redirect target" ? `The redirect target failed: ${error.message}` : `The request failed: ${error.message}`;
    return { answer: null, failure: failed(url, detail) };
  }
}

function resolveRedirectTarget(answer, start, normalized) {
  if (answer.location === null || answer.location === undefined) {
    return { targetUrl: null, failure: failed(normalized, `The page redirected (HTTP ${answer.statusCode}) without a Location header.`) };
  }
  let target;
  try {
    target = new URL(answer.location, start);
  } catch (error) {
    logWarning("crawl.createGuardedFetch", `The redirect target '${answer.location}' of ${normalized} is not a URL, so the crawler stopped.`, error);
    return { targetUrl: null, failure: failed(normalized, `The redirect target '${answer.location}' is not a URL.`) };
  }
  if (isBlockedAddress(target.hostname)) {
    return { targetUrl: null, failure: failed(normalized, `The redirect goes to the loopback or private host ${target.hostname}, so the crawler stopped.`) };
  }
  if (target.hostname.toLowerCase() !== start.hostname.toLowerCase()) {
    return { targetUrl: null, failure: failed(normalized, `The redirect leaves ${start.hostname} for ${target.hostname}, so the crawler stopped after one hop.`) };
  }
  return { targetUrl: normalizeUrl(target.href), targetHref: target.href, failure: null };
}

function bodyResult(answer, finalUrl, limits) {
  const body = answer.body;
  const truncated = body.length > limits.maxBytes;
  const bytes = truncated ? body.subarray(0, limits.maxBytes) : body;
  return {
    url: finalUrl,
    finalUrl,
    statusCode: answer.statusCode,
    contentType: answer.contentType,
    body: bytes.toString("utf8"),
    bytesRead: bytes.length,
    truncated,
    failure: answer.statusCode >= 200 && answer.statusCode <= 299 ? null : `The page answered HTTP ${answer.statusCode}.`,
  };
}

/**
 * Builds the guarded fetcher: it refuses a loopback or private host, follows one same-host redirect, caps the body and
 * turns a failure into a typed result instead of a throw.
 * @param {{read?: Function, fetchImpl?: Function, resolveHost?: Function, maxBytes?: number, timeoutMs?: number}} [options] The transport, its resolver and the limits.
 * @returns {(url: string) => Promise<{url: string, finalUrl: string|null, statusCode: number|null, contentType: string|null, body: string, bytesRead: number, truncated: boolean, failure: string|null}>} The fetcher.
 */
export function createGuardedFetch(options = {}) {
  const limits = {
    maxBytes: options.maxBytes === undefined ? DEFAULT_MAX_BYTES : options.maxBytes,
    timeoutMs: options.timeoutMs === undefined ? DEFAULT_TIMEOUT_MS : options.timeoutMs,
  };
  if (options.read === undefined) {
    const fetchImpl = options.fetchImpl === undefined ? fetch : options.fetchImpl;
    const resolveHostImpl = options.resolveHost === undefined ? resolveHost : options.resolveHost;
    return viaSeo(limits, fetchImpl, resolveHostImpl);
  }
  const read = options.read;

  async function handleRedirect(answer, start, normalized, read, limits) {
    if (!REDIRECT_CODES.has(answer.statusCode)) {
      return { failure: null, finalUrl: normalized, answer };
    }
    const redirect = resolveRedirectTarget(answer, start, normalized);
    if (redirect.failure !== null) {
      return { failure: redirect.failure, finalUrl: null };
    }
    const second = await readTransportAnswer(read, redirect.targetHref, limits, "The redirect target");
    if (second.failure !== null) {
      return { failure: failed(normalized, second.failure.failure), finalUrl: null };
    }
    return { failure: null, finalUrl: redirect.targetUrl, answer: second.answer };
  }

  return async function fetchOne(url) {
    const normalized = normalizeUrl(url);
    const start = parseStart(normalized, url);
    if (isBlockedAddress(start.hostname)) {
      return blockedHostFailure(normalized, start.hostname);
    }

    const first = await readTransportAnswer(read, normalized, limits, "The request for");
    if (first.failure !== null) {
      return first.failure;
    }

    const redirectResult = await handleRedirect(first.answer, start, normalized, read, limits);
    if (redirectResult.failure !== null) {
      return redirectResult.failure;
    }
    return bodyResult(redirectResult.answer, redirectResult.finalUrl, limits);
  };
}

/**
 * Builds the fetcher over the guarded transport of anointed-seo, keeping this kit's same-host redirect rule and its
 * typed result: a block, a failed request or a redirect off the host is a page failure, never a clean page.
 * @param {{maxBytes: number, timeoutMs: number}} limits The byte cap and the timeout.
 * @param {Function} fetchImpl The transport below the guard.
 * @param {Function} resolveHostImpl The host resolver.
 * @returns {(url: string) => Promise<{url: string, finalUrl: string|null, statusCode: number|null, contentType: string|null, body: string, bytesRead: number, truncated: boolean, failure: string|null}>} The fetcher.
 */
function viaSeo(limits, fetchImpl, resolveHostImpl) {
  const fetcher = seoTransport(limits, fetchImpl, resolveHostImpl);

  return async function fetchOne(url) {
    const normalized = normalizeUrl(url);
    let start;
    try {
      start = new URL(normalized);
    } catch (error) {
      logError("crawl.createGuardedFetch", `The URL '${url}' is not an absolute URL, so the read cannot start.`, error);
      throw new TypeError(`The URL '${url}' is not an absolute URL.`);
    }
    if (isBlockedAddress(start.hostname)) {
      return failed(normalized, `The host ${start.hostname} is a loopback or private address, so the crawler will not read it.`);
    }

    let answer;
    try {
      answer = await fetcher.getOnce(normalized);
    } catch (error) {
      logWarning("crawl.createGuardedFetch", `The request for ${normalized} failed, so the page is a typed failure.`, error);
      return failed(normalized, `The request failed: ${error.message}`);
    }
    let problem = seoFailure(answer, start.hostname);
    if (problem !== null) {
      return failed(normalized, problem);
    }

    // getOnce never follows a redirect, so the host check below runs before any request goes to the target.
    const redirectResult = await followRedirect(fetcher, answer, start, normalized);
    if (redirectResult.failure !== null) {
      return redirectResult.failure;
    }
    answer = redirectResult.answer;
    const finalUrl = redirectResult.finalUrl;

    const body = answer.body === null ? "" : answer.body;
    const bytesRead = Buffer.byteLength(body, "utf8");
    return {
      url: finalUrl,
      finalUrl,
      statusCode: answer.statusCode,
      contentType: answer.contentType,
      body,
      bytesRead,
      truncated: bytesRead >= limits.maxBytes,
      failure: answer.statusCode >= 200 && answer.statusCode <= 299 ? null : `The page answered HTTP ${answer.statusCode}.`,
    };
  };
}

/**
 * Follows at most one same-host redirect through the guarded fetcher of anointed-seo, keeping this kit's typed result:
 * a blocked, off-host or failed redirect target is a page failure against the original URL, never a clean page.
 * @param {{getOnce: Function}} fetcher The guarded transport.
 * @param {object} answer The answer that carried a Location header.
 * @param {URL} start The URL the crawl started from.
 * @param {string} normalized The normalized URL the crawl started from.
 * @returns {{answer: object, finalUrl: string, failure: object|null}} The followed answer and its final URL, or a failure.
 */
async function followRedirect(fetcher, answer, start, normalized) {
  let finalUrl = normalized;
  if (answer.location !== null && answer.location !== undefined) {
    let target;
    try {
      target = new URL(answer.location, start);
    } catch (error) {
      logWarning("crawl.createGuardedFetch", `The redirect target '${answer.location}' of ${normalized} is not a URL, so the crawler stopped.`, error);
      return { answer, finalUrl: null, failure: failed(normalized, `The redirect target '${answer.location}' is not a URL.`) };
    }
    if (isBlockedAddress(target.hostname)) {
      return { answer, finalUrl: null, failure: failed(normalized, `The redirect goes to the loopback or private host ${target.hostname}, so the crawler stopped.`) };
    }
    if (target.hostname.toLowerCase() !== start.hostname.toLowerCase()) {
      return { answer, finalUrl: null, failure: failed(normalized, `The redirect leaves ${start.hostname} for ${target.hostname}, so the crawler stopped after one hop.`) };
    }
    finalUrl = normalizeUrl(target.href);
    try {
      answer = await fetcher.getOnce(finalUrl);
    } catch (error) {
      logWarning("crawl.createGuardedFetch", `The redirect target ${finalUrl} of ${normalized} failed, so the page is a typed failure.`, error);
      return { answer, finalUrl: null, failure: failed(normalized, `The redirect target failed: ${error.message}`) };
    }
    const problem = seoFailure(answer, target.hostname);
    if (problem !== null) {
      return { answer, finalUrl: null, failure: failed(normalized, problem) };
    }
  }
  return { answer, finalUrl, failure: null };
}

/**
 * Turns a blocked or failed answer of the guarded fetcher of anointed-seo into a page failure message.
 * @param {object} answer The answer of getOnce or getFollowing.
 * @param {string} host The host that was read.
 * @returns {string|null} The message, or null when the answer carries a status.
 */
function seoFailure(answer, host) {
  if (answer.blocked !== null && answer.blocked !== undefined) {
    return `The host ${host} is not a public http or https address, so the crawler will not read it.`;
  }
  if (answer.error !== null && answer.error !== undefined) {
    return answer.error;
  }
  return null;
}

/** A typed failure with no answer. */
function failed(url, failure) {
  return { url, finalUrl: null, statusCode: null, contentType: null, body: "", bytesRead: 0, truncated: false, failure };
}

/** Tells whether a fetch result carries an HTML page. */
function isHtml(page) {
  if (page.failure !== null || page.statusCode === null || page.statusCode < 200 || page.statusCode > 299) {
    return false;
  }
  if (typeof page.contentType === "string" && page.contentType.length > 0) {
    const type = page.contentType.toLowerCase();
    return type.includes("html") || type.includes("xml");
  }
  return page.body.trimStart().startsWith("<");
}

/** Reads one robots.txt line as a key and value, or null when it is not a rule line. */
function parseRobotsLine(raw) {
  const line = raw.split("#")[0].trim();
  if (line === "") {
    return null;
  }
  const colon = line.indexOf(":");
  if (colon <= 0) {
    return null;
  }
  return {
    key: line.slice(0, colon).trim().toLowerCase(),
    value: line.slice(colon + 1).trim(),
  };
}

function recordRobotsRule(rules, key, value) {
  if (key === "disallow" && value.length > 0) {
    rules.push({ allow: false, path: value });
  } else if (key === "allow" && value.length > 0) {
    rules.push({ allow: true, path: value });
  }
}

function robotsMatcher(rules) {
  return (pathAndQuery) => {
    let best = -1;
    let allowed = true;
    for (const rule of rules) {
      if (rule.path.length <= best) {
        continue;
      }
      if (!pathAndQuery.startsWith(rule.path)) {
        continue;
      }
      best = rule.path.length;
      allowed = rule.allow;
    }
    return allowed;
  };
}

/** Tells whether a user-agent value names this crawler or every crawler. */
function matchesAgent(value) {
  return value === "*" || value.toLowerCase().includes(AGENT_NAME);
}

/** Parses the robots.txt rules of the * group and our own group. */
function parseRobots(text) {
  const rules = [];
  let applies = false;
  let inAgentBlock = false;
  let lastLineWasAgent = false;

  for (const raw of text.replaceAll("\r\n", "\n").split("\n")) {
    const parsed = parseRobotsLine(raw);
    if (parsed === null) {
      continue;
    }
    const { key, value } = parsed;
    if (key === "user-agent") {
      if (!lastLineWasAgent) {
        applies = false;
      }
      applies = applies || matchesAgent(value);
      inAgentBlock = true;
      lastLineWasAgent = true;
      continue;
    }

    lastLineWasAgent = false;
    if (!inAgentBlock || !applies) {
      continue;
    }
    recordRobotsRule(rules, key, value);
  }

  return robotsMatcher(rules);
}

function validateMaxPages(maxPages) {
  if (!Number.isInteger(maxPages) || maxPages < 1 || maxPages > MAX_PAGE_CEILING) {
    throw new TypeError(`The page cap must be between 1 and ${MAX_PAGE_CEILING}.`);
  }
}

function validateDelayMs(delayMs) {
  if (!Number.isInteger(delayMs) || delayMs < 0 || delayMs > MAX_DELAY_MS) {
    throw new RangeError(`The delay must be between 0 and ${MAX_DELAY_MS} milliseconds.`);
  }
}

function normalizeNamedPageUrls(start, pageUrls) {
  const namedInput = pageUrls === undefined ? [] : pageUrls;
  if (!Array.isArray(namedInput) || namedInput.some((named) => typeof named !== "string" || named.trim() === "")) {
    throw new TypeError("The pages to audit are a list of URLs, and each one is a non-empty string.");
  }

  const named = [];
  for (const candidate of namedInput) {
    const resolved = resolveLink(start, candidate);
    if (resolved !== null) {
      named.push(resolved);
      continue;
    }
    if (/^https?:\/\//i.test(candidate)) {
      named.push(normalizeUrl(candidate));
    }
  }
  return named;
}

async function loadSitemapUrls(start, origin, fetchOne) {
  const sitemap = await fetchOne(`${origin}/sitemap.xml`);
  if (sitemap.failure !== null || sitemap.body.length === 0) {
    return [];
  }
  try {
    return readSitemapUrls(sitemap.body);
  } catch (error) {
    logWarning("crawl.crawlSite", `The sitemap of ${start} is not a sitemap this crawler can read, so it left it out.`, error);
    return [];
  }
}

async function loadRobotsMatcher(origin, fetchOne) {
  const robots = await fetchOne(`${origin}/robots.txt`);
  if (robots.failure === null && robots.body.length > 0) {
    return parseRobots(robots.body);
  }
  return () => true;
}

function enqueueLinks(document, url, enqueue) {
  for (const element of document.allElements) {
    if (element.tagName !== "a") {
      continue;
    }
    const href = element.getAttribute("href");
    if (href === null) {
      continue;
    }
    const link = resolveLink(url, href);
    if (link !== null) {
      enqueue(link);
    }
  }
}

async function waitBeforeNextPage(pages, delayMs, sleep) {
  if (pages.length > 0 && delayMs > 0) {
    await sleep(delayMs);
  }
}

/**
 * Crawls one site: the start page, the pages the caller names, the same-host pages of the sitemap and every same-host
 * link in document order, breadth first, up to the page cap.
 * @param {string} startUrl The absolute http or https URL to start from.
 * @param {{maxPages?: number, respectRobots?: boolean, useSitemap?: boolean, pageUrls?: string[], delayMs?: number, sleep?: Function, fetcher?: Function}} [options] How far to crawl.
 * @returns {Promise<{pages: object[], pagesSkippedByCap: number, pagesSkippedByRobots: number}>} The pages and the skip counts.
 */
export async function crawlSite(startUrl, options = {}) {
  const maxPages = options.maxPages === undefined ? DEFAULT_MAX_PAGES : options.maxPages;
  validateMaxPages(maxPages);

  const delayMs = options.delayMs === undefined ? DEFAULT_DELAY_MS : options.delayMs;
  validateDelayMs(delayMs);

  const sleep = options.sleep === undefined ? sleepMs : options.sleep;
  const fetchOne = options.fetcher === undefined ? createGuardedFetch() : options.fetcher;
  const start = normalizeUrl(startUrl);
  const origin = new URL(start).origin;

  const named = normalizeNamedPageUrls(start, options.pageUrls);
  const sitemapUrls = (options.useSitemap === true || options.useSitemap === undefined)
    ? await loadSitemapUrls(start, origin, fetchOne)
    : [];
  // The planner of anointed-seo (#850) keeps same-origin pages only, one of each, in the order they were read, and cuts
  // the plan at the page cap.
  const plan = planCrawl(start, [start, ...named, ...sitemapUrls], maxPages);

  const queue = [];
  const queued = new Set();
  const enqueue = (url) => {
    if (!queued.has(url)) {
      queued.add(url);
      queue.push(url);
    }
  };
  for (const planned of plan.urls) {
    enqueue(planned);
  }

  const isAllowed = options.respectRobots === false ? () => true : await loadRobotsMatcher(origin, fetchOne);

  const pages = [];
  const visited = new Set();
  let pagesSkippedByCap = plan.skippedByCap;
  let pagesSkippedByRobots = 0;

  const processQueue = async () => {
    while (queue.length > 0) {
      const url = queue.shift();
      if (visited.has(url)) {
        continue;
      }
      visited.add(url);

      const uri = new URL(url);
      if (!isAllowed(`${uri.pathname}${uri.search}`)) {
        pagesSkippedByRobots++;
        continue;
      }
      if (pages.length >= maxPages) {
        pagesSkippedByCap += queue.length + 1;
        break;
      }

      await waitBeforeNextPage(pages, delayMs, sleep);

      const page = await fetchOne(url);
      pages.push(page);
      if (!isHtml(page) || page.body.length === 0) {
        continue;
      }

      enqueueLinks(parseHtml(page.body), url, enqueue);
    }
  };

  await processQueue();

  return { pages, pagesSkippedByCap, pagesSkippedByRobots };
}

function pageResult(page, failure, findings) {
  return {
    url: page.url,
    finalUrl: page.finalUrl,
    statusCode: page.statusCode,
    contentType: page.contentType,
    bytesRead: page.bytesRead,
    truncated: page.truncated,
    failure,
    findings,
  };
}

function nonHtmlPageResult(page) {
  return pageResult(page, page.failure ?? "The page is not HTML, so no rule could read it.", []);
}

function truncatedPageFinding(pageUrl) {
  return {
    ruleId: "page-truncated",
    status: A11yStatus.NeedsReview,
    impact: A11yImpact.Minor,
    pageUrl,
    path: "html > body",
    snippet: "&lt;body&gt;",
    message: "The page was longer than the byte cap, so the rules read only its first part. Raise the byte cap to check the rest.",
    line: 1,
    column: 1,
    source: A11ySource.Native,
  };
}

function htmlPageResult(page, findings) {
  return pageResult(page, null, findings);
}

/**
 * Runs a whole site audit: crawl, then the page rules on every page, the site rules over the site and one result.
 * @param {string} startUrl The absolute http or https URL to start from.
 * @param {{maxPages?: number, respectRobots?: boolean, useSitemap?: boolean, pageUrls?: string[], fetcher?: Function, axeImports?: object[]}} [options] The crawl and the axe import.
 * @returns {Promise<object>} The site result, in the shape the report writes.
 */
export async function auditSite(startUrl, options = {}) {
  const crawl = await crawlSite(startUrl, options);
  const imports = options.axeImports === undefined ? [] : options.axeImports;

  if (!Array.isArray(imports)) {
    throw new TypeError("The axe imports are a list of axe page results.");
  }

  const results = [];
  const parsedForSite = [];
  const siteFindings = [];

  for (const page of crawl.pages) {
    if (!isHtml(page)) {
      results.push(nonHtmlPageResult(page));
      continue;
    }

    const context = { pageUrl: page.finalUrl ?? page.url, truncated: page.truncated };
    const findings = evaluatePage(page.body, context);
    results.push(htmlPageResult(page, findings));
    parsedForSite.push({ context, html: page.body });

    if (page.truncated) {
      siteFindings.push(truncatedPageFinding(context.pageUrl));
    }
  }

  if (parsedForSite.length > 0) {
    siteFindings.push(...evaluateSite(parsedForSite));
  }

  const all = [...results.flatMap((page) => page.findings), ...siteFindings];
  const site = {
    siteUrl: startUrl,
    pagesAudited: results.length,
    pagesFailed: results.filter((page) => page.failure !== null).length,
    pagesSkippedByCap: crawl.pagesSkippedByCap,
    pagesSkippedByRobots: crawl.pagesSkippedByRobots,
    needsReviewCount: all.filter((finding) => finding.status === A11yStatus.NeedsReview).length,
    failedByImpact: failedByImpact(all),
    pages: results,
    siteFindings,
    importedRules: [],
  };

  if (imports.length > 0) {
    return mergeAxeResults(site, imports);
  }
  return site;
}
