// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Severity values, a lower-case string so the JSON report matches the .NET `ToJson()` output. `none` is the
 * undetermined value and a check never reports it.
 */
export const DeliverabilitySeverity = Object.freeze({
  None: "none",
  Info: "info",
  Warning: "warning",
  Error: "error",
});

const SEVERITY_RANK = Object.freeze({
  [DeliverabilitySeverity.Info]: 1,
  [DeliverabilitySeverity.Warning]: 2,
  [DeliverabilitySeverity.Error]: 3,
});

/**
 * One machine-readable result: a stable code, a severity, a human message, the raw record or header text it is about
 * and the specification or guideline that explains the rule. The shape matches the .NET `DeliverabilityFinding`.
 */
export class DeliverabilityFinding {
  /**
   * @param {string} code Stable dotted code, for example "spf.record.missing".
   * @param {"info"|"warning"|"error"} severity How much it matters; "none" is rejected.
   * @param {string} message Human readable explanation.
   * @param {string} evidence The raw record, header or value the finding is about.
   * @param {string} docUrl Absolute https RFC or guideline URL that explains the rule.
   * @throws {TypeError} The code, message, evidence or docUrl is missing, or the severity is none.
   */
  constructor(code, severity, message, evidence, docUrl) {
    if (typeof code !== "string" || code.trim() === "") {
      throw new TypeError("A finding needs a code.");
    }
    if (!Object.hasOwn(SEVERITY_RANK, severity)) {
      throw new TypeError("A finding needs a severity other than none.");
    }
    if (typeof message !== "string" || message.trim() === "") {
      throw new TypeError("A finding needs a message.");
    }
    if (typeof evidence !== "string" || evidence.trim() === "") {
      throw new TypeError("A finding needs evidence.");
    }
    if (typeof docUrl !== "string" || docUrl.trim() === "") {
      throw new TypeError("A finding needs a documentation URL.");
    }

    this.code = code;
    this.severity = severity;
    this.message = message;
    this.evidence = evidence;
    this.docUrl = docUrl;
    Object.freeze(this);
  }

  /** Renders the finding as `[severity] code: message (evidence) docUrl`. */
  toString() {
    return `[${this.severity}] ${this.code}: ${this.message} (${this.evidence}) ${this.docUrl}`;
  }
}

/**
 * A set of findings with the counts and the verdict every check reports through. Findings are sorted
 * deterministically on read: severity descending, then code and evidence ordinal, so two runs over the same answers
 * produce the same output.
 */
export class DeliverabilityReport {
  #findings = [];

  /** Adds one finding to the report. */
  add(finding) {
    if (!(finding instanceof DeliverabilityFinding)) {
      throw new TypeError("add() takes a DeliverabilityFinding.");
    }
    this.#findings.push(finding);
    return this;
  }

  /** Adds every finding of an iterable. */
  addRange(findings) {
    if (typeof findings !== "object" || findings === null || typeof findings[Symbol.iterator] !== "function") {
      throw new TypeError("addRange() takes an iterable of findings.");
    }
    for (const finding of findings) {
      this.add(finding);
    }
    return this;
  }

  /** Every finding, sorted by severity descending, then code and evidence ordinal. */
  get findings() {
    return [...this.#findings].sort(compareFindings);
  }

  /** True when no finding has the error severity. */
  get passed() {
    return this.errorCount === 0;
  }

  /** Number of error findings. */
  get errorCount() {
    return this.count(DeliverabilitySeverity.Error);
  }

  /** Number of warning findings. */
  get warningCount() {
    return this.count(DeliverabilitySeverity.Warning);
  }

  /** Number of info findings. */
  get infoCount() {
    return this.count(DeliverabilitySeverity.Info);
  }

  /** Counts findings of one severity. */
  count(severity) {
    return this.#findings.filter((finding) => finding.severity === severity).length;
  }

  /**
   * The report as the JSON shape the .NET `ToJson()` writes:
   * `{passed, errorCount, warningCount, infoCount, findings: [{code, severity, message, evidence, docUrl}]}`.
   */
  toJSON() {
    return {
      passed: this.passed,
      errorCount: this.errorCount,
      warningCount: this.warningCount,
      infoCount: this.infoCount,
      findings: this.findings.map((finding) => ({
        code: finding.code,
        severity: finding.severity,
        message: finding.message,
        evidence: finding.evidence,
        docUrl: finding.docUrl,
      })),
    };
  }
}

function compareFindings(left, right) {
  const bySeverity = SEVERITY_RANK[right.severity] - SEVERITY_RANK[left.severity];
  if (bySeverity !== 0) {
    return bySeverity;
  }
  if (left.code !== right.code) {
    return left.code < right.code ? -1 : 1;
  }
  if (left.evidence !== right.evidence) {
    return left.evidence < right.evidence ? -1 : 1;
  }
  return 0;
}
