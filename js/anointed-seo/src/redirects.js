// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";

/** Permanent redirect statuses. */
export const RedirectStatus = Object.freeze({
  None: 0,
  MovedPermanently: 301,
  PermanentRedirect: 308,
});

/** What to do with a trailing slash on a path. */
export const TrailingSlashMode = Object.freeze({
  None: "none",
  Keep: "keep",
  Add: "add",
  Remove: "remove",
});

/** Default canonical rules: lowercase host, no tracking parameters, fragment removed. */
export const CANONICAL_DEFAULTS = Object.freeze({
  trailingSlash: TrailingSlashMode.Remove,
  lowercaseHost: true,
  lowercasePath: false,
  removeTrackingParameters: true,
  sortQueryParameters: true,
  stripFragment: true,
  keepQueryParameters: null,
});

const TRACKING_PARAMETERS = new Set([
  "gclid",
  "dclid",
  "fbclid",
  "msclkid",
  "yclid",
  "mc_cid",
  "mc_eid",
  "igshid",
  "twclid",
  "ttclid",
  "li_fat_id",
  "vero_id",
  "oly_enc_id",
  "oly_anon_id",
  "_hsenc",
  "_hsmi",
]);

/** The most hops followed before a chain is reported as too long. */
export const MAX_HOPS = 10;

/**
 * One permanent redirect. A source ending in "/*" matches a prefix and may use "*" in the target.
 */
export class RedirectRule {
  /**
   * @param {string} from Source path starting with "/".
   * @param {string} to Target path, absolute URL or relative path.
   * @param {number} [statusCode] 301 or 308.
   */
  constructor(from, to, statusCode = RedirectStatus.MovedPermanently) {
    validateRedirectFrom(from);
    validateRedirectTo(to);
    validateRedirectStatus(statusCode);
    validateRedirectNotSelfReferential(from, to);

    this.from = from;
    this.to = to;
    this.statusCode = statusCode;
  }

  get isWildcard() {
    return this.from.endsWith("/*");
  }
}

function validateRedirectFrom(from) {
  if (typeof from !== "string" || from.trim() === "" || !from.startsWith("/")) {
    throw new TypeError("A source must be a path starting with '/'.");
  }
}

function validateRedirectTo(to) {
  if (typeof to !== "string" || to.trim() === "") {
    throw new TypeError("A target is required.");
  }
  if (to.startsWith("\\") || /^[/\\]{2}/.test(to)) {
    throw new TypeError("A target must not start with a double slash or a backslash.");
  }
}

function validateRedirectStatus(statusCode) {
  if (statusCode !== RedirectStatus.MovedPermanently && statusCode !== RedirectStatus.PermanentRedirect) {
    throw new TypeError("Only 301 and 308 are permanent redirects.");
  }
}

function validateRedirectNotSelfReferential(from, to) {
  if (from === to) {
    throw new TypeError("A redirect cannot point at itself.");
  }
}

/**
 * A redirect map with exact and subtree matching, loop detection and chain collapsing.
 */
export class RedirectTable {
  #rules = [];
  #exact = new Map();

  /** Every rule, in insertion order. */
  get rules() {
    return [...this.#rules];
  }

  /** Number of rules. */
  get count() {
    return this.#rules.length;
  }

  /**
   * Adds a rule.
   * @param {string|RedirectRule} from Source path, or a rule.
   * @param {string} [to]
   * @param {number} [statusCode]
   * @returns {RedirectTable}
   */
  add(from, to, statusCode) {
    return this.addRule(from instanceof RedirectRule ? from : new RedirectRule(from, to, statusCode));
  }

  /**
   * Adds a rule.
   * @param {RedirectRule} rule
   * @returns {RedirectTable}
   */
  addRule(rule) {
    if (!(rule instanceof RedirectRule)) {
      throw new TypeError("addRule() takes a RedirectRule.");
    }
    const key = keyOf(rule.isWildcard ? rule.from.slice(0, -1) : rule.from);
    if (rule.isWildcard) {
      const duplicate = this.#rules.some(
        (existing) => existing.isWildcard && keyOf(existing.from.slice(0, -1)).toLowerCase() === key.toLowerCase(),
      );
      if (duplicate) {
        throw new TypeError(`A subtree is already mapped: ${rule.from}`);
      }
    } else {
      if (this.#exact.has(key.toLowerCase())) {
        throw new TypeError(`A path is already mapped: ${rule.from}`);
      }
      this.#exact.set(key.toLowerCase(), rule);
    }
    this.#rules.push(rule);
    return this;
  }

