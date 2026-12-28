// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DnsResult, DnsStatus } from "../src/dns.js";

/**
 * Builds an OK TXT DNS result.
 *
 * @param {...string} records The TXT records.
 * @returns {DnsResult} The result.
 */
export function txt(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

/**
 * Builds an OK DNS result for address-like record types.
 *
 * @param {...string} records The records.
 * @returns {DnsResult} The result.
 */
export function dns(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

/**
 * Returns the selector result with the given name.
 *
 * @param {{selectors: Array<{selector: string}>}} result The DKIM result.
 * @param {string} name The selector name.
 * @returns {{selector: string}} The selector result.
 */
export function selectorOf(result, name) {
  const selector = result.selectors.find((candidate) => candidate.selector === name);
  if (!selector) {
    throw new Error(`no selector result for ${name}`);
  }
  return selector;
}

/**
 * Returns the finding with the given code.
 *
 * @param {{findings: Array<{code: string, severity: string}>}} result The result.
 * @param {string} code The finding code.
 * @returns {{code: string, severity: string}} The finding.
 */
export function required(result, code) {
  const finding = result.findings.find((candidate) => candidate.code === code);
  if (!finding) {
    throw new Error(`no finding has the code ${code}`);
  }
  return finding;
}

/**
 * Counts findings at the given severity.
 *
 * @param {{findings: Array<{severity: string}>}} result The result.
 * @param {string} severity The severity.
 * @returns {number} The count.
 */
export function countOf(result, severity) {
  return result.findings.filter((finding) => finding.severity === severity).length;
}
