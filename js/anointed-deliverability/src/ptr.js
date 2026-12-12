// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { DnsStatus, statusLabel } from "./dns.js";

const DOC_URL = "https://support.google.com/a/answer/81126";

/**
 * What the reverse DNS check found for one sending address: the first PTR name it read, if any, and whether a forward
 * lookup of any PTR name returns the address again.
 */
export class PtrIpResult {
  /**
   * @param {string} ip The address as text.
   * @param {string|null} ptrName The first PTR name of the address, or null when it has none.
   * @param {boolean} forwardConfirmed True when an A or AAAA record of one PTR name is the address itself.
   * @throws {TypeError} The address is not a string, or the flag is not a boolean.
   */
  constructor(ip, ptrName, forwardConfirmed) {
    if (typeof ip !== "string" || ip.trim() === "") {
      throw new TypeError("A reverse DNS result needs the address.");
    }
    if (ptrName !== null && typeof ptrName !== "string") {
      throw new TypeError("A reverse DNS result needs a PTR name or null.");
    }
    if (typeof forwardConfirmed !== "boolean") {
      throw new TypeError("A reverse DNS result needs the forward-confirmed flag.");
    }

    this.ip = ip;
    this.ptrName = ptrName;
    this.forwardConfirmed = forwardConfirmed;
    Object.freeze(this);
  }
}

/**
 * What the reverse DNS check found: one result per sending address, in the order the caller passed them, and the typed
 * findings. Both lists are frozen copies.
 */
export class PtrResult {
  /**
   * @param {PtrIpResult[]} ips One result per address, in the order checked.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   * @throws {TypeError} A list is not an array.
   */
  constructor(ips, findings) {
    if (!Array.isArray(ips) || !Array.isArray(findings)) {
      throw new TypeError("A reverse DNS result needs a list of addresses and a list of findings.");
    }

    this.ips = Object.freeze([...ips]);
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * Checks the reverse DNS of the sending addresses: every address needs a PTR name, and each PTR name needs an A or
 * AAAA record that is the address again (forward-confirmed reverse DNS). Gmail and Yahoo ask for both. A normal
 * outcome is a typed finding, never an exception; only a missing list, no addresses or a missing resolver throws.
 *
 * @param {string[]} sendingIps The addresses the caller sends from. At least one is required.
 * @param {object} resolver The resolver every DNS read goes through.
 * @returns {Promise<PtrResult>} One result per address and the findings.
 * @throws {TypeError} The list is missing or empty, carries a non-string address, or the resolver is missing.
 */
export async function checkPtr(sendingIps, resolver) {
  if (!Array.isArray(sendingIps)) {
    throw new TypeError("The reverse DNS check needs a list of sending addresses.");
  }
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("The reverse DNS check needs a resolver.");
  }
  if (sendingIps.length === 0) {
    throw new TypeError("Pass at least one sending IP address.");
  }

  const report = new DeliverabilityReport();
  const results = [];

  for (const address of sendingIps) {
    if (typeof address !== "string" || address.trim() === "") {
      throw new TypeError("A sending IP address must not be null.");
    }
    results.push(await checkAddress(address.trim(), resolver, report));
  }

  return new PtrResult(results, report.findings);
}

/**
 * Checks one address: its PTR names, then the forward lookup of each name.
 *
 * @param {string} ipText The sending address.
 * @param {object} resolver The resolver.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {Promise<PtrIpResult>} The address result.
 */
async function checkAddress(ipText, resolver, report) {
  const reverse = await resolver.queryPtr(ipText);
  const names = [];
  if (reverse.status === DnsStatus.ok) {
    for (const record of reverse.records) {
      names.push(normalizeName(record));
    }
  }
  if (names.length === 0) {
    report.add(
      new DeliverabilityFinding(
        "ptr.missing",
        DeliverabilitySeverity.Error,
        `The sending address ${ipText} has no PTR record, and Gmail and Yahoo need a reverse DNS name that the forward lookup confirms.`,
        `PTR ${ipText} returned ${statusLabel(reverse.status)}`,
        DOC_URL,
      ),
    );
    return new PtrIpResult(ipText, null, false);
  }

  let confirmed = false;
  for (const name of names) {
    confirmed = await confirms(name, ipText, resolver);
    if (confirmed) {
      break;
    }
  }
  if (!confirmed) {
    const nameList = names.join(", ");
    report.add(
      new DeliverabilityFinding(
        "ptr.not-forward-confirmed",
        DeliverabilitySeverity.Error,
        `No PTR name of ${ipText} (${nameList}) has an A or AAAA record that is the address again, so the reverse lookup is not forward-confirmed.`,
        `PTR ${ipText} -> ${nameList}`,
        DOC_URL,
      ),
    );
  }

  return new PtrIpResult(ipText, names[0], confirmed);
}

/**
 * Checks one PTR name: its A records, then its AAAA records, for the address itself.
 *
 * @param {string} name The PTR name.
 * @param {string} address The sending address.
 * @param {object} resolver The resolver.
 * @returns {Promise<boolean>} True when one A or AAAA record of the name is the address.
 */
async function confirms(name, address, resolver) {
  if (containsAddress(await resolver.queryA(name), address)) {
    return true;
  }
  return containsAddress(await resolver.queryAaaa(name), address);
}

/**
 * Checks whether one answer carries the address itself.
 *
 * @param {object} answer The forward lookup answer.
 * @param {string} address The address to look for.
 * @returns {boolean} True when one record is the same address.
 */
function containsAddress(answer, address) {
  if (answer.status !== DnsStatus.ok) {
    return false;
  }
  return answer.records.some((record) => sameAddress(record, address));
}

/**
 * Compares two addresses as text, trimmed and lower-cased, so one address written in two letter cases still matches.
 *
 * @param {string} left One address as text.
 * @param {string} right The other address as text.
 * @returns {boolean} True when both spell the same address.
 */
function sameAddress(left, right) {
  if (typeof left !== "string" || typeof right !== "string") {
    return false;
  }
  return left.trim().toLowerCase() === right.trim().toLowerCase();
}

/**
 * Trims and removes one trailing dot from a DNS name, which is what a PTR answer carries.
 *
 * @param {string} name The name.
 * @returns {string} The name without one trailing dot.
 */
function normalizeName(name) {
  const trimmed = name.trim();
  const withoutDot = trimmed.endsWith(".") ? trimmed.slice(0, -1) : trimmed;
  return withoutDot.toLowerCase();
}