  /**
   * Finds the rule that matches a path, exact rules first.
   * @param {string} path
   * @returns {RedirectRule|null}
   */
  find(path) {
    if (typeof path !== "string" || path.trim() === "") {
      throw new TypeError("A path is required.");
    }
    const key = keyOf(path).toLowerCase();
    const exact = this.#exact.get(key);
    if (exact) {
      return exact;
    }
    for (const rule of this.#rules) {
      if (!rule.isWildcard) {
        continue;
      }
      const prefix = keyOf(rule.from.slice(0, -1)).toLowerCase();
      if (key.startsWith(prefix)) {
        return rule;
      }
    }
    return null;
  }

  /**
   * Checks the whole table before it is served: a rule that loops (directly or through other rules) is an error,
   * and a rule that needs more than one hop is a warning because every extra hop costs a round trip.
   *
   * @returns {SeoReport}
   */
  validate() {
    const report = new SeoReport();
    for (const rule of this.#rules) {
      const source = rule.isWildcard ? rule.from.slice(0, -1) : rule.from;
      const result = this.apply(source);
      if (result.loop) {
        report.add(
          new SeoFinding(
            "redirect.loop",
            SeoSeverity.Error,
            `The redirect from ${rule.from} loops: ${result.chain.join(" -> ")}.`,
            rule.from,
          ),
        );
      } else if (result.chain.length > 1) {
        report.add(
          new SeoFinding(
            "redirect.chain",
            SeoSeverity.Warning,
            `The redirect from ${rule.from} needs ${result.chain.length} hops: ${result.chain.join(" -> ")}.`,
            rule.from,
          ),
        );
      }
    }
    return report;
  }

  /**
   * Applies the table to a path, following chains and stopping at a loop or MAX_HOPS.
   * @param {string} path
   * @returns {{applies: boolean, location: string|null, statusCode: number, chain: string[], loop: boolean}}
   */
  apply(path) {
    if (typeof path !== "string" || path.trim() === "") {
      throw new TypeError("A path is required.");
    }
    const chain = [];
    const visited = new Set();
    let key = keyOf(path);
    visited.add(key.toLowerCase());
    let location = path;
    let statusCode = 0;
    let loop = false;

    for (let hop = 0; hop < MAX_HOPS; hop += 1) {
      const rule = this.find(key);
      if (!rule) {
        break;
      }
      chain.push(key);
      if (statusCode === 0) {
        statusCode = rule.statusCode;
      }
      location = expand(rule, key);
      key = keyOf(location);
      const lowered = key.toLowerCase();
      if (visited.has(lowered)) {
        chain.push(key);
        loop = true;
        break;
      }
      visited.add(lowered);
    }

    if (chain.length === 0) {
      return { applies: false, location: null, statusCode: 0, chain, loop: false };
    }
    return { applies: true, location, statusCode, chain, loop };
  }
}

/**
 * Applies a table and resolves relative targets against the site origin.
 */
export class RedirectEngine {
  /**
   * @param {RedirectTable} table
   * @param {string} [origin] For example "https://example.com".
   */
  constructor(table, origin) {
    if (!(table instanceof RedirectTable)) {
      throw new TypeError("A RedirectTable is required.");
    }
    this.table = table;
    this.origin = origin || null;
  }

  /**
   * @param {string} pathAndQuery
   * @returns {{applies: boolean, location: string|null, statusCode: number, chain: string[], loop: boolean}}
   */
  evaluate(pathAndQuery) {
    const result = this.table.apply(pathAndQuery);
    if (!result.applies || !result.location || !this.origin) {
      return result;
    }
    let location = result.location;
    if (/^[/\\]{2}/.test(location)) {
      location = `/${location.replace(/^[/\\]+/, "")}`;
    } else if (!location.startsWith("/")) {
      location = location.startsWith("\\") ? `/${location.replace(/^\\+/, "")}` : `/${location}`;
    }
    return { ...result, location: new URL(location, this.origin).href };
  }
}

