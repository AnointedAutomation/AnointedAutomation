// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The baseline file: the problems a team has agreed to fix later, so the CI gate fails only on a new one. The JSON matches
 * the .NET `A11yBaseline` (version 1, a sorted list of rule id, page URL and selector path), so one file serves both
 * stacks.
 */

import { allFindings } from "./engine.js";
import { logWarning } from "./log.js";
import { A11yStatus } from "./model.js";

/** The only baseline format this version reads. */
export const BASELINE_VERSION = 1;

/** The key of one accepted finding. */
function key(ruleId, pageUrl, path) {
  return `${ruleId}|${pageUrl}|${path}`;
}

/**
 * The key of a finding from a run. Every part is required: a finding without a page URL is refused instead of quietly
 * taking the site URL, so the key a baseline writes and the key `contains` looks up are always the same.
 * @param {import("./model.js").A11yFinding} finding The finding.
 * @returns {string} The key.
 * @throws {TypeError} The finding is null, or its rule id, page URL or path is missing.
 */
function keyOf(finding) {
  if (finding === null || typeof finding !== "object") {
    throw new TypeError("A baseline needs the findings.");
  }
  for (const name of ["ruleId", "pageUrl", "path"]) {
    if (typeof finding[name] !== "string" || finding[name].trim() === "") {
      throw new TypeError(`A baseline finding needs a ${name}.`);
    }
  }
  return key(finding.ruleId, finding.pageUrl, finding.path);
}

/**
 * Reads a baseline file.
 * @param {string} json The file text.
 * @returns {{count: number, keys: Set<string>, contains: (finding: import("./model.js").A11yFinding) => boolean}} The baseline.
 */
export function parseBaseline(json) {
  validateBaselineText(json);
  const data = readBaselineJson(json);
  const keys = readBaselineEntries(data);
  return {
    count: keys.size,
    keys,
    contains: (finding) => keys.has(keyOf(finding)),
  };
}

function validateBaselineText(json) {
  if (typeof json !== "string" || json.trim() === "") {
    throw new TypeError("A baseline needs its JSON text.");
  }
}

function readBaselineJson(json) {
  let data;
  try {
    data = JSON.parse(json);
  } catch (error) {
    logWarning("baseline.parseBaseline", "The baseline text is not valid JSON, so the baseline cannot load.", error);
    throw new TypeError(`The baseline is not valid JSON: ${error.message}`);
  }
  if (data === null || typeof data !== "object" || data.version !== BASELINE_VERSION) {
    throw new TypeError(`A baseline must carry "version": ${BASELINE_VERSION}.`);
  }
  if (!Array.isArray(data.findings)) {
    throw new TypeError("A baseline must carry a findings array.");
  }
  return data;
}

function readBaselineEntries(data) {
  const keys = new Set();
  for (const entry of data.findings) {
    validateBaselineEntry(entry);
    keys.add(key(entry.ruleId, entry.pageUrl, entry.path));
  }
  return keys;
}

function validateBaselineEntry(entry) {
  for (const name of ["ruleId", "pageUrl", "path"]) {
    if (typeof entry[name] !== "string" || entry[name].trim() === "") {
      throw new TypeError(`A baseline finding needs a ${name}.`);
    }
  }
}

/**
 * Builds a baseline from a run's findings. Each finding carries its own page URL, so the key it is written with is the key
 * `contains` looks up; a finding without one is refused.
 * @param {import("./model.js").A11yFinding[]} findings The accepted findings.
 * @returns {{count: number, keys: Set<string>, contains: (finding: import("./model.js").A11yFinding) => boolean, toJson: () => string}} The baseline.
 * @throws {TypeError} The findings are not a list, or one has no rule id, page URL or path.
 */
export function baselineFromFindings(findings) {
  if (!Array.isArray(findings)) {
    throw new TypeError("A baseline needs the findings.");
  }
  const keys = new Set(findings.map((finding) => keyOf(finding)));
  return {
    count: keys.size,
    keys,
    contains: (finding) => keys.has(keyOf(finding)),
    toJson: () => baselineJson(keys),
  };
}

/** Writes the baseline as JSON in a stable order. */
function baselineJson(keys) {
  const entries = [...keys].sort().map((entry) => {
    const first = entry.indexOf("|");
    const last = entry.lastIndexOf("|");
    return {
      ruleId: entry.slice(0, first),
      pageUrl: entry.slice(first + 1, last),
      path: entry.slice(last + 1),
    };
  });
  return `${JSON.stringify({ version: BASELINE_VERSION, findings: entries }, null, 2)}\n`;
}

/**
 * Writes a baseline from a site result, ready for a file.
 * @param {object} site The site result.
 * @returns {object} The baseline, with its JSON text.
 */
export function baselineFromSite(site) {
  return baselineFromFindings(allFindings(site).filter((finding) => finding.status === A11yStatus.Failed));
}
