// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Reads the JSON that axe-core writes, so the rendered-only checks a person runs in a browser land in the same report
 * as the native rules. The kit reads axe's JSON text only and ships no axe-core file, so this MIT package carries no
 * MPL-2.0 code.
 */

import { A11yFinding, A11yImpact, A11ySource, A11yStatus } from "./model.js";
import { logWarning } from "./log.js";

const MAX_SUMMARY_LENGTH = 300;

/**
 * Maps an axe impact name to the kit's impact.
 * @param {string|null|undefined} impact critical, serious, moderate, minor, null or undefined.
 * @returns {number} The impact; an unknown or missing one is serious.
 * @throws {TypeError} The impact is not a string when it is present.
 */
function parseImpact(impact) {
  if (impact === null || impact === undefined) {
    return A11yImpact.Serious;
  }
  if (typeof impact !== "string") {
    throw new TypeError("An axe violation impact is a string when it is present.");
  }
  switch (impact.trim().toLowerCase()) {
    case "critical":
      return A11yImpact.Critical;
    case "moderate":
      return A11yImpact.Moderate;
    case "minor":
      return A11yImpact.Minor;
    default:
      return A11yImpact.Serious;
  }
}

/** The first line of a failure summary, cut to a readable length. */
function firstLine(summary) {
  if (typeof summary !== "string") {
    return "";
  }
  const text = summary.trim().split(/[\r\n]/)[0].trim();
  return text.length <= MAX_SUMMARY_LENGTH ? text : text.slice(0, MAX_SUMMARY_LENGTH);
}

/**
 * Imports the violations of an axe-core JSON report.
 * @param {string} json The report text.
 * @param {string} pageUrl The absolute URL of the page the report was run on.
 * @returns {import("./model.js").A11yFinding[]} One finding per violation node, in report order.
 */
export function importAxe(json, pageUrl) {
  if (typeof json !== "string" || json.trim() === "") {
    throw new TypeError("An axe import needs the report text.");
  }
  if (typeof pageUrl !== "string" || pageUrl.trim() === "") {
    throw new TypeError("An axe import needs the page URL the report was run on.");
  }

  let report;
  try {
    report = JSON.parse(json);
  } catch (error) {
    logWarning("axe.importAxe", `The axe report for ${pageUrl} is not valid JSON, so the import stops.`, error);
    throw new TypeError(`The axe report is not valid JSON: ${error.message}`);
  }
  if (report === null || typeof report !== "object" || !Array.isArray(report.violations)) {
    throw new TypeError("The JSON is not an axe-core report: it has no violations array.");
  }

  const findings = [];
  for (const violation of report.violations) {
    const id = typeof violation.id === "string" ? violation.id : "";
    if (id.trim() === "") {
      throw new TypeError("An axe violation has no rule id.");
    }
    const help = typeof violation.help === "string" && violation.help.trim() !== ""
      ? violation.help
      : typeof violation.description === "string" && violation.description.trim() !== ""
        ? violation.description
        : null;
    if (help === null) {
      throw new TypeError(`The axe violation '${id}' has no help text.`);
    }

    for (const node of Array.isArray(violation.nodes) ? violation.nodes : []) {
      const target = Array.isArray(node.target) ? node.target.filter((part) => typeof part === "string") : [];
      if (target.length === 0) {
        throw new TypeError(`An axe node of '${id}' has no target element.`);
      }
      const summary = firstLine(node.failureSummary);
      findings.push(new A11yFinding(
        id,
        A11yStatus.Failed,
        parseImpact(violation.impact),
        pageUrl,
        target.join(" > "),
        typeof node.html === "string" && node.html.trim() !== "" ? node.html : `<${id}>`,
        summary.length === 0 ? help : `${help} ${summary}`,
        Number.isInteger(node.line) && node.line >= 1 ? node.line : 1,
        Number.isInteger(node.column) && node.column >= 1 ? node.column : 1,
        A11ySource.Axe,
      ));
    }
  }

  return findings;
}

/**
 * Merges imported findings into the native ones: one problem on one element becomes one finding with source Both.
 * @param {import("./model.js").A11yFinding[]} native The native findings of one page.
 * @param {import("./model.js").A11yFinding[]} imported The imported axe findings of the same page.
 * @returns {import("./model.js").A11yFinding[]} The merged findings, native order first.
 */
export function mergeFindings(native, imported) {
  if (!Array.isArray(native) || !Array.isArray(imported)) {
    throw new TypeError("A merge needs two findings lists.");
  }

  const merged = [...native];
  const indexes = new Map(merged.map((finding, index) => [`${finding.ruleId}|${finding.path}`, index]));
  for (const finding of imported) {
    const key = `${finding.ruleId}|${finding.path}`;
    const index = indexes.get(key);
    if (index === undefined) {
      merged.push(finding);
      continue;
    }
    const existing = merged[index];
    merged[index] = new A11yFinding(existing.ruleId, existing.status, existing.impact, existing.pageUrl, existing.path,
      existing.snippet, existing.message, existing.line, existing.column, A11ySource.Both);
  }

  return merged;
}