/** True for utm_* and the click ids ad networks append. */
export function isTrackingParameter(name) {
  if (typeof name !== "string" || name.trim() === "") {
    return false;
  }
  return name.toLowerCase().startsWith("utm_") || TRACKING_PARAMETERS.has(name.toLowerCase());
}

/**
 * Returns the canonical spelling of an absolute URL, or of a path for a relative input.
 * @param {string} url
 * @param {Partial<typeof CANONICAL_DEFAULTS>} [options]
 * @returns {string}
 */
export function canonicalizeUrl(url, options) {
  if (typeof url !== "string" || url.trim() === "") {
    throw new TypeError("A URL is required.");
  }
  const rules = { ...CANONICAL_DEFAULTS, ...(options || {}) };
  let working = url.trim();
  if (rules.stripFragment) {
    const hash = working.indexOf("#");
    if (hash >= 0) {
      working = working.slice(0, hash);
    }
  }

  if (!URL.canParse(working)) {
    return canonicalizePath(working, rules);
  }
  const parsed = new URL(working);

  const path = canonicalizePath(parsed.pathname, rules);
  const query = canonicalQuery(parsed.search, rules);
  const host = rules.lowercaseHost ? parsed.hostname.toLowerCase() : parsed.hostname;
  const port = parsed.port ? `:${parsed.port}` : "";
  return `${parsed.protocol.toLowerCase()}//${host}${port}${path}${query ? `?${query}` : ""}`;
}

/**
 * Returns the canonical spelling of a path (and optional query).
 * @param {string} path
 * @param {Partial<typeof CANONICAL_DEFAULTS>} [options]
 * @returns {string}
 */
export function canonicalizePath(path, options) {
  if (typeof path !== "string" || path.trim() === "") {
    throw new TypeError("A path is required.");
  }
  const rules = { ...CANONICAL_DEFAULTS, ...(options || {}) };
  let working = path.trim();
  working = stripFragment(working, rules);
  const { working: cleanedWorking, query } = extractQuery(working);
  working = normalizePathSegment(cleanedWorking, rules);
  const normalized = canonicalQuery(query ? `?${query}` : "", rules);
  return normalized ? `${working}?${normalized}` : working;
}

function stripFragment(working, rules) {
  if (rules.stripFragment) {
    const hash = working.indexOf("#");
    if (hash >= 0) {
      working = working.slice(0, hash);
    }
  }
  return working;
}

function extractQuery(working) {
  let query = null;
  const question = working.indexOf("?");
  if (question >= 0) {
    query = working.slice(question + 1);
    working = working.slice(0, question);
  }
  return { working, query };
}

function normalizePathSegment(working, rules) {
  let firstPathCharacter = 0;
  while (firstPathCharacter < working.length && (working[firstPathCharacter] === "/" || working[firstPathCharacter] === "\\")) {
    firstPathCharacter += 1;
  }
  working = `/${working.slice(firstPathCharacter)}`;
  if (rules.lowercasePath) {
    working = working.toLowerCase();
  }

  return applyTrailingSlash(working, rules);
}

function applyTrailingSlash(working, rules) {
  if (rules.trailingSlash === TrailingSlashMode.Add && !working.endsWith("/")) {
    return `${working}/`;
  }
  if (rules.trailingSlash === TrailingSlashMode.Remove && working.length > 1 && working.endsWith("/")) {
    const trimmed = working.replace(/\/+$/, "");
    return trimmed === "" ? "/" : trimmed;
  }
  return working;
}

/**
 * Express/Connect middleware that applies the redirect table, and optionally enforces canonical paths.
 * @param {RedirectTable} table
 * @param {{origin?: string, enforceCanonical?: boolean, canonical?: Partial<typeof CANONICAL_DEFAULTS>}} [options]
 * @returns {(req: object, res: object, next: Function) => void}
 */
