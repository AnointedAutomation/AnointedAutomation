// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { Resolver } from "node:dns/promises";
import { DnsResult, DnsStatus } from "./dns.js";

const MIN_TIMEOUT_MS = 100;
const MAX_TIMEOUT_MS = 60000;
const MIN_TRIES = 1;
const MAX_TRIES = 4;

/**
 * The default resolver: a thin wrapper over `node:dns/promises` that turns every ordinary DNS failure into a
 * `DnsResult` status and asks each name and type at most once per resolver. One resolver belongs to one audit run; the
 * caller creates it, so a check never asks the same question twice.
 *
 * @param {object} options The settings. Every value is required, because the library hides no default.
 * @param {string[]|"system"} options.servers The name servers to use, or `"system"` for the operating system's list.
 * @param {number} options.timeoutMs How long one query may take, an integer from 100 to 60000.
 * @param {number} options.tries How many times a query is tried, an integer from 1 to 4.
 * @param {object} [options.client] Test seam: an object with `resolveTxt`, `resolve4`, `resolve6`, `resolveMx`,
 *   `resolveCname` and `reverse`, used instead of a real `Resolver`.
 * @param {function} [options.logger] Called with `(message, cause)` once per failed lookup, before the outcome is mapped
 *   or the failure is rethrown. Defaults to `process.emitWarning`, so a failure is never silent.
 * @returns {{queryTxt: Function, queryA: Function, queryAaaa: Function, queryMx: Function, queryPtr: Function,
 *   queryCname: Function}} The resolver.
 * @throws {TypeError} The options are missing, a value is out of range, or `servers` is neither `"system"` nor an array.
 */
export function createNodeDnsResolver(options) {
  if (options === null || typeof options !== "object" || Array.isArray(options)) {
    throw new TypeError("createNodeDnsResolver needs an options object.");
  }

  const { servers, timeoutMs, tries } = options;
  validateTimeoutMs(timeoutMs);
  validateTries(tries);
  validateServers(servers);

  const injected = validateClient(options.client);
  const logger = resolveLogger(options.logger);
  const client = createClient(injected, servers, timeoutMs, tries);

  return new NodeDnsResolver(client, logger);
}

/**
 * Rejects a timeout that is not an integer from 100 to 60000.
 *
 * @param {number} timeoutMs The timeout.
 * @throws {TypeError} The value is out of range.
 */
function validateTimeoutMs(timeoutMs) {
  if (typeof timeoutMs !== "number" || !Number.isInteger(timeoutMs) || timeoutMs < MIN_TIMEOUT_MS || timeoutMs > MAX_TIMEOUT_MS) {
    throw new TypeError(`timeoutMs must be an integer from ${MIN_TIMEOUT_MS} to ${MAX_TIMEOUT_MS}.`);
  }
}

/**
 * Rejects a tries value that is not an integer from 1 to 4.
 *
 * @param {number} tries The tries count.
 * @throws {TypeError} The value is out of range.
 */
function validateTries(tries) {
  if (typeof tries !== "number" || !Number.isInteger(tries) || tries < MIN_TRIES || tries > MAX_TRIES) {
    throw new TypeError(`tries must be an integer from ${MIN_TRIES} to ${MAX_TRIES}.`);
  }
}

/**
 * Rejects servers that are not `"system"` or an array of non-empty strings.
 *
 * @param {string[]|"system"} servers The servers.
 * @throws {TypeError} The value is not a list of name servers.
 */
function validateServers(servers) {
  if (servers === "system") {
    return;
  }
  if (!Array.isArray(servers)) {
    throw new TypeError('servers must be an array of name servers or the string "system".');
  }
  for (const server of servers) {
    if (typeof server !== "string" || server.trim() === "") {
      throw new TypeError("A name server must be a non-empty string.");
    }
  }
}

/**
 * Rejects an injected client that is not an object, and returns it.
 *
 * @param {object|undefined} injected The injected client.
 * @returns {object|undefined} The same value.
 * @throws {TypeError} The value is defined and not an object.
 */
function validateClient(injected) {
  if (typeof injected !== "undefined" && (injected === null || typeof injected !== "object")) {
    throw new TypeError("client must be an object.");
  }
  return injected;
}

/**
 * Resolves the logger option to a function.
 *
 * @param {function|undefined} injectedLogger The logger option.
 * @returns {function} The logger to use.
 * @throws {TypeError} The value is defined and not a function.
 */
function resolveLogger(injectedLogger) {
  if (typeof injectedLogger === "undefined") {
    return defaultLogger;
  }
  if (typeof injectedLogger !== "function") {
    throw new TypeError("logger must be a function.");
  }
  return injectedLogger;
}

/**
 * Returns the injected client, or builds the real resolver and applies the servers.
 *
 * @param {object|undefined} injected The validated injected client.
 * @param {string[]|"system"} servers The validated servers.
 * @param {number} timeoutMs The timeout.
 * @param {number} tries The tries count.
 * @returns {object} The client.
 */
function createClient(injected, servers, timeoutMs, tries) {
  if (typeof injected !== "undefined") {
    return injected;
  }
  const client = new Resolver({ timeout: timeoutMs, tries });
  if (Array.isArray(servers) && servers.length > 0) {
    client.setServers(servers);
  }
  return client;
}

