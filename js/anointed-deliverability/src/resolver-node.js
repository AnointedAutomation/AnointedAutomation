// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { Resolver } from "node:dns/promises";
import { DnsResult, DnsStatus } from "./dns.js";

const TIMEOUT_MILLISECONDS = 5000;
const TRIES = 2;

/**
 * The default resolver: `node:dns/promises`, so it asks the operating system's configured nameservers. Ordinary DNS
 * outcomes become statuses instead of rejections, and every caught failure is logged at warning level with the query
 * name, the record type and the error code before the status is returned.
 *
 * @param {{
 *   logger?: { warn: (message: string) => void },
 *   timeoutMilliseconds?: number,
 *   tries?: number,
 *   resolver?: object,
 * }} [options] The logger (default `console`), the query settings, and a resolver to wrap (used by tests).
 * @returns {import("./dns.js").DnsResolver} A resolver backed by `node:dns`.
 * @throws {TypeError} The logger has no warn method or a setting is invalid.
 */
export function createNodeResolver(options = {}) {
  const logger = options.logger === undefined ? console : options.logger;
  if (typeof logger !== "object" || logger === null || typeof logger.warn !== "function") {
    throw new TypeError("The logger must have a warn method.");
  }

  const timeoutMilliseconds = options.timeoutMilliseconds === undefined ? TIMEOUT_MILLISECONDS : options.timeoutMilliseconds;
  if (!Number.isInteger(timeoutMilliseconds) || timeoutMilliseconds <= 0) {
    throw new TypeError("The timeout must be a positive number of milliseconds.");
  }

  const tries = options.tries === undefined ? TRIES : options.tries;
  if (!Number.isInteger(tries) || tries <= 0) {
    throw new TypeError("The tries must be a positive number.");
  }

  const source = options.resolver === undefined ? new Resolver({ timeout: timeoutMilliseconds, tries }) : options.resolver;
  if (typeof source !== "object" || source === null) {
    throw new TypeError("The resolver must be an object.");
  }

  return {
    queryTxt: (name) => query("TXT", name, () => source.resolveTxt(name).then((rows) => rows.map((row) => row.join(""))), logger),
    queryA: (name) => query("A", name, () => source.resolve4(name), logger),
    queryAaaa: (name) => query("AAAA", name, () => source.resolve6(name), logger),
    queryMx: (name) => query("MX", name, () => source.resolveMx(name).then((rows) => rows
      .sort((left, right) => (left.priority - right.priority) || (left.exchange < right.exchange ? -1 : 1))
      .map((row) => `${row.priority} ${row.exchange}`)), logger),
    queryPtr: (ipAddress) => query("PTR", ipAddress, () => source.reverse(ipAddress), logger),
    queryCname: (name) => query("CNAME", name, () => source.resolveCname(name), logger),
  };
}

async function query(type, name, run, logger) {
  try {
    const records = await run();
    if (records.length === 0) {
      return new DnsResult(DnsStatus.nodata, []);
    }
    return new DnsResult(DnsStatus.ok, records);
  } catch (error) {
    const status = statusOf(error);
    const code = typeof error === "object" && error !== null && typeof error.code === "string" ? error.code : "unknown";
    logger.warn(`The DNS ${type} query for ${name} failed (${code}); reporting ${status}.`);
    return new DnsResult(status, []);
  }
}

function statusOf(error) {
  const code = typeof error === "object" && error !== null ? error.code : "";
  if (code === "ENOTFOUND" || code === "ENODATA") {
    return DnsStatus.nxdomain;
  }
  if (code === "ETIMEOUT" || code === "EAI_AGAIN" || code === "ECONNREFUSED") {
    return DnsStatus.timeout;
  }
  return DnsStatus.servfail;
}
