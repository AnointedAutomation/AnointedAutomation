// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";
import { normalizeName } from "./spf.js";
import { parseTags } from "./records.js";

/**
 * Checks one domain's DMARC policy against RFC 7489.
 *
 * @param {string} domain The domain to check.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every TXT lookup goes through.
 * @returns {Promise<DeliverabilityReport>} The findings.
 * @throws {TypeError} The domain or resolver is missing.
 */
export async function checkDmarc(domain, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("A resolver is required.");
  }

  const name = normalizeName(domain);
  const queryName = `_dmarc.${name}`;
  const report = new DeliverabilityReport();
  const answer = await resolver.queryTxt(queryName);
  const records = answer.records.map((record) => record.trim());

  if (records.length === 0) {
    report.add(new DeliverabilityFinding("dmarc.record.missing", DeliverabilitySeverity.Error, "The domain has no DMARC record.", queryName, Docs.dmarc));
    return report;
  }

  const policies = records.filter((record) => {
    const lowered = record.toLowerCase();
    if (!lowered.startsWith("v=dmarc1")) {
      return false;
    }
    const next = record.charAt(8);
    return record.length === 8 || next === ";" || next === " ";
  });

  if (policies.length === 0) {
    report.add(new DeliverabilityFinding("dmarc.version.invalid", DeliverabilitySeverity.Error, "The DMARC record does not start with v=DMARC1.", records[0], Docs.dmarc));
    return report;
  }
  if (policies.length > 1) {
    report.add(new DeliverabilityFinding("dmarc.record.multiple", DeliverabilitySeverity.Error, "The domain has more than one DMARC record.", `${policies.length} records`, Docs.dmarc));
    return report;
  }

  const record = policies[0];
  const tags = parseTags(record);

  if (!tags.has("p")) {
    report.add(new DeliverabilityFinding("dmarc.policy.missing", DeliverabilitySeverity.Error, "The DMARC record has no p tag.", record, Docs.dmarc));
  } else {
    const policy = tags.get("p");
    if (!isPolicy(policy)) {
      report.add(new DeliverabilityFinding("dmarc.policy.invalid", DeliverabilitySeverity.Error, "The DMARC policy is not none, quarantine or reject.", `p=${policy}`, Docs.dmarc));
    } else if (policy.toLowerCase() === "none") {
      report.add(new DeliverabilityFinding("dmarc.policy.none", DeliverabilitySeverity.Warning, "The DMARC policy is none, so failing mail is only reported.", "p=none", Docs.google));
    }
  }

  if (tags.has("sp") && !isPolicy(tags.get("sp"))) {
    report.add(new DeliverabilityFinding("dmarc.subdomain.policy.invalid", DeliverabilitySeverity.Error, "The DMARC sp policy is not none, quarantine or reject.", `sp=${tags.get("sp")}`, Docs.dmarc));
  }

  if (tags.has("pct")) {
    const pct = tags.get("pct");
    const percent = Number(pct);
    if (!/^\d+$/.test(pct) || percent < 0 || percent > 100) {
      report.add(new DeliverabilityFinding("dmarc.pct.invalid", DeliverabilitySeverity.Error, "The DMARC pct tag is not a number from 0 to 100.", `pct=${pct}`, Docs.dmarc));
    } else if (percent < 100) {
      report.add(new DeliverabilityFinding("dmarc.pct.partial", DeliverabilitySeverity.Warning, "The DMARC record applies its policy to less than 100 percent of mail.", `pct=${pct}`, Docs.dmarc));
    }
  }

  if (!tags.has("rua")) {
    report.add(new DeliverabilityFinding("dmarc.rua.missing", DeliverabilitySeverity.Warning, "The DMARC record has no rua address, so no aggregate reports arrive.", record, Docs.dmarc));
  } else {
    for (const raw of tags.get("rua").split(",")) {
      const address = raw.trim();
      if (!address.toLowerCase().startsWith("mailto:")) {
        report.add(new DeliverabilityFinding("dmarc.rua.invalid", DeliverabilitySeverity.Error, "A DMARC rua address is not a mailto URI.", address, Docs.dmarc));
      }
    }
  }

  reportAlignment(report, tags, "adkim");
  reportAlignment(report, tags, "aspf");

  if (report.errorCount === 0) {
    report.add(new DeliverabilityFinding("dmarc.valid", DeliverabilitySeverity.Info, "The DMARC record is valid.", record, Docs.dmarc));
  }

  return report;
}

function isPolicy(value) {
  if (typeof value !== "string") {
    return false;
  }
  const lowered = value.toLowerCase();
  return lowered === "none" || lowered === "quarantine" || lowered === "reject";
}

function reportAlignment(report, tags, name) {
  if (!tags.has(name)) {
    return;
  }
  const value = tags.get(name);
  const lowered = value.toLowerCase();
  if (lowered === "r" || lowered === "s") {
    return;
  }

  report.add(new DeliverabilityFinding("dmarc.alignment.invalid", DeliverabilitySeverity.Error, "adkim and aspf must be r or s.", `${name}=${value}`, Docs.dmarc));
}
