// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The planned crawl of #851: it collects the pages a site owner asked for, from a sitemap or an explicit list, through
 * the shared guarded fetcher, obeys robots.txt, stays on the site host, stops at the page cap and keeps one read per
 * exact URL. It never follows a link in a page body, so two runs read the same pages in the same order and give the
 * same report.
 */

import { createGuardedFetch, isBlockedAddress, isHtmlPage, normalizeUrl } from "./crawl.js";
import { A11yImpact, A11ySource, A11yStatus } from "./model.js";
import { A11yFinding } from "./model.js";
import { allowAllRobots, disallowAllRobots, parseRobots } from "./robots.js";
import { logWarning } from "./log.js";

/** The default page cap of a planned crawl. */
export const DEFAULT_SITE_PAGES = 25;

/** The largest page cap a planned crawl accepts. */
export const MAX_SITE_PAGES = 500;

/** The largest number of page requests in flight at once. */
export const MAX_CONCURRENCY = 16;

/** The largest pause between two requests, in milliseconds. */
export const MAX_DELAY_MS = 60000;

/** The finding ids the crawler itself reports, which are not WCAG rules. */
export const CRAWLER_FINDING_IDS = Object.freeze({
  ForeignHost: "foreign-host",
  PageNotHtml: "page.not-html",
  PageFailed: "page.failed",
  PageTruncated: "page.truncated",
  RobotsDisallowed: "robots.disallowed",
  RobotsUnavailable: "robots.unavailable",
});

/**
 * Collects the pages of a planned crawl.
 * @param {string} startUrl The absolute http or https site URL.
 * @param {object} options The crawl options, with the same names and ranges as the .NET A11yCrawlOptions.
 * @returns {Promise<{pages: object[], pagesSkippedByCap: number, pagesSkippedByRobots: number, siteFindings: A11yFinding[]}>} The pages in plan order and the crawler findings.
 */
export async function crawlPlanned(startUrl, options = {}) {
  const settings = validateOptions(startUrl, options);
  const start = normalizeUrl(startUrl);
  const startUri = new URL(start);
  const origin = startUri.origin;
  const siteFindings = [];

  const fetchOne = settings.fetcher ?? createGuardedFetch({
    maxBytes: settings.maxPageBytes,
    timeoutMs: settings.timeoutSeconds * 1000,
    userAgent: settings.userAgent,
    maxRedirects: settings.maxRedirects,
    allowPrivateHosts: settings.allowPrivateHosts,
    resolveHost: settings.resolveHost,
    read: settings.fetchImpl,
  });

  const robots = await readRobots(fetchOne, settings, origin, siteFindings);
  const candidates = await readCandidates(fetchOne, settings, siteFindings);
  const plan = planPages(candidates, startUri, settings.maxPages, siteFindings);

  const audited = [];
  let pagesSkippedByRobots = 0;
  for (const url of plan.planned) {
    const uri = new URL(url);
    if (!robots.isAllowed(`${uri.pathname}${uri.search}`)) {
      pagesSkippedByRobots += 1;
      siteFindings.push(crawlerFinding(
        CRAWLER_FINDING_IDS.RobotsDisallowed,
        A11yStatus.NeedsReview,
        A11yImpact.Minor,
        url,
        "The robot rule file of the site keeps this page out of the check.",
      ));
      continue;
    }
    audited.push(url);
  }

  const pages = await fetchPages(fetchOne, settings, audited);
  return { pages, pagesSkippedByCap: plan.skippedByCap, pagesSkippedByRobots, siteFindings };
}

/**
 * Checks every option before the first request, so no bad value is clamped and no default is put in its place.
 * @param {string} startUrl The site URL.
 * @param {object} options The crawl options.
 * @returns {object} The settings, with the defaults filled in.
 * @throws {TypeError} The site URL or the source is not usable, or a URL list is missing.
 * @throws {RangeError} A number is outside its range.
 */
