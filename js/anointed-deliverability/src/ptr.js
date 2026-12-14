// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { isIP } from "node:net";
import { statusLabel } from "./dns.js";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";

const DOC_URL = "https://support.google.com/a/answer/81126";

/**
 * Checks the reverse DNS of the sending addresses, the .NET `PtrChecker` in this package: every address needs a PTR
 * name, and each PTR name needs an A or AAAA record that is the address again (forward-confirmed reverse DNS). Gmail
 * and Yahoo ask for both. A normal outcome is a typed finding, never an exception; only a missing list, no addresses or
 * a missing resolver throws.
 *
 * @param {string[]} sendingIps The addresses the caller sends from, as text. At least one is required.
 * @param {{queryPtr: Function, queryA: Function, queryAaaa: Function}} resolver The resolver every DNS read goes
 *   through.
 * @returns {Promise<{ips: readonly object[], findings: readonly DeliverabilityFinding[]}>} One result per address, in
 *   the order checked, and the findings sorted deterministically.
 * @throws {TypeError} The list is missing or empty, an address is not an IP address, or the resolver is missing.
 */
export async function checkPtr(sendingIps, resolver) {
  if (!Array.isArray(sendingIps)) {
    throw new TypeError("checkPtr takes an array of sending IP addresses.");
  }
  if (resolver === null || typeof resolver !== "object" || typeof resolver.queryPtr !== "function") {
    throw new TypeError("A DNS resolver is required.");
  }
  if (sendingIps.length === 0) {
    throw new TypeError("Pass at least one sending IP address.");
  }

  const report = new DeliverabilityReport();
  const ips = [];
  for (const address of sendingIps) {
    if (typeof address !== "string" || address.trim() === "" || canonicalAddress(address) === null) {
      throw new TypeError("A sending IP address must be an IP address.");
    }
    ips.push(await checkAddress(address, resolver, report));
  }

  return Object.freeze({
    ips: Object.freeze(ips),
    findings: Object.freeze([...report.findings]),
  });
}

/**
 * Checks one address: its PTR names, then the forward lookup of each name.
 *
 * @param {string} ipText The sending address, as text.
 * @param {object} resolver The resolver.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {Promise<object>} The address result.
 */
async function checkAddress(ipText, resolver, report) {
  const reverse = await resolver.queryPtr(ipText);
  const names = [];
  if (reverse.status === "ok") {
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
    return Object.freeze({ ip: ipText, ptrName: null, forwardConfirmed: false });
  }

  let confirmed = false;
  for (const name of names) {
    if (await confirms(name, ipText, resolver)) {
      confirmed = true;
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

  return Object.freeze({ ip: ipText, ptrName: names[0], forwardConfirmed: confirmed });
}

/**
 * Checks one PTR name: its A records, then its AAAA records, for the address itself.
 *
 * @param {string} name The PTR name.
 * @param {string} ipText The sending address.
 * @param {object} resolver The resolver.
 * @returns {Promise<boolean>} True when one A or AAAA record of the name is the address.
 */
async function confirms(name, ipText, resolver) {
  if (containsAddress(await resolver.queryA(name), ipText)) {
    return true;
  }
  return containsAddress(await resolver.queryAaaa(name), ipText);
}

/**
 * Checks whether one answer carries the address itself.
 *
 * @param {{status: string, records: readonly string[]}} answer The forward lookup answer.
 * @param {string} ipText The address to look for.
 * @returns {boolean} True when one record is the same address.
 */
function containsAddress(answer, ipText) {
  if (answer.status !== "ok") {
    return false;
  }

  const wanted = canonicalAddress(ipText);
  for (const record of answer.records) {
    if (canonicalAddress(record) === wanted) {
      return true;
    }
  }
  return false;
}

/**
 * Trims and removes one trailing dot from a DNS name, which is what a PTR answer carries, and lower-cases it so two
 * answers that differ only in case compare equal.
 *
 * @param {string} name The name.
 * @returns {string} The name without one trailing dot, lower-cased.
 */
function normalizeName(name) {
  const trimmed = name.trim();
  const withoutDot = trimmed.endsWith(".") ? trimmed.slice(0, -1) : trimmed;
  return withoutDot.toLowerCase();
}

/**
 * Gives the comparable form of an IP address, so an IPv6 answer written another way is the same address: null when the
 * text is not an address, the text itself for an IPv4 address, and the compressed lower-case form for an IPv6 address.
 *
 * @param {string} text The address, as text.
 * @returns {string|null} The comparable form, or null when the text is not an IP address.
 */
function canonicalAddress(text) {
  if (typeof text !== "string") {
    return null;
  }
  const trimmed = text.trim();
  const version = isIP(trimmed);
  if (version === 0) {
    return null;
  }
  if (version === 4) {
    return trimmed;
  }

  // Node has no separate IPv6 canonicaliser, and the URL host parser is exactly that: it lower-cases the address and
  // compresses the zero groups, so "2001:0DB8:0:0:0:0:0:1" and "2001:db8::1" compare equal. isIP already accepted the
  // text as an IPv6 address, so the parse cannot fail and no catch is needed.
  return new URL(`https://[${trimmed}]/`).hostname.slice(1, -1);
}
