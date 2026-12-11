// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";

/**
 * Scores Gmail and Yahoo bulk-sender readiness. Each authentication area that reports an error costs 20 points, a high
 * spam rate costs 20, and every warning costs 5, so the score reaches 0 only through real problems.
 *
 * @param {DeliverabilityReport} spf The SPF report.
 * @param {DeliverabilityReport} dkim The DKIM report.
 * @param {DeliverabilityReport} dmarc The DMARC report.
 * @param {DeliverabilityReport} unsubscribe The unsubscribe header report.
 * @param {{ spamRatePercent: number, tlsEnabled: boolean, reverseDnsValid: boolean } | null} profile The measured
 *   sending profile, or null when nothing was measured.
 * @returns {{ score: number, report: DeliverabilityReport }} The score and the findings.
 * @throws {TypeError} A report is missing.
 */
export function checkBulk(spf, dkim, dmarc, unsubscribe, profile) {
  for (const [name, report] of [["spf", spf], ["dkim", dkim], ["dmarc", dmarc], ["unsubscribe", unsubscribe]]) {
    if (!(report instanceof DeliverabilityReport)) {
      throw new TypeError(`The ${name} report is required.`);
    }
  }
  if (profile !== null && profile !== undefined) {
    assertProfile(profile);
  }

  const report = new DeliverabilityReport();
  let score = 100;

  score -= reportArea(report, spf, "SPF", "readiness.spf.failed", Docs.spf);
  score -= reportArea(report, dkim, "DKIM", "readiness.dkim.failed", Docs.dkim);
  score -= reportArea(report, dmarc, "DMARC", "readiness.dmarc.failed", Docs.dmarc);
  score -= reportArea(report, unsubscribe, "unsubscribe headers", "readiness.unsubscribe.failed", Docs.oneClick);

  if (profile === null || profile === undefined) {
    report.add(new DeliverabilityFinding("readiness.profile.skipped", DeliverabilitySeverity.Info, "No spam rate, TLS or reverse DNS was provided, so those checks were skipped.", "profile", Docs.google));
  } else {
    if (profile.spamRatePercent >= 0.3) {
      score -= 20;
      report.add(new DeliverabilityFinding("readiness.spam-rate.high", DeliverabilitySeverity.Error, "The spam rate is 0.30 percent or more, so bulk mail is filtered.", `${profile.spamRatePercent.toFixed(2)} percent`, Docs.google));
    } else if (profile.spamRatePercent >= 0.1) {
      score -= 5;
      report.add(new DeliverabilityFinding("readiness.spam-rate.elevated", DeliverabilitySeverity.Warning, "The spam rate is 0.10 percent or more; aim below 0.10 percent.", `${profile.spamRatePercent.toFixed(2)} percent`, Docs.google));
    }

    if (!profile.reverseDnsValid) {
      score -= 5;
      report.add(new DeliverabilityFinding("readiness.reverse-dns.missing", DeliverabilitySeverity.Warning, "Forward and reverse DNS do not agree for the sending address.", "reverse DNS", Docs.google));
    }
    if (!profile.tlsEnabled) {
      score -= 5;
      report.add(new DeliverabilityFinding("readiness.tls.missing", DeliverabilitySeverity.Warning, "The sending host does not offer TLS.", "TLS", Docs.google));
    }
  }

  if (score < 0) {
    score = 0;
  }

  report.add(new DeliverabilityFinding("readiness.score", DeliverabilitySeverity.Info, `Bulk-sender readiness score is ${score} of 100.`, `${score}`, Docs.google));
  return { score, report };
}

function reportArea(report, area, label, code, docUrl) {
  if (area.errorCount === 0) {
    return 0;
  }

  report.add(new DeliverabilityFinding(code, DeliverabilitySeverity.Error, `${label} has an error, so bulk mail from this domain is rejected or spam-foldered.`, `${area.errorCount} errors`, docUrl));
  return 20;
}

function assertProfile(profile) {
  if (typeof profile !== "object" || profile === null) {
    throw new TypeError("A profile must be an object.");
  }
  if (typeof profile.spamRatePercent !== "number" || Number.isNaN(profile.spamRatePercent)
    || profile.spamRatePercent < 0 || profile.spamRatePercent > 100) {
    throw new TypeError("spamRatePercent must be from 0 to 100.");
  }
  if (typeof profile.tlsEnabled !== "boolean" || typeof profile.reverseDnsValid !== "boolean") {
    throw new TypeError("tlsEnabled and reverseDnsValid must be booleans.");
  }
}