function validateOptions(startUrl, options) {
  if (typeof startUrl !== "string" || startUrl.trim() === "") {
    throw new TypeError("A crawl needs the site URL.");
  }
  let start;
  try {
    start = new URL(startUrl.trim());
  } catch (error) {
    throw new TypeError(`The site URL '${startUrl}' is not an absolute URL.`);
  }
  if (start.protocol !== "http:" && start.protocol !== "https:") {
    throw new TypeError(`The site URL '${startUrl}' is not http or https.`);
  }

  const sourceKind = options.sourceKind;
  if (sourceKind !== "sitemap" && sourceKind !== "list") {
    throw new TypeError("A crawl needs a sourceKind of \"sitemap\" or \"list\".");
  }

  const maxPages = intOption(options.maxPages, DEFAULT_SITE_PAGES, "maxPages", 1, MAX_SITE_PAGES);
  const concurrency = intOption(options.concurrency, 4, "concurrency", 1, MAX_CONCURRENCY);
  const delayBetweenRequestsMs = intOption(options.delayBetweenRequestsMs, 0, "delayBetweenRequestsMs", 0, MAX_DELAY_MS);
  const maxPageBytes = intOption(options.maxPageBytes, 2000000, "maxPageBytes", 1, Number.MAX_SAFE_INTEGER);
  const maxRedirects = intOption(options.maxRedirects, 5, "maxRedirects", 0, 10);
  const timeoutSeconds = intOption(options.timeoutSeconds, 20, "timeoutSeconds", 1, 120);
  const userAgent = options.userAgent ?? "anointed-a11y-audit/1.0 (+https://github.com/AnointedAutomation/AnointedAutomation)";
  if (typeof userAgent !== "string" || userAgent.trim() === "") {
    throw new TypeError("A crawl needs a userAgent that names it.");
  }

  let sitemapUrl = null;
  let urls = null;
  if (sourceKind === "sitemap") {
    if (options.urls !== undefined) {
      throw new TypeError("A sitemap crawl reads sitemapUrl, so urls must be left empty.");
    }
    sitemapUrl = validateHttpUrl(options.sitemapUrl, "sitemapUrl");
    if (new URL(sitemapUrl).hostname.toLowerCase() !== start.hostname.toLowerCase()) {
      throw new TypeError(`The sitemap URL must be on the site host ${start.hostname}.`);
    }
  } else {
    if (options.sitemapUrl !== undefined) {
      throw new TypeError("A list crawl reads urls, so sitemapUrl must be left empty.");
    }
    if (!Array.isArray(options.urls) || options.urls.length === 0) {
      throw new TypeError("A list crawl needs urls with at least one page URL.");
    }
    urls = [...options.urls];
    for (const url of urls) {
      validateHttpUrl(url, "urls");
    }
  }

  return {
    sourceKind,
    sitemapUrl,
    urls,
    maxPages,
    concurrency,
    delayBetweenRequestsMs,
    maxPageBytes,
    maxRedirects,
    timeoutSeconds,
    respectRobots: options.respectRobots !== false,
    allowPrivateHosts: options.allowPrivateHosts === true,
    userAgent,
    fetcher: options.fetcher ?? null,
    fetchImpl: options.fetchImpl,
    resolveHost: options.resolveHost ?? null,
  };
}

/**
 * Reads one whole-number option, or its default, and refuses a value outside its range.
 * @param {*} value The value the caller gave.
 * @param {number} fallback The default.
 * @param {string} name The option name, for the error.
 * @param {number} min The smallest allowed value.
 * @param {number} max The largest allowed value.
 * @returns {number} The value.
 * @throws {RangeError} The value is not a whole number in range.
 */
function intOption(value, fallback, name, min, max) {
  if (value === undefined) {
    return fallback;
  }
  if (!Number.isInteger(value) || value < min || value > max) {
    throw new RangeError(`The ${name} must be a whole number from ${min} to ${max}.`);
  }
  return value;
}

