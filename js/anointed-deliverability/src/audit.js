// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityReport } from "./finding.js";
import { normalizeName, checkSpf } from "./spf.js";
import { checkDkim } from "./dkim.js";
import { checkDmarc } from "./dmarc.js";
import { checkUnsubscribe } from "./unsubscribe.js";
import { checkBulk } from "./bulk.js";
import { checkCampaign } from "./campaign.js";
import { createCachingResolver } from "./cache.js";

/**
 * Runs every check for one domain: SPF, DKIM and DMARC through the resolver, the unsubscribe headers when supplied,
 * the bulk-sender score, and the 10DLC campaign when supplied.
 *
 * @param {string} domain The sending domain.
 * @param {{
 *   selectors: string[],
 *   headers?: Record<string, string> | null,
 *   profile?: { spamRatePercent: number, tlsEnabled: boolean, reverseDnsValid: boolean } | null,
 *   campaign?: object | null,
 * }} options The selectors, headers, profile and campaign.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every DNS lookup goes through.
 * @returns {Promise<DeliverabilityAuditResult>} The per-area reports, the score and the combined report.
 * @throws {TypeError} The domain, options or resolver is missing.
 */
export async function audit(domain, options, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (typeof options !== "object" || options === null) {
    throw new TypeError("Audit options are required.");
  }
  if (!Array.isArray(options.selectors) || options.selectors.length === 0) {
    throw new TypeError("At least one selector is required.");
  }
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("A resolver is required.");
  }

  const name = normalizeName(domain);
  // One query per name and type for the whole audit: a repeated include or alias costs one lookup.
  const cached = createCachingResolver(resolver);
  const spf = await checkSpf(name, cached);
  const dkim = await checkDkim(name, options.selectors, cached);
  const dmarc = await checkDmarc(name, cached);

  const headers = options.headers === undefined ? null : options.headers;
  const unsubscribe = headers === null ? new DeliverabilityReport() : checkUnsubscribe(headers);
  const profile = options.profile === undefined ? null : options.profile;
  const bulk = checkBulk(spf, dkim, dmarc, unsubscribe, profile);

  const campaignProfile = options.campaign === undefined ? null : options.campaign;
  const campaign = campaignProfile === null ? null : checkCampaign(campaignProfile);

  const report = new DeliverabilityReport();
  report.addRange(spf.findings);
  report.addRange(dkim.findings);
  report.addRange(dmarc.findings);
  if (headers !== null) {
    report.addRange(unsubscribe.findings);
  }
  report.addRange(bulk.report.findings);
  if (campaign !== null) {
    report.addRange(campaign.findings);
  }

  return new DeliverabilityAuditResult(name, spf, dkim, dmarc, unsubscribe, bulk, campaign, report);
}

/**
 * The result of one audit: the report for each area, the readiness score and every finding in one report.
 */
export class DeliverabilityAuditResult {
  /**
   * @param {string} domain The domain that was checked.
   * @param {DeliverabilityReport} spf The SPF findings.
   * @param {DeliverabilityReport} dkim The DKIM findings.
   * @param {DeliverabilityReport} dmarc The DMARC findings.
   * @param {DeliverabilityReport} unsubscribe The unsubscribe findings.
   * @param {{ score: number, report: DeliverabilityReport }} bulk The score and its findings.
   * @param {DeliverabilityReport | null} campaign The 10DLC findings.
   * @param {DeliverabilityReport} report Every finding in one report.
   */
  constructor(domain, spf, dkim, dmarc, unsubscribe, bulk, campaign, report) {
    this.domain = domain;
    this.spf = spf;
    this.dkim = dkim;
    this.dmarc = dmarc;
    this.unsubscribe = unsubscribe;
    this.bulk = bulk;
    this.campaign = campaign;
    this.report = report;
    this.score = bulk.score;
    this.passed = report.passed;
    Object.freeze(this);
  }

  /** The audit as the JSON shape the .NET package writes. */
  toJSON() {
    return this.report.toJSON();
  }

  /** Renders the audit as a readable multi-line report. */
  toText() {
    const lines = [
      `Deliverability audit for ${this.domain}`,
      `Score: ${this.score} of 100`,
      `Passed: ${this.passed ? "yes" : "no"}`,
      `Errors: ${this.report.errorCount}, warnings: ${this.report.warningCount}, info: ${this.report.infoCount}`,
    ];
    for (const finding of this.report.findings) {
      lines.push(`  ${finding.toString()}`);
    }
    return `${lines.join("\n")}\n`;
  }
}
