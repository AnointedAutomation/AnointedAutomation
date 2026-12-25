// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Guarded fetching, sitemap URL reading and crawl planning, so every Anointed Automation package reuses the one
// SSRF-guarded implementation instead of copying it.

import { DEFAULT_USER_AGENT, ipBytes, isBlockedAddress, isBlockedHostName, resolutionFailure } from "./host-guard.js";
import { readLocs, sitemapRoot, xmlFailure } from "./link-integrity.js";
import { logError, logWarning } from "./log.js";

const REDIRECT_STATUSES = new Set([301, 302, 303, 307, 308]);

/** The most pages one crawl plan may hold, whatever the caller asks for. */
export const HARD_PAGE_CEILING = 500;

/** Reads one option and throws a TypeError naming it when it is missing. */
function required(options, name) {
  const value = options[name];
  if (value === undefined || value === null) {
    throw new TypeError(`createGuardedFetcher() needs ${name}.`);
  }
  return value;
}

/** Reads a whole number option and throws naming it when the value is out of range. */
function requiredInteger(options, name, minimum, maximum) {
  const value = required(options, name);
  if (!Number.isInteger(value) || value < minimum || (maximum !== null && value > maximum)) {
    const range = maximum === null ? `${minimum} or more` : `from ${minimum} to ${maximum}`;
    throw new RangeError(`createGuardedFetcher() ${name} must be a whole number ${range}.`);
  }
  return value;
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
    logWarning("crawling.blockedTarget", `The address ${url} could not be parsed, so it is refused.`, error);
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
  return resolveHostBlocked(url, host, settings);
}

