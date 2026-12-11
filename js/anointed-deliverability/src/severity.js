// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * How much a finding matters. `None` is the undetermined value (value 0 for the enum convention); a check never
 * reports it.
 */
export const DeliverabilitySeverity = Object.freeze({
  None: 0,
  Info: 1,
  Warning: 2,
  Error: 3,
});

const SEVERITY_NAMES = Object.freeze({
  [DeliverabilitySeverity.Info]: "Info",
  [DeliverabilitySeverity.Warning]: "Warning",
  [DeliverabilitySeverity.Error]: "Error",
});

/**
 * One machine-readable result: a stable code, a severity, a human message and the domain, selector, header or campaign
 * it concerns. The shape matches the .NET `DeliverabilityFinding`, so both stacks report the same way.
 */
export class DeliverabilityFinding {
  /**
   * @param {object} fields
   * @param {string} fields.code Stable dotted code, for example `spf.record.missing`.
   * @param {1|2|3} fields.severity How much it matters; `None` is rejected.
   * @param {string} fields.message Human readable explanation.
   * @param {string|null} [fields.subject] The domain, selector, header or campaign id it concerns.
   */
  constructor(fields) {
    const { code, severity, message, subject = null } = fields ?? {};

    if (typeof code !== "string" || code.trim() === "") {
      throw new TypeError("A finding needs a code.");
    }
    if (severity !== DeliverabilitySeverity.Info
      && severity !== DeliverabilitySeverity.Warning
      && severity !== DeliverabilitySeverity.Error) {
      throw new TypeError("A finding needs a severity other than None.");
    }
    if (typeof message !== "string" || message.trim() === "") {
      throw new TypeError("A finding needs a message.");
    }

    this.code = code;
    this.severity = severity;
    this.message = message;
    this.subject = subject;
    Object.freeze(this);
  }

  /** Renders the finding as `[Severity] code: message (subject)`. */
  toString() {
    const suffix = typeof this.subject === "string" && this.subject.trim() !== ""
      ? ` (${this.subject})`
      : "";
    return `[${SEVERITY_NAMES[this.severity]}] ${this.code}: ${this.message}${suffix}`;
  }
}