/**
 * Checks that a value is an absolute http or https URL.
 * @param {*} value The value to check.
 * @param {string} name The option name, for the error.
 * @returns {string} The URL.
 * @throws {TypeError} The value is not an absolute http or https URL.
 */
function validateHttpUrl(value, name) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`Every ${name} value must be an absolute http or https URL.`);
  }
  let url;
  try {
    url = new URL(value.trim());
  } catch (error) {
    throw new TypeError(`The ${name} '${value}' is not an absolute http or https URL.`);
  }
  if (url.protocol !== "http:" && url.protocol !== "https:") {
    throw new TypeError(`The ${name} '${value}' is not http or https.`);
  }
  return url.href;
}

/**
 * Reads robots.txt once, and turns an unreadable file into a full disallow, as RFC 9309 says to.
 * @param {Function} fetchOne The guarded fetcher.
 * @param {object} settings The crawl settings.
 * @param {string} origin The site origin.
 * @param {A11yFinding[]} siteFindings The findings to add to.
 * @returns {Promise<{isAllowed: (path: string) => boolean}>} The rules of the site.
 */
async function readRobots(fetchOne, settings, origin, siteFindings) {
  if (!settings.respectRobots) {
    return allowAllRobots();
  }

  const robotsUrl = `${origin}/robots.txt`;
  const answer = await fetchOne(robotsUrl);
  const unavailable = (answer.failure !== null && (answer.statusCode === null || answer.statusCode >= 500))
    || (answer.statusCode !== null && answer.statusCode >= 500);
  if (unavailable) {
    logWarning(
      "crawler.readRobots",
      `robots.txt could not be read for ${origin}, so no page is read: ${answer.failure}`,
    );
    siteFindings.push(crawlerFinding(
      CRAWLER_FINDING_IDS.RobotsUnavailable,
      A11yStatus.NeedsReview,
      A11yImpact.Serious,
      robotsUrl,
      "The robot rule file could not be read, so no page was checked. RFC 9309 treats an unreachable robots.txt as a full disallow.",
    ));
    return disallowAllRobots();
  }

  return parseRobots(answer.body, productToken(settings.userAgent));
}

/**
 * Reads the page URLs a sitemap names, or the list the caller gave, in order.
 * @param {Function} fetchOne The guarded fetcher.
 * @param {object} settings The crawl settings.
 * @param {A11yFinding[]} siteFindings The findings to add to.
 * @returns {Promise<string[]>} The candidate URLs.
 */
async function readCandidates(fetchOne, settings, siteFindings) {
  if (settings.sourceKind === "list") {
    return settings.urls === null ? [] : settings.urls;
  }

  const sitemapUrl = settings.sitemapUrl ?? "";
  const sitemap = await fetchOne(sitemapUrl);
  if (sitemap.failure !== null) {
    logWarning("crawler.readCandidates", `The sitemap ${sitemapUrl} failed: ${sitemap.failure}`);
    siteFindings.push(crawlerFinding(
      CRAWLER_FINDING_IDS.PageFailed,
      A11yStatus.Failed,
      A11yImpact.Serious,
      sitemapUrl,
      `The sitemap could not be read, so no page was found to check: ${sitemap.failure}`,
    ));
    return [];
  }

  return sitemapLocations(sitemap.body);
}

/**
 * Turns the candidates into the plan: one entry per exact URL, in order, never leaving the site host and never past
 * the page cap.
 * @param {string[]} candidates The URLs the sitemap or the caller named.
 * @param {URL} startUri The site URL.
 * @param {number} maxPages The page cap.
 * @param {A11yFinding[]} siteFindings The findings to add to.
 * @returns {{planned: string[], skippedByCap: number}} The plan and the count the cap left out.
 */
