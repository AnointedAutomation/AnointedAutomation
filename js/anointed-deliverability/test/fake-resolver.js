// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DnsResult, DnsStatus } from "../src/dns.js";

const TYPES = Object.freeze(["TXT", "A", "AAAA", "MX", "PTR", "CNAME"]);

/**
 * A DNS resolver that answers from a table, so a test never touches DNS. Names are matched after trimming one
 * trailing dot, ignoring case; a name with no answer set resolves to `nxdomain` rather than inventing records. Every
 * query is counted, so a test can prove a check did not repeat a lookup.
 */
export class FakeDnsResolver {
  #answers = new Map();

  #queries = new Map();

  /**
   * Sets the answer for one query type and name.
   *
   * @param {string} type The record type: TXT, A, AAAA, MX, PTR or CNAME.
   * @param {string} name The name or address queried, with or without one trailing dot.
   * @param {DnsResult} result The answer to return.
   * @returns {this} The resolver, for chaining.
   */
  set(type, name, result) {
    if (!(result instanceof DnsResult)) {
      throw new TypeError("set() takes a DnsResult.");
    }
    this.#answers.set(key(type, name), result);
    return this;
  }

  /**
   * Counts the queries made for one type and name.
   *
   * @param {string} type The record type.
   * @param {string} name The name or address queried.
   * @returns {number} The number of queries, 0 when the pair was never queried.
   */
  queryCount(type, name) {
    const count = this.#queries.get(key(type, name));
    if (typeof count === "undefined") {
      return 0;
    }
    return count;
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryTxt(name) {
    return this.#answer("TXT", name);
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryA(name) {
    return this.#answer("A", name);
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryAaaa(name) {
    return this.#answer("AAAA", name);
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryMx(name) {
    return this.#answer("MX", name);
  }

  /** @param {string} ipAddress The address to reverse. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryPtr(ipAddress) {
    return this.#answer("PTR", ipAddress);
  }

  /** @param {string} name The absolute DNS name. @returns {Promise<DnsResult>} The answer, or nxdomain. */
  async queryCname(name) {
    return this.#answer("CNAME", name);
  }

  #answer(type, name) {
    const answerKey = key(type, name);
    this.#queries.set(answerKey, this.queryCount(type, name) + 1);

    const answer = this.#answers.get(answerKey);
    if (typeof answer === "undefined") {
      return new DnsResult(DnsStatus.nxdomain, []);
    }
    return answer;
  }
}

function key(type, name) {
  if (typeof type !== "string" || type.trim() === "") {
    throw new TypeError("A DNS query needs a record type.");
  }
  if (!TYPES.includes(type.toUpperCase())) {
    throw new TypeError(`A DNS query type must be one of ${TYPES.join(", ")}.`);
  }
  if (typeof name !== "string" || name.trim() === "") {
    throw new TypeError("A DNS query needs a name.");
  }

  const trimmed = name.endsWith(".") ? name.slice(0, -1) : name;
  return `${type.toUpperCase()}|${trimmed.toLowerCase()}`;
}
