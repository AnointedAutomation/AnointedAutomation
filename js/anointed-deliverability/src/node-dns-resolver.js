// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { Resolver } from "node:dns/promises";
import { DnsResult, DnsStatus } from "./dns.js";

const MIN_TIMEOUT_MS = 100;
const MAX_TIMEOUT_MS = 60000;
const MIN_TRIES = 1;
const MAX_TRIES = 4;
const UNKNOWN_ERROR = "EUNKNOWN";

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
 * @returns {{queryTxt: Function, queryA: Function, queryAaaa: Function, queryMx: Function, queryPtr: Function,
 *   queryCname: Function}} The resolver.
 * @throws {TypeError} The options are missing, a value is out of range, or `servers` is neither `"system"` nor an array.
 */
export function createNodeDnsResolver(options) {
  if (options === null || typeof options !== "object" || Array.isArray(options)) {
    throw new TypeError("createNodeDnsResolver needs an options object.");
  }

  const { servers, timeoutMs, tries } = options;
  if (typeof timeoutMs !== "number" || !Number.isInteger(timeoutMs) || timeoutMs < MIN_TIMEOUT_MS || timeoutMs > MAX_TIMEOUT_MS) {
    throw new TypeError(`timeoutMs must be an integer from ${MIN_TIMEOUT_MS} to ${MAX_TIMEOUT_MS}.`);
  }
  if (typeof tries !== "number" || !Number.isInteger(tries) || tries < MIN_TRIES || tries > MAX_TRIES) {
    throw new TypeError(`tries must be an integer from ${MIN_TRIES} to ${MAX_TRIES}.`);
  }
  if (servers !== "system") {
    if (!Array.isArray(servers)) {
      throw new TypeError('servers must be an array of name servers or the string "system".');
    }
    for (const server of servers) {
      if (typeof server !== "string" || server.trim() === "") {
        throw new TypeError("A name server must be a non-empty string.");
      }
    }
  }

  const injected = options.client;
  if (typeof injected !== "undefined" && (injected === null || typeof injected !== "object")) {
    throw new TypeError("client must be an object.");
  }

  let client = injected;
  if (typeof client === "undefined") {
    client = new Resolver({ timeout: timeoutMs, tries });
    if (Array.isArray(servers) && servers.length > 0) {
      client.setServers(servers);
    }
  }

  return new NodeDnsResolver(client);
}

/**
 * A resolved answer, or the status of a failed lookup. Every failure inside one query is turned into a status here, so
 * a check reads outcomes and never catches.
 */
class NodeDnsResolver {
  #client;

  #cache = new Map();

  /**
   * @param {object} client The `node:dns/promises` client, or the injected test client.
   */
  constructor(client) {
    this.#client = client;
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
      pending = this.#ask(send);
      this.#cache.set(key, pending);
    }

    return pending;
  }

  /**
   * Runs one lookup and maps the outcome: `ENOTFOUND` nxdomain, `ENODATA` nodata, `ETIMEOUT` timeout, and every other
   * failure servfail with the code kept on `error`.
   *
   * @param {() => Promise<string[]>} send The client call.
   * @returns {Promise<DnsResult>} The answer or the status.
   */
  async #ask(send) {
    try {
      const records = await send();
      if (records.length === 0) {
        return new DnsResult(DnsStatus.nodata, []);
      }
      return new DnsResult(DnsStatus.ok, records);
    } catch (error) {
      // The mapped status carries the failure: the code goes on the result, and this library has no logger to write to.
      return failure(error);
    }
  }
}

/**
 * Maps one client failure to a status. The code is kept on the result for servfail, so the caller can report it.
 *
 * @param {unknown} error The failure the client raised.
 * @returns {DnsResult} The status.
 */
function failure(error) {
  const code = errorCode(error);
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
 * @returns {string} The code, or `EUNKNOWN` when it carries none.
 */
function errorCode(error) {
  if (error !== null && typeof error === "object" && typeof error.code === "string" && error.code.length > 0) {
    return error.code;
  }
  return UNKNOWN_ERROR;
}