function planPages(candidates, startUri, maxPages, siteFindings) {
  const planned = [];
  const seen = new Set();
  let skippedByCap = 0;

  for (const candidate of candidates) {
    let url;
    try {
      url = normalizeUrl(candidate);
    } catch (error) {
      logWarning("crawler.planPages", `The page URL '${candidate}' is not an absolute http or https URL, so the crawl left it out.`, error);
      continue;
    }

    const page = new URL(url);
    const isPrivate = isBlockedAddress(page.hostname);
    if (!isPrivate && page.hostname.toLowerCase() !== startUri.hostname.toLowerCase()) {
      siteFindings.push(crawlerFinding(
        CRAWLER_FINDING_IDS.ForeignHost,
        A11yStatus.NeedsReview,
        A11yImpact.Minor,
        url,
        "The page address is on another host, so the crawl did not read it.",
      ));
      continue;
    }

    if (seen.has(url)) {
      continue;
    }
    seen.add(url);
    if (planned.length >= maxPages) {
      skippedByCap += 1;
      continue;
    }
    planned.push(url);
  }

  return { planned, skippedByCap };
}

/**
 * Reads every planned page: at once up to the concurrency, or one at a time with the delay between them. The answers
 * keep plan order, so the completion order cannot change the report.
 * @param {Function} fetchOne The guarded fetcher.
 * @param {object} settings The crawl settings.
 * @param {string[]} urls The planned URLs.
 * @returns {Promise<object[]>} One answer per URL, in plan order.
 */
async function fetchPages(fetchOne, settings, urls) {
  const pages = new Array(urls.length);
  if (urls.length === 0) {
    return pages;
  }

  if (settings.delayBetweenRequestsMs > 0) {
    for (let index = 0; index < urls.length; index += 1) {
      pages[index] = await fetchOne(urls[index]);
      if (index + 1 < urls.length) {
        await new Promise((resolve) => setTimeout(resolve, settings.delayBetweenRequestsMs));
      }
    }
    return pages;
  }

  let next = 0;
  const workers = [];
  const count = Math.min(settings.concurrency, urls.length);
  for (let worker = 0; worker < count; worker += 1) {
    workers.push((async () => {
      while (next < urls.length) {
        const index = next;
        next += 1;
        pages[index] = await fetchOne(urls[index]);
      }
    })());
  }
  await Promise.all(workers);
  return pages;
}

/**
 * Reads the URLs a sitemap names, in document order.
 * @param {string} xml The sitemap text.
 * @returns {string[]} The locations.
 */
function sitemapLocations(xml) {
  const locations = [];
  for (const match of xml.matchAll(/<loc>([^<]+)<\/loc>/gi)) {
    const location = decodeEntities(match[1].trim());
    if (location !== "") {
      locations.push(location);
    }
  }
  return locations;
}

/**
 * Decodes the five entities XML text uses, so a sitemap URL with an ampersand reads as the URL it names.
 * @param {string} value The text to decode.
 * @returns {string} The decoded text.
 */
function decodeEntities(value) {
  return value
    .replaceAll("&lt;", "<")
    .replaceAll("&gt;", ">")
    .replaceAll("&quot;", "\"")
    .replaceAll("&apos;", "'")
    .replaceAll("&amp;", "&");
}

/**
 * Reads the product token of a user agent, which is the part before the first space, slash or bracket.
 * @param {string} userAgent The user agent.
 * @returns {string} The product token, lower case.
 */
function productToken(userAgent) {
  const trimmed = userAgent.trim();
  const end = trimmed.search(/[ /(]/);
  const token = end < 0 ? trimmed : trimmed.slice(0, end);
  return token === "" ? "anointed-a11y-audit" : token.toLowerCase();
}

/**
 * Builds a crawler finding, which is not a WCAG rule and carries no selector of a page element.
 * @param {string} ruleId The crawler finding id.
 * @param {number} status One of A11yStatus.
 * @param {number} impact One of A11yImpact.
 * @param {string} url The URL it concerns.
 * @param {string} message Plain-language explanation and fix.
 * @returns {A11yFinding} The finding.
 */
export function crawlerFinding(ruleId, status, impact, url, message) {
  return new A11yFinding(ruleId, status, impact, url, "site", "<site>", message, 1, 1, A11ySource.Native);
}