/** Resolves one host and reports it blocked when any answer is private or it cannot resolve. */
async function resolveHostBlocked(url, host, settings) {
  let addresses;
  try {
    addresses = await settings.resolveHost(host);
  } catch (error) {
    logWarning("crawling.blockedTarget", `The host ${host} for ${url} could not be resolved, so the target is refused.`, error);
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
  return readCappedStream(stream, maxBytes);
}

/** Reads at most maxBytes from a response stream, truncating it and reporting whether more bytes were available. */
async function readCappedStream(stream, maxBytes) {
  const reader = stream.getReader();
  const decoder = new TextDecoder();
  let bytes = 0;
  let text = "";
  let truncated = false;
  try {
    while (bytes < maxBytes && !truncated) {
      const { done, value } = await reader.read();
      if (done) {
        break;
      }
      const chunk = value instanceof Uint8Array ? value : new Uint8Array(value);
      const remaining = maxBytes - bytes;
      if (chunk.length > remaining) {
        text += decoder.decode(chunk.subarray(0, remaining), { stream: true });
        bytes += remaining;
        truncated = true;
      } else {
        text += decoder.decode(chunk, { stream: true });
        bytes += chunk.length;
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
    await cancelReader(reader);
  }
}

/** Cancels a response stream, logging a failure because the stream is left to be released. */
async function cancelReader(reader) {
  try {
    await reader.cancel();
  } catch (error) {
    logWarning("crawling.readCapped", "The response stream could not be cancelled after reading, so it is left to be released.", error);
    // The stream was already released.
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

/** The timeout signal for one request, or undefined when the runtime has no AbortSignal.timeout. */
function signalFor(timeoutMs) {
  if (typeof AbortSignal === "undefined" || typeof AbortSignal.timeout !== "function") {
    return undefined;
  }
  return AbortSignal.timeout(timeoutMs);
}

/**
 * One run of the guarded fetcher. Every option is required:
 * `maxBytes` (whole number, 1 or more), `maxRedirects` (0 or more), `timeoutMs` (whole number, 1 or more),
 * `allowPrivateHosts` (boolean), `userAgent` (text), `resolveHost` (function) and `fetchImpl` (function).
 *
 * Answers are cached per URL, Accept value and byte cap, so a page and its link check share one request and a small
 * cap never hands its cut body to a caller that asked for more. A redirect hop or a failed request is not kept, so a
 * self-redirect still makes a new request and the cap counts real ones.
 *
 * @returns {{get: Function, getOnce: Function, getFollowing: Function, getMany: Function, isBlocked: Function}}
 */
export function createGuardedFetcher(options) {
  if (!options || typeof options !== "object") {
    throw new TypeError("createGuardedFetcher() needs an options object.");
  }
  const settings = {
    maxBytes: requiredInteger(options, "maxBytes", 1, null),
    maxRedirects: requiredInteger(options, "maxRedirects", 0, null),
    timeoutMs: requiredInteger(options, "timeoutMs", 1, null),
    allowPrivateHosts: required(options, "allowPrivateHosts"),
    userAgent: required(options, "userAgent"),
    resolveHost: required(options, "resolveHost"),
  };
  const fetchImpl = required(options, "fetchImpl");
  if (typeof settings.allowPrivateHosts !== "boolean") {
    throw new TypeError("createGuardedFetcher() allowPrivateHosts must be true or false.");
  }
  if (typeof settings.userAgent !== "string") {
    throw new TypeError("createGuardedFetcher() userAgent must be text.");
  }
  if (typeof settings.resolveHost !== "function") {
    throw new TypeError("createGuardedFetcher() resolveHost must be a function.");
  }
  if (typeof fetchImpl !== "function") {
    throw new TypeError("createGuardedFetcher() fetchImpl must be a function.");
  }

  const cache = new Map();

  /** The request init for one call: the Accept value, the User-Agent and the timeout signal. */
  function initFor(accept) {
    const headers = {};
    if (settings.userAgent !== "") {
      headers["user-agent"] = settings.userAgent;
    }
    if (accept) {
      headers.accept = accept;
    }
    const init = { headers, redirect: "manual" };
    const signal = signalFor(settings.timeoutMs);
    if (signal !== undefined) {
      init.signal = signal;
    }
    return init;
  }

  /**
   * Sends one GET and returns the answer, following redirects itself so every target can be checked before it is
   * requested. A refused target is reported as blocked instead of being fetched.
   */
  async function get(url, accept = null, maxBytes = settings.maxBytes) {
    let current = url;
    for (let hop = 0; hop <= settings.maxRedirects; hop += 1) {
      const blocked = await blockedTarget(current, settings);
      if (blocked) {
        return emptyAnswer(blocked.url, blocked.reason, blocked.resolutionFailed === true);
      }
      const fetched = await fetchSafe(current, accept, initFor, fetchImpl);
      if (fetched.error) {
        return emptyAnswer(null, `The request to ${current} failed: ${fetched.error.message}`);
      }
      const response = fetched.response;
      if (REDIRECT_STATUSES.has(response.status)) {
        const location = response.headers.get("location");
        if (location) {
          const redirect = resolveRedirectUrl(current, location);
          if (redirect.error) {
            await cancelBody(response, current);
            return emptyAnswer(null, `The redirect from ${current} to ${location} is not a valid address: ${redirect.error.message}`);
          }
          await cancelBody(response, current);
          current = redirect.url;
          continue;
        }
      }
      return await readResponseBody(response, maxBytes, current);
    }
    return emptyAnswer(null, `More than ${settings.maxRedirects} redirects were followed from ${url}.`);
  }

  /** Sends one request, returning the response or the error so the caller can build an empty answer. */
  async function fetchSafe(current, accept, initForFn, fetchImplFn) {
    try {
      const response = await fetchImplFn(current, initForFn(accept));
      return { response, error: null };
    } catch (error) {
      logWarning("crawling.get", `The request to ${current} failed, so an empty answer is returned.`, error);
      return { response: null, error };
    }
  }

  /** Resolves a redirect Location against its request URL, reporting an invalid address instead of throwing. */
  function resolveRedirectUrl(current, location) {
    try {
      return { url: new URL(location, current).href, error: null };
    } catch (error) {
      logWarning("crawling.get", `The redirect from ${current} to ${location} is not a valid address, so an empty answer is returned.`, error);
      return { url: null, error };
    }
  }

  /** Cancels a redirect response body, logging a failure because the body is left to be released. */
  async function cancelBody(response, current) {
    try {
      await response.body?.cancel();
    } catch (error) {
      logWarning("crawling.get", `The redirect body from ${current} could not be cancelled, so it is left to be released.`, error);
      // The redirect body was already released.
    }
  }

  /** Reads and caps a response body into the shape get() returns, or an empty answer when reading fails. */
  async function readResponseBody(response, maxBytes, current) {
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
      logWarning("crawling.get", `The answer from ${current} could not be read, so an empty answer is returned.`, error);
      return emptyAnswer(null, `The answer from ${current} could not be read: ${error.message}`);
    }
  }

  /**
   * Sends one GET and returns the answer without following a redirect, so the caller sees the 3xx and its Location.
   * The host guard runs first and the body is capped exactly like get(). The answer is cached for this run; a redirect
   * answer is dropped from the cache, so a following request goes to the network again.
   */
  async function sendOnce(url, accept, maxBytes) {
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
      response = await fetchImpl(url, initFor(accept));
    } catch (error) {
      logWarning("crawling.sendOnce", `The request to ${url} failed, so a failed answer is returned.`, error);
      return failedOnce(`The request to ${url} failed: ${error.message}`);
    }
    const statusCode = response.status;
    const redirect = await resolveSendOnceRedirect(url, response);
    if (redirect.invalid) {
      return failedOnce(`The redirect from ${url} to ${redirect.header} is not a valid address: ${redirect.error.message}`);
    }
    const location = redirect.location;
    let body = null;
    if (statusCode === 200) {
      try {
        body = (await readCapped(response, maxBytes)).text;
      } catch (error) {
        logWarning("crawling.sendOnce", `The answer from ${url} could not be read, so a failed answer is returned.`, error);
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

  /** Reads a redirect Location for sendOnce, cancelling the redirect body and reporting an invalid address. */
  async function resolveSendOnceRedirect(url, response) {
    const statusCode = response.status;
    if (!REDIRECT_STATUSES.has(statusCode)) {
      return { location: null, invalid: false, error: null, header: null };
    }
    const header = response.headers.get("location");
    let location = null;
    let invalid = false;
    let error = null;
    if (header) {
      try {
        location = new URL(header, url).href;
      } catch (err) {
        logWarning("crawling.sendOnce", `The redirect from ${url} to ${header} is not a valid address, so a failed answer is returned.`, err);
        invalid = true;
        error = err;
      }
    }
    try {
      await response.body?.cancel();
    } catch (err) {
      logWarning("crawling.sendOnce", `The redirect body from ${url} could not be cancelled, so it is left to be released.`, err);
      // The redirect body was already released.
    }
    return { location, invalid, error, header };
  }

  async function getOnce(url, accept = null, maxBytes = settings.maxBytes) {
    // The key holds the byte cap as well, because the body depends on it: a link check with a small cap must not
    // hand its cut body to a later caller that asked for more.
    const key = `${accept ?? ""}\n${maxBytes}\n${url}`;
    let pending = cache.get(key);
    if (pending === undefined) {
      pending = sendOnce(url, accept, maxBytes);
      cache.set(key, pending);
    }
    const answer = await pending;
    if (answer.location || answer.error) {
      // A redirect hop is asked for again, so a self-redirect still makes a new request and the cap counts real ones.
      // A failed request is not kept either, because the next caller deserves a real attempt. Only this caller's own
      // entry is removed, so a newer healthy entry another caller added under the same key is left alone.
      if (cache.get(key) === pending) {
        cache.delete(key);
      }
    }
    return answer;
  }

  /** Follows redirects through the one-hop cache, so a URL both the link step and the page crawl need is read once. */
  async function getFollowing(url, accept = null, maxBytes = settings.maxBytes) {
    let current = url;
    const limit = Math.max(0, settings.maxRedirects);
    for (let index = 0; index <= limit; index += 1) {
      const answer = await getOnce(current, accept, maxBytes);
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

  /** Requests many URLs with at most `concurrency` in flight, and returns the answers in the order the URLs were given. */
  async function getMany(urls, concurrency) {
    if (!Array.isArray(urls)) {
      throw new TypeError("getMany() needs the URLs as an array.");
    }
    if (!Number.isInteger(concurrency) || concurrency < 1 || concurrency > 16) {
      throw new RangeError("getMany() concurrency must be a whole number from 1 to 16.");
    }
    const answers = new Array(urls.length);
    let next = 0;
    const worker = async () => {
      for (;;) {
        const index = next;
        next += 1;
        if (index >= urls.length) {
          return;
        }
        answers[index] = await get(urls[index]);
      }
    };
    await Promise.all(Array.from({ length: Math.min(concurrency, urls.length) }, () => worker()));
    return answers;
  }

  /** The host guard's answer for a target, without making a request: null when it may be fetched. */
  function isBlocked(url) {
    return blockedTarget(url, settings);
  }

  return { get, getOnce, getFollowing, getMany, isBlocked };
}

/**
 * Reads the URLs a sitemap document names: the `<loc>` values of a `<urlset>` in document order, or the child sitemap
 * URLs of a `<sitemapindex>`. Each value is trimmed, and a duplicate is dropped after its first appearance.
 *
 * @param {string} xml The sitemap body.
 * @returns {string[]}
 */
export function readSitemapUrls(xml) {
  if (typeof xml !== "string") {
    throw new TypeError("readSitemapUrls() needs the sitemap body as text.");
  }
  const failure = xmlFailure(xml);
  if (failure !== null) {
    throw new TypeError(`readSitemapUrls() needs a well-formed sitemap: ${failure}.`);
  }
  const root = sitemapRoot(xml);
  if (root !== "urlset" && root !== "sitemapindex") {
    throw new TypeError("readSitemapUrls() needs a <urlset> or <sitemapindex> document.");
  }
  return [...new Set(readLocs(xml, root === "sitemapindex" ? "sitemap" : "url"))];
}

/**
 * Plans a crawl: same-origin URLs only (scheme, host and port of the site), each URL once, in the order they were
 * given, cut at the page cap. The cap has a hard ceiling, so no caller can plan an unbounded crawl.
 *
 * @param {string} siteUrl Absolute http or https site URL.
 * @param {string[]} candidates The URLs to consider, in the order they were read.
 * @param {number} maxPages How many pages to plan, from 1 to HARD_PAGE_CEILING.
 * @returns {{urls: string[], foreignHostUrls: string[], skippedByCap: number}}
 */
export function planCrawl(siteUrl, candidates, maxPages) {
  if (typeof siteUrl !== "string") {
    throw new TypeError("planCrawl() needs siteUrl.");
  }
  if (!Array.isArray(candidates)) {
    throw new TypeError("planCrawl() needs the candidate URLs as an array.");
  }
  if (!Number.isInteger(maxPages) || maxPages < 1 || maxPages > HARD_PAGE_CEILING) {
    throw new RangeError(`planCrawl() maxPages must be a whole number from 1 to ${HARD_PAGE_CEILING}.`);
  }
  const site = parseSiteUrl(siteUrl);
  const urls = [];
  const foreignHostUrls = [];
  const seen = new Set();
  const seenForeign = new Set();
  for (const candidate of candidates) {
    if (isSameOrigin(candidate, site)) {
      if (!seen.has(candidate)) {
        seen.add(candidate);
        urls.push(candidate);
      }
    } else if (!seenForeign.has(candidate)) {
      seenForeign.add(candidate);
      foreignHostUrls.push(candidate);
    }
  }
  const planned = urls.slice(0, maxPages);
  return { urls: planned, foreignHostUrls, skippedByCap: urls.length - planned.length };
}

/** Parses and validates the site URL of planCrawl, throwing a TypeError naming the problem otherwise. */
function parseSiteUrl(siteUrl) {
  let site;
  try {
    site = new URL(siteUrl);
  } catch (error) {
    logError("crawling.planCrawl", `The siteUrl ${siteUrl} is not an absolute URL, so the plan stops.`, error);
    throw new TypeError(`planCrawl() needs an absolute http or https siteUrl: ${error.message}`, { cause: error });
  }
  if (site.protocol !== "http:" && site.protocol !== "https:") {
    throw new TypeError("planCrawl() needs an absolute http or https siteUrl.");
  }
  return site;
}

/** True when a candidate parses and shares the site's protocol and host. */
function isSameOrigin(candidate, site) {
  if (!URL.canParse(candidate)) {
    return false;
  }
  const target = new URL(candidate);
  return target.protocol === site.protocol && target.host === site.host;
}
