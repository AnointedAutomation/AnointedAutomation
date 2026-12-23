// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Severity values, matching AnointedAutomation.SEO.SeoSeverity. "none" is the undetermined value and is never
 * produced by a checker.
 */
export const SeoSeverity = Object.freeze({
  None: "none",
  Info: "info",
  Warning: "warning",
  Error: "error",
});

/**
 * One machine-readable result: a stable code, a severity, a message and the page it concerns.
 */
export class SeoFinding {
  /**
   * @param {string} code Stable dotted code, for example "meta.title.missing".
   * @param {string} severity One of SeoSeverity.
   * @param {string} message Human readable explanation.
   * @param {string} [page] The page, file or URL the finding concerns.
   */
  constructor(code, severity, message, page) {
    if (typeof code !== "string" || code.trim() === "") {
      throw new TypeError("A finding needs a code.");
    }
    if (severity === SeoSeverity.None || !Object.values(SeoSeverity).includes(severity)) {
      throw new TypeError("A finding needs a severity.");
    }
    if (typeof message !== "string" || message.trim() === "") {
      throw new TypeError("A finding needs a message.");
    }
    this.code = code;
    this.severity = severity;
    this.message = message;
    this.page = page;
  }

  toString() {
    return `[${this.severity}] ${this.code}: ${this.message}${this.page ? ` (${this.page})` : ""}`;
  }

  toJSON() {
    return findingJson(this, false);
  }
}

export function findingJson(finding, includePageAlways = true) {
  const base = {
    code: finding.code,
    severity: finding.severity,
    message: finding.message,
  };
  if (includePageAlways) {
    return { ...base, page: finding.page ?? null };
  }
  return finding.page ? { ...base, page: finding.page } : base;
}

export function reportJson(report) {
  return {
    passed: report.passed,
    score: report.score,
    errors: report.errorCount,
    warnings: report.warningCount,
    info: report.infoCount,
    findings: report.findings.map((finding) => findingJson(finding, false)),
  };
}

const COST = { [SeoSeverity.Error]: 25, [SeoSeverity.Warning]: 8, [SeoSeverity.Info]: 1 };

/**
 * A set of findings with a 0-100 score. Errors cost 25 points, warnings 8 and info 1, floored at 0; callers decide
 * what a passing score is.
 */
export class SeoReport {
  /** @param {Iterable<SeoFinding>} [findings] */
  constructor(findings) {
    this.findings = findings ? Array.from(findings) : [];
  }

  /** Adds one finding. */
  add(finding) {
    if (!(finding instanceof SeoFinding)) {
      throw new TypeError("add() takes a SeoFinding.");
    }
    this.findings.push(finding);
    return this;
  }

  /** Adds every finding of another report. */
  addRange(report) {
    if (report && Array.isArray(report.findings)) {
      this.findings.push(...report.findings);
    }
    return this;
  }

  /** Counts findings of one severity. */
  count(severity) {
    return this.findings.filter((finding) => finding.severity === severity).length;
  }

  get errorCount() {
    return this.count(SeoSeverity.Error);
  }

  get warningCount() {
    return this.count(SeoSeverity.Warning);
  }

  get infoCount() {
    return this.count(SeoSeverity.Info);
  }

  get passed() {
    return this.errorCount === 0;
  }

  get score() {
    let score = 100;
    for (const finding of this.findings) {
      score -= COST[finding.severity] || 0;
    }
    return score < 0 ? 0 : score;
  }
}