/**
 * A resolved answer, or the status of a failed lookup. Every failure inside one query is turned into a status here, so
 * a check reads outcomes and never catches.
 */
class NodeDnsResolver {
  #client;

  #logger;

  #cache = new Map();

  /**
   * @param {object} client The `node:dns/promises` client, or the injected test client.
   * @param {function} logger Called with `(message, cause)` once per failed lookup.
   */
  constructor(client, logger) {
    this.#client = client;
    this.#logger = logger;
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} One record per TXT record, joined. */
  async queryTxt(name) {
    return this.#run("TXT", name, async () => {
      const rows = await this.#client.resolveTxt(name);
      return rows.map((chunks) => chunks.join(""));
    });
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} One record per IPv4 address. */
  async queryA(name) {
    return this.#run("A", name, () => this.#client.resolve4(name));
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} One record per IPv6 address. */
  async queryAaaa(name) {
    return this.#run("AAAA", name, () => this.#client.resolve6(name));
  }

  /**
   * @param {string} name The absolute DNS name.
   * @returns {Promise<DnsResult>} One record per MX record as "<preference> <host>", lowest preference first.
   */
  async queryMx(name) {
    return this.#run("MX", name, async () => {
      const rows = await this.#client.resolveMx(name);
      return [...rows]
        .sort((left, right) => left.priority - right.priority || left.exchange.localeCompare(right.exchange))
        .map((row) => `${row.priority} ${row.exchange}`);
    });
  }

  /** @param {string} ipAddress The address to reverse. @returns {Promise<DnsResult>} One record per PTR name. */
  async queryPtr(ipAddress) {
    return this.#run("PTR", ipAddress, () => this.#client.reverse(ipAddress));
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The target name when it is an alias. */
  async queryCname(name) {
    return this.#run("CNAME", name, () => this.#client.resolveCname(name));
  }

  /**
   * Answers one query from the per-instance cache, or asks the client. The cached promise is created once, so two
   * concurrent callers share one lookup.
   *
   * @param {string} type The record type.
   * @param {string} name The name or address queried.
   * @param {() => Promise<string[]>} send The client call that produces text records.
   * @returns {Promise<DnsResult>} The answer, or the status of the failure.
   */
  #run(type, name, send) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A DNS query needs a name.");
    }

    const key = `${type}|${name.trim().replace(/\.$/, "").toLowerCase()}`;
    let pending = this.#cache.get(key);
    if (typeof pending === "undefined") {
      pending = this.#ask(type, name.trim(), send);
      this.#cache.set(key, pending);
    }

    return pending;
  }

  /**
   * Runs one lookup and maps the outcome: `ENOTFOUND` nxdomain, `ENODATA` nodata, `ETIMEOUT` timeout, and every other
   * failure that carries a code servfail with the code kept on `error`. A failure without a code is not a DNS outcome,
   * so it is rethrown instead of hidden behind a status. Either way it is logged first, so a failed lookup is never
   * silent.
   *
   * @param {string} type The record type.
   * @param {string} name The name or address queried.
   * @param {() => Promise<string[]>} send The client call.
   * @returns {Promise<DnsResult>} The answer or the status.
   * @throws {unknown} The failure the client raised, when it carries no error code.
   */
  async #ask(type, name, send) {
    try {
      const records = await send();
      if (records.length === 0) {
        return new DnsResult(DnsStatus.nodata, []);
      }
      return new DnsResult(DnsStatus.ok, records);
    } catch (error) {
      // The log line names the query and the code, so a caller that only sees a status can tell what failed. Only a
      // coded failure is a DNS answer; anything else (a broken client, a bug in the code above) reaches the caller with
      // its cause intact.
      const code = errorCode(error);
      let described = "no error code";
      if (code !== null) {
        described = code;
      }
      this.#logger(`DNS ${type} query for ${name} failed: ${described}.`, error);
      if (code === null) {
        throw error;
      }
      return failure(code);
    }
  }
}

/**
 * The default logger: one warning per failed lookup under the stable code `DELIVERABILITY_DNS`, so a caller that
 * supplies no logger still sees the failure and a consumer that filters on the code keeps filtering.
 *
 * @param {string} message The line to log.
 * @param {unknown} cause The caught value.
 */
function defaultLogger(message, cause) {
  const detail = cause instanceof Error ? `${cause.name}: ${cause.message}` : String(cause);
  process.emitWarning(`${message} (${detail})`, { code: "DELIVERABILITY_DNS" });
}

/**
 * Maps one coded client failure to a status. The code is kept on the result for servfail, so the caller can report it.
 *
 * @param {string} code The client's error code.
 * @returns {DnsResult} The status.
 */
function failure(code) {
  if (code === "ENOTFOUND") {
    return new DnsResult(DnsStatus.nxdomain, []);
  }
  if (code === "ENODATA") {
    return new DnsResult(DnsStatus.nodata, []);
  }
  if (code === "ETIMEOUT") {
    return new DnsResult(DnsStatus.timeout, []);
  }
  return new DnsResult(DnsStatus.servfail, [], code);
}

/**
 * Reads the error code of a client failure.
 *
 * @param {unknown} error The failure.
 * @returns {string|null} The code, or null when the failure carries none and is therefore not a DNS outcome.
 */
function errorCode(error) {
  if (error !== null && typeof error === "object" && typeof error.code === "string" && error.code.length > 0) {
    return error.code;
  }
  return null;
}
