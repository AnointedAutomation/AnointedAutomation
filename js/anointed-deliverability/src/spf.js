// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";

/**
 * Strips a trailing dot and lower-cases a DNS name, so one domain has one form.
 *
 * @param {string} name The name to normalize.
 * @returns {string} The normalized name.
 */
export function normalizeName(name) {
  const trimmed = name.trim();
  return (trimmed.endsWith(".") ? trimmed.slice(0, -1) : trimmed).toLowerCase();
}

/**
 * The TXT records that begin with `v=spf1`, which RFC 7208 treats as SPF policies.
 *
 * @param {import("./dns.js").DnsResult} answer The TXT answer.
 * @returns {string[]} Every SPF record, in DNS order.
 */
export function spfRecords(answer) {
  const records = [];
  for (const raw of answer.records) {
    const record = raw.trim();
    if (record.toLowerCase().startsWith("v=spf1")) {
      const next = record.charAt(6);
      if (record.length === 6 || next === " " || next === "\t") {
        records.push(record);
      }
    }
  }
  return records;
}

/**
 * Checks one domain's SPF policy against RFC 7208.
 *
 * @param {string} domain The domain to check.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every TXT lookup goes through.
 * @returns {Promise<DeliverabilityReport>} The findings.
 * @throws {TypeError} The domain or resolver is missing.
 */
export async function checkSpf(domain, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("A resolver is required.");
  }

  const name = normalizeName(domain);
  const report = new DeliverabilityReport();
  const answer = await resolver.queryTxt(name);
  const records = spfRecords(answer);

  if (records.length === 0) {
    report.add(new DeliverabilityFinding("spf.record.missing", DeliverabilitySeverity.Error, "The domain has no SPF record.", name, Docs.spf));
    return report;
  }
  if (records.length > 1) {
    report.add(new DeliverabilityFinding("spf.record.multiple", DeliverabilitySeverity.Error, "The domain has more than one SPF record.", `${records.length} records`, Docs.spf));
    return report;
  }

  const evaluation = new Evaluation(resolver);
  const valid = await evaluation.evaluate(name, records[0], 0, report);

  if (evaluation.lookups > 10) {
    report.add(new DeliverabilityFinding("spf.lookup.limit", DeliverabilitySeverity.Error, "The SPF record needs more than 10 DNS lookups.", `${evaluation.lookups} lookups`, Docs.spf));
  }
  if (evaluation.voids > 2) {
    report.add(new DeliverabilityFinding("spf.void.lookup.limit", DeliverabilitySeverity.Warning, "The SPF record has more than 2 void lookups.", `${evaluation.voids} void lookups`, Docs.spf));
  }
  if (report.errorCount === 0 && valid) {
    report.add(new DeliverabilityFinding("spf.valid", DeliverabilitySeverity.Info, "The SPF record is valid.", records[0], Docs.spf));
  }

  return report;
}

class Evaluation {
  #resolver;

  #visited = new Set();

  lookups = 0;

  voids = 0;

  constructor(resolver) {
    this.#resolver = resolver;
  }

  async evaluate(domain, record, depth, report) {
    const terms = record.split(/[ \t]+/).filter((term) => term !== "");
    if (terms.length === 0 || terms[0].toLowerCase() !== "v=spf1") {
      report.add(new DeliverabilityFinding("spf.version.invalid", DeliverabilitySeverity.Error, "The SPF record does not start with v=spf1.", record, Docs.spf));
      return false;
    }

    let valid = true;
    let hasAll = false;
    let hasRedirect = false;

    for (let i = 1; i < terms.length; i++) {
      const original = terms[i];
      let term = original;
      if (term.length > 1 && "+-~?".includes(term.charAt(0))) {
        term = term.slice(1);
      }

      if (term.toLowerCase() === "all") {
        hasAll = true;
        continue;
      }
      if (term.toLowerCase().startsWith("include:")) {
        this.lookups++;
        await this.#follow(term.slice(8), "include", depth, report);
        continue;
      }
      if (term.toLowerCase().startsWith("redirect=")) {
        this.lookups++;
        hasRedirect = true;
        await this.#follow(term.slice(9), "redirect", depth, report);
        continue;
      }
      if (isMechanism(term, "a") || isMechanism(term, "mx") || isMechanism(term, "ptr")) {
        this.lookups++;
        continue;
      }
      if (term.toLowerCase().startsWith("exists:")) {
        this.lookups++;
        continue;
      }
      if (term.toLowerCase().startsWith("ip4:") || term.toLowerCase().startsWith("ip6:")) {
        valid = validAddress(term, report) && valid;
        continue;
      }
      if (term.toLowerCase().startsWith("exp=")) {
        continue;
      }
      if (term.indexOf("=") > 0) {
        continue;
      }

      report.add(new DeliverabilityFinding("spf.mechanism.invalid", DeliverabilitySeverity.Error, "The SPF record has an unknown mechanism.", original, Docs.spf));
      valid = false;
    }

    if (!hasAll && !hasRedirect) {
      report.add(new DeliverabilityFinding("spf.all.missing", DeliverabilitySeverity.Warning, "The SPF record has no all mechanism.", record, Docs.spf));
    }

    return valid;
  }

  async #follow(target, kind, depth, report) {
    const name = normalizeName(target);
    const answer = await this.#resolver.queryTxt(name);
    const records = spfRecords(answer);

    if (records.length === 0) {
      this.voids++;
      const code = kind === "include" ? "spf.include.missing" : "spf.redirect.missing";
      const message = kind === "include"
        ? "An include names a domain with no SPF record."
        : "The redirect names a domain with no SPF record.";
      report.add(new DeliverabilityFinding(code, DeliverabilitySeverity.Error, message, name, Docs.spf));
      return;
    }
    if (records.length > 1) {
      report.add(new DeliverabilityFinding("spf.include.multiple", DeliverabilitySeverity.Error, "The target domain has more than one SPF record.", name, Docs.spf));
      return;
    }
    if (depth >= 10 || this.#visited.has(name)) {
      return;
    }

    this.#visited.add(name);
    await this.evaluate(name, records[0], depth + 1, report);
  }
}

function isMechanism(term, mechanism) {
  const lowered = term.toLowerCase();
  return lowered === mechanism
    || lowered.startsWith(`${mechanism}:`)
    || lowered.startsWith(`${mechanism}/`);
}

function validAddress(term, report) {
  const value = term.slice(4);
  const isV4 = term.toLowerCase().startsWith("ip4:");
  const isAddress = isV4
    ? /^\d{1,3}(\.\d{1,3}){3}(\/\d{1,2})?$/.test(value)
    : /^[0-9a-fA-F:]+(\/\d{1,3})?$/.test(value);
  if (isAddress) {
    return true;
  }

  report.add(new DeliverabilityFinding("spf.mechanism.invalid", DeliverabilitySeverity.Error, "The SPF record has an unknown mechanism.", term, Docs.spf));
  return false;
}