export function createExpressRedirectHandler(table, options = {}) {
  const engine = new RedirectEngine(table, options.origin);
  return function redirectHandler(req, res, next) {
    if (!isGetOrHead(req)) {
      next();
      return;
    }
    const requested = req.originalUrl || req.url || "/";
    const result = engine.evaluate(requested);
    if (result.applies && !result.loop) {
      res.redirect(result.statusCode, result.location);
      return;
    }
    if (result.loop) {
      next();
      return;
    }
    if (options.enforceCanonical) {
      const canonical = canonicalizePath(requested, options.canonical);
      if (canonical !== requested) {
        res.redirect(301, canonical);
        return;
      }
    }
    next();
  };
}

function isGetOrHead(req) {
  const method = String(req.method || "GET").toUpperCase();
  return method === "GET" || method === "HEAD";
}

/**
 * The table as a next.config redirects array (subtrees become :path* patterns).
 * @param {RedirectTable} table
 * @returns {{source: string, destination: string, permanent: boolean}[]}
 */
export function toNextRedirects(table) {
  if (!(table instanceof RedirectTable)) {
    throw new TypeError("A RedirectTable is required.");
  }
  return table.rules.map((rule) => {
    if (rule.isWildcard) {
      return {
        source: rule.from.replace(/\*$/, ":path*"),
        destination: rule.to.replaceAll("*", ":path*"),
        permanent: true,
      };
    }
    return { source: rule.from, destination: rule.to, permanent: true };
  });
}

/**
 * A framework-neutral Next.js middleware helper: returns a redirect descriptor or null.
 * @param {RedirectTable} table
 * @param {{origin?: string, enforceCanonical?: boolean, canonical?: Partial<typeof CANONICAL_DEFAULTS>}} [options]
 * @returns {(pathAndQuery: string) => {redirect: {destination: string, statusCode: number}} | null}
 */
export function createNextRedirectMiddleware(table, options = {}) {
  const engine = new RedirectEngine(table, options.origin);
  return function nextRedirect(pathAndQuery) {
    const requested = pathAndQuery || "/";
    const result = engine.evaluate(requested);
    if (result.applies && !result.loop) {
      return { redirect: { destination: result.location, statusCode: result.statusCode } };
    }
    if (options.enforceCanonical) {
      const canonical = canonicalizePath(requested, options.canonical);
      if (canonical !== requested) {
        return { redirect: { destination: canonical, statusCode: 301 } };
      }
    }
    return null;
  };
}

function canonicalQuery(query, rules) {
  if (!query) {
    return null;
  }
  const trimmed = query.startsWith("?") ? query.slice(1) : query;
  if (trimmed === "") {
    return null;
  }
  const kept = [];
  for (const pair of trimmed.split("&")) {
    if (!shouldKeepPair(pair, rules)) {
      continue;
    }
    kept.push(pair);
  }
  if (kept.length === 0) {
    return null;
  }
  if (rules.sortQueryParameters) {
    kept.sort();
  }
  return kept.join("&");
}

function shouldKeepPair(pair, rules) {
  if (pair === "") {
    return false;
  }
  const equals = pair.indexOf("=");
  const name = equals < 0 ? pair : pair.slice(0, equals);
  if (rules.removeTrackingParameters && isTrackingParameter(name) && !isKept(name, rules)) {
    return false;
  }
  return true;
}

function isKept(name, rules) {
  if (!rules.keepQueryParameters) {
    return false;
  }
  const kept = Array.from(rules.keepQueryParameters);
  return kept.some((entry) => entry.toLowerCase() === name.toLowerCase());
}

function expand(rule, key) {
  if (!rule.isWildcard) {
    return rule.to;
  }
  const prefix = keyOf(rule.from.slice(0, -1));
  let remainder = key.length >= prefix.length ? key.slice(prefix.length) : "";
  remainder = remainder.replace(/^[/\\]+/, "");
  return rule.to.replaceAll("*", remainder);
}

function keyOf(path) {
  let working = path.trim();
  const hash = working.indexOf("#");
  if (hash >= 0) {
    working = working.slice(0, hash);
  }
  const question = working.indexOf("?");
  if (question >= 0) {
    working = working.slice(0, question);
  }
  if (working.length > 1 && working.endsWith("/")) {
    working = working.replace(/\/+$/, "");
  }
  return working === "" ? "/" : working;
}
