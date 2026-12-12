// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Writes a run as SARIF 2.1.0, so GitHub code scanning and any other SARIF reader shows the findings beside the code
 * review. A critical or serious finding is an error, moderate a warning and minor a note, and findings that need review
 * are notes so they never block a build. It is the npm mirror of A11ySarifExport in AnointedAutomation.A11yAudit: the
 * same document, written with the same escaping, so a pipeline can compare the two stacks.
 */

import { allFindings } from "./engine.js";
import { ruleRegistry } from "./registry.js";

/** The SARIF version this writer produces. */
export const SARIF_VERSION = "2.1.0";

const USES = [
  [0x2B, "\\u002B"],
  [0x26, "\\u0026"],
  [0x27, "\\u0027"],
  [0x3C, "\\u003C"],
  [0x3E, "\\u003E"],
  [0x22, "\\u0022"],
];

/** Escapes one string the way the .NET JSON writer does, so both stacks write the same bytes. */
function jsonString(value) {
  if (typeof value !== "string") {
    throw new TypeError("The SARIF document needs text to write.");
  }

  let escaped = "\"";
  for (let index = 0; index < value.length; index++) {
    const unit = value.charCodeAt(index);
    if (unit === 0x5C) {
      escaped = `${escaped}\\\\`;
      continue;
    }
    if (unit === 0x0A) {
      escaped = `${escaped}\\n`;
      continue;
    }
    if (unit === 0x0D) {
      escaped = `${escaped}\\r`;
      continue;
    }
    if (unit === 0x09) {
      escaped = `${escaped}\\t`;
      continue;
    }
    if (unit === 0x08) {
      escaped = `${escaped}\\b`;
      continue;
    }
    if (unit === 0x0C) {
      escaped = `${escaped}\\f`;
      continue;
    }
    const special = USES.find((entry) => entry[0] === unit);
    if (special !== undefined) {
      escaped = escaped + special[1];
      continue;
    }
    if (unit < 0x20 || unit > 0x7E) {
      escaped = `${escaped}\\u${unit.toString(16).toUpperCase().padStart(4, "0")}`;
      continue;
    }
    escaped = escaped + value[index];
  }
  return `${escaped}"`;
}

/** Writes one JSON value in the indented shape the .NET JSON writer produces. */
function writeValue(value, depth) {
  if (typeof value === "string") {
    return jsonString(value);
  }
  if (typeof value === "number") {
    if (!Number.isInteger(value)) {
      throw new TypeError("The SARIF document writes whole numbers only.");
    }
    return String(value);
  }
  if (Array.isArray(value)) {
    if (value.length === 0) {
      return "[]";
    }
    const pad = "  ".repeat(depth + 1);
    const close = "  ".repeat(depth);
    return `[\n${value.map((entry) => pad + writeValue(entry, depth + 1)).join(",\n")}\n${close}]`;
  }
  if (value !== null && typeof value === "object") {
    const keys = Object.keys(value);
    if (keys.length === 0) {
      return "{}";
    }
    const pad = "  ".repeat(depth + 1);
    const close = "  ".repeat(depth);
    const entries = keys.map((key) => `${pad}${jsonString(key)}: ${writeValue(value[key], depth + 1)}`);
    return `{\n${entries.join(",\n")}\n${close}}`;
  }
  throw new TypeError("The SARIF document holds text, whole numbers, lists and objects only.");
}

/** Finds a rule of the kit by id, or null for an imported axe rule. */
function findRule(ruleId) {
  for (const rule of ruleRegistry.allRules()) {
    if (rule.id === ruleId) {
      return rule;
    }
  }
  return null;
}

/** Writes one SARIF rule, with its criterion, level and help page when the kit knows it. */
function writeRule(ruleId) {
  const rule = findRule(ruleId);
  if (rule === null) {
    return { id: ruleId, shortDescription: { text: `Imported axe-core rule ${ruleId}` } };
  }
  return {
    id: ruleId,
    shortDescription: { text: rule.help },
    help: { text: rule.help },
    helpUri: rule.helpUrl,
    properties: { wcagLevel: rule.level === 2 ? "AA" : "A", wcagCriteria: [...rule.criteria] },
  };
}

/** Maps a finding to a SARIF level. */
function levelOf(finding) {
  if (finding.status === 2) {
    return "note";
  }
  if (finding.impact === 4 || finding.impact === 3) {
    return "error";
  }
  return finding.impact === 2 ? "warning" : "note";
}

/** Writes one SARIF result for a finding. */
function writeResult(finding) {
  return {
    ruleId: finding.ruleId,
    level: levelOf(finding),
    message: { text: finding.message },
    locations: [{
      physicalLocation: {
        artifactLocation: { uri: finding.pageUrl },
        region: { startLine: finding.line, startColumn: finding.column },
      },
    }],
    properties: {
      impact: impactName(finding.impact),
      status: finding.status === 2 ? "NeedsReview" : "Failed",
      source: sourceName(finding.source),
      elementPath: finding.path,
      snippet: finding.snippet,
    },
  };
}

/** The lower-case impact name the SARIF properties carry. */
function impactName(impact) {
  switch (impact) {
    case 4:
      return "critical";
    case 3:
      return "serious";
    case 2:
      return "moderate";
    default:
      return "minor";
  }
}

/** The source name the SARIF properties carry. */
function sourceName(source) {
  switch (source) {
    case 2:
      return "Axe";
    case 3:
      return "Both";
    default:
      return "Native";
  }
}

/**
 * Writes a run as a SARIF 2.1.0 document.
 * @param {object} site The run to write.
 * @returns {string} The SARIF document, with no trailing newline.
 */
export function toSarif(site) {
  if (site === null || typeof site !== "object") {
    throw new TypeError("A SARIF document needs the site result.");
  }

  const findings = allFindings(site);
  const ruleIds = [...new Set(findings.map((finding) => finding.ruleId))]
    .sort((left, right) => (left < right ? -1 : left > right ? 1 : 0));

  return writeValue({
    $schema: "https://json.schemastore.org/sarif-2.1.0.json",
    version: SARIF_VERSION,
    runs: [{
      tool: {
        driver: {
          name: "AnointedAutomation.A11yAudit",
          informationUri: "https://github.com/AnointedAutomation/AnointedAutomation",
          semanticVersion: "1.0.0",
          rules: ruleIds.map(writeRule),
        },
      },
      results: findings.map(writeResult),
    }],
  }, 0);
}
