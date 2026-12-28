// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Reads the JSON an axe-core run wrote on the user's machine and merges its violations and incomplete items into a site
 * result, so the checks that need a browser (color contrast, focus order) land in the same report as the native rules.
 * The kit contains no axe-core code and copies none of its rule text: it reads the JSON text only, a known id gets our
 * own sentence, and an unknown id gets axe's help, credited to axe-core.
 */

import { failedByImpact } from "./engine.js";
import { logWarning } from "./log.js";
import { A11yFinding, A11yImpact, A11yLevel, A11yRule, A11ySource, A11yStatus } from "./model.js";
import { ruleRegistry } from "./registry.js";

const HELP_URL_PREFIX = "https://www.w3.org/WAI/WCAG22/Understanding/";
const WCAG_TAG = /^wcag\d{3,4}$/;
const LEVEL_A_TAGS = new Set(["wcag2a", "wcag21a", "wcag22a"]);
const LEVEL_AA_TAGS = new Set(["wcag2aa", "wcag21aa", "wcag22aa"]);

/** Our own text and default impact for the axe ids a rendered-only check reports. */
const RULE_TEXTS = new Map([
  ["color-contrast", ["The text and its background are too close in color, so many people cannot read it. Make the colors further apart.", A11yImpact.Serious]],
  ["focus-order-semantics", ["This element takes focus in an order a person cannot follow. Put the page in a reading order a keyboard follows.", A11yImpact.Minor]],
  ["scrollable-region-focusable", ["A scrolling area cannot be reached or scrolled with a keyboard. Make the area focusable and let the arrow keys scroll it.", A11yImpact.Serious]],
  ["nested-interactive", ["One interactive element sits inside another, so a person cannot use both. Make one element do the job.", A11yImpact.Serious]],
  ["target-size", ["A control is too small to tap or click reliably. Make the target at least 24 by 24 pixels.", A11yImpact.Serious]],
  ["frame-focusable-content", ["Content inside a frame cannot take focus, so a keyboard cannot reach it. Remove the frame or let its content take focus.", A11yImpact.Serious]],
  ["aria-dialog-name", ["A dialog has no name, so a screen reader cannot say what it is. Give the dialog a label.", A11yImpact.Serious]],
  ["video-caption", ["A video has no captions, so a deaf person misses its sound. Add captions to the video.", A11yImpact.Critical]],
  ["audio-caption", ["An audio file has no transcript, so a deaf person misses it. Add a transcript next to the player.", A11yImpact.Critical]],
  ["css-orientation-lock", ["The page blocks one screen orientation, so a person who cannot turn the device cannot read it. Let the page work in both orientations.", A11yImpact.Serious]],
  ["avoid-inline-spacing", ["The page sets text spacing so that a person cannot change it. Remove the inline text spacing that blocks the setting.", A11yImpact.Serious]],
  ["link-in-text-block", ["A link inside a paragraph is not underlined, so a person cannot tell it from the words around it. Underline the link or make it clearly different.", A11yImpact.Serious]],
]);

/** An axe results file this kit cannot read. */
export class AxeImportError extends Error {
  /** @param {string} message What is wrong with the file, for the user. */
  constructor(message) {
    super(message);
    this.name = "AxeImportError";
  }
}

/** Reads a string property, or null when it is missing or not a string. */
function readString(value, name) {
  return value !== null && typeof value === "object" && typeof value[name] === "string" ? value[name] : null;
}

/** Reads the tags of an axe rule. */
function readTags(rule) {
  return Array.isArray(rule.tags) ? rule.tags.filter((tag) => typeof tag === "string") : [];
}

/** Maps the WCAG tags of an axe rule to criteria, in tag order and without a duplicate. */
function readCriteria(tags) {
  const criteria = [];
  const seen = new Set();
  for (const tag of tags) {
    if (!WCAG_TAG.test(tag)) {
      continue;
    }
    const digits = tag.slice(4);
    const criterion = `${digits.slice(0, 1)}.${digits.slice(1, 2)}.${digits.slice(2)}`;
    if (!seen.has(criterion)) {
      seen.add(criterion);
      criteria.push(criterion);
    }
  }
  return criteria;
}

/** Reads the conformance level of an axe rule from its tags. */
function readLevel(tags) {
  if (tags.some((tag) => LEVEL_AA_TAGS.has(tag))) {
    return A11yLevel.AA;
  }
  return tags.some((tag) => LEVEL_A_TAGS.has(tag)) ? A11yLevel.A : A11yLevel.None;
}

/** Maps an axe impact name to the kit's impact, or None when the text names none. */
function parseImpact(impact) {
  if (typeof impact !== "string") {
    return A11yImpact.None;
  }
  switch (impact.trim().toLowerCase()) {
    case "critical":
      return A11yImpact.Critical;
    case "serious":
      return A11yImpact.Serious;
    case "moderate":
      return A11yImpact.Moderate;
    case "minor":
      return A11yImpact.Minor;
    default:
      return A11yImpact.None;
  }
}

/** Reads the selector path of a node, joining an iframe step with >>>. */
function readTarget(node) {
  if (!Array.isArray(node.target)) {
    return "";
  }
  const selectors = [];
  for (const part of node.target) {
    if (typeof part === "string" && part.trim() !== "") {
      selectors.push(part.trim());
      continue;
    }
    if (!Array.isArray(part)) {
      continue;
    }
    const inner = part.filter((entry) => typeof entry === "string" && entry.trim() !== "").map((entry) => entry.trim());
    if (inner.length > 0) {
      selectors.push(inner.join(" > "));
    }
  }
  return selectors.join(" >>> ");
}

/** Reads the first line of a failure summary. */
function firstLine(summary) {
  if (typeof summary !== "string") {
    return "";
  }
  return summary.trim().split(/[\r\n]/)[0].trim();
}

/** Builds the rule of an imported axe id; a best-practice rule has no criterion and no level. */
function importedRule(id, criteria, level, impact, help, helpUrl) {
  if (criteria.length > 0 && level !== A11yLevel.None) {
    return new A11yRule(id, criteria, level, impact, help, helpUrl);
  }
  return Object.freeze({
    id,
    criteria: [...criteria],
    level,
    impact,
    help,
    helpUrl,
    toString() {
      return `${id} (${criteria.join(", ")}, ${level})`;
    },
  });
}

/** Reads the help URL of an imported rule: its first criterion, else the page axe gave. */
function helpUrl(rule, criteria) {
  if (criteria.length > 0) {
    return `${HELP_URL_PREFIX}#${criteria[0]}`;
  }
  const axeHelpUrl = readString(rule, "helpUrl");
  if (axeHelpUrl !== null && (axeHelpUrl.startsWith("https://") || axeHelpUrl.startsWith("http://"))) {
    return axeHelpUrl;
  }
  return `${HELP_URL_PREFIX}#best-practice`;
}

/** Reads one violations or incomplete array and turns its nodes into findings. */
function readRules(rules, status, ctx) {
  for (const rule of rules) {
    const read = readRule(rule, ctx.sourceName, ctx.index);
    const ruleId = `axe/${read.id}`;
    if (!ctx.rulesById.has(ruleId)) {
      const registered = importedRule(ruleId, read.criteria, read.level, read.impact, read.help, helpUrl(rule, read.criteria));
      ctx.rulesById.set(ruleId, registered);
      ctx.importedRules.push(registered);
    }
    for (const node of Array.isArray(rule.nodes) ? rule.nodes : []) {
      ctx.findings.push(readNode(node, ruleId, status, ctx, read));
    }
  }
}

/** Reads one axe rule into the fields the import needs. */
function readRule(rule, sourceName, index) {
  if (rule === null || typeof rule !== "object" || Array.isArray(rule)) {
    throw new AxeImportError(`${sourceName}: result ${index} holds a rule that is not a JSON object.`);
  }
  const id = readString(rule, "id");
  if (id === null || id.trim() === "") {
    throw new AxeImportError(`${sourceName}: result ${index} has a rule with no 'id' string.`);
  }
  const tags = readTags(rule);
  const criteria = readCriteria(tags);
  const level = readLevel(tags);
  const impactInfo = ruleImpact(rule, id);
  const help = ruleHelp(rule, id);
  return { id, criteria, level, impact: impactInfo.impact, noImpact: impactInfo.noImpact, help };
}

/** The impact of one imported axe rule: its own, else the known default, else Minor. */
function ruleImpact(rule, id) {
  const impact = parseImpact(rule.impact);
  if (impact !== A11yImpact.None) {
    return { impact, noImpact: false };
  }
  const known = RULE_TEXTS.get(id);
  if (known !== undefined) {
    return { impact: known[1], noImpact: false };
  }
  return { impact: A11yImpact.Minor, noImpact: true };
}

/** The help text of one imported axe rule: our text, else axe's, else a default. */
function ruleHelp(rule, id) {
  const known = RULE_TEXTS.get(id);
  if (known !== undefined) {
    return known[0];
  }
  if (typeof rule.help === "string" && rule.help.trim() !== "") {
    return `${rule.help} (from axe-core)`;
  }
  return `The axe rule '${id}' reported a problem on this element.`;
}

/** Reads one axe node into a finding; throws when the node has no html or target. */
function readNode(node, ruleId, status, ctx, read) {
  if (node === null || typeof node !== "object" || Array.isArray(node)) {
    throw new AxeImportError(`${ctx.sourceName}: result ${ctx.index} holds a node that is not a JSON object.`);
  }
  if (typeof node.html !== "string" || node.html.trim() === "") {
    throw new AxeImportError(`${ctx.sourceName}: the axe node of '${ruleId.slice(4)}' in result ${ctx.index} has no 'html' string.`);
  }
  const path = readTarget(node);
  if (path === "") {
    throw new AxeImportError(`${ctx.sourceName}: the axe node of '${ruleId.slice(4)}' in result ${ctx.index} has no 'target' selector.`);
  }
  const summary = firstLine(node.failureSummary);
  const message = (summary === "" ? read.help : summary) + (read.noImpact ? " (axe gave no impact)" : "");
  return new A11yFinding(ruleId, status, read.impact, ctx.url, path, node.html, message, 1, 1, A11ySource.Axe);
}

/** Reads one result object of the file. */
function readResult(result, index, sourceName) {
  if (result === null || typeof result !== "object" || Array.isArray(result)) {
    throw new AxeImportError(`${sourceName}: result ${index} is not a JSON object.`);
  }
  const url = readResultUrl(result, index, sourceName);
  readResultArrays(result, index, sourceName);
  const ctx = { url, index, sourceName, findings: [], importedRules: [], rulesById: new Map() };
  readRules(result.violations, A11yStatus.Failed, ctx);
  readRules(result.incomplete, A11yStatus.NeedsReview, ctx);
  return { url, findings: ctx.findings, importedRules: ctx.importedRules };
}

/** Reads and validates the page URL of one axe result. */
function readResultUrl(result, index, sourceName) {
  const url = readString(result, "url");
  if (url === null || url.trim() === "") {
    throw new AxeImportError(`${sourceName}: result ${index} has no 'url' string.`);
  }
  let parsed;
  try {
    parsed = new URL(url);
  } catch (error) {
    logWarning("axe.parseAxeResults", `The URL '${url}' in ${sourceName} result ${index} is not an absolute URL, so the import stops.`, error);
    throw new AxeImportError(`${sourceName}: result ${index} has the URL '${url}', which is not an absolute URL.`);
  }
  if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
    throw new AxeImportError(`${sourceName}: result ${index} has the URL '${url}', which is not an http or https URL.`);
  }
  return url;
}

/** Checks the violations and incomplete arrays of one result exist. */
function readResultArrays(result, index, sourceName) {
  for (const name of ["violations", "incomplete"]) {
    if (!Array.isArray(result[name])) {
      throw new AxeImportError(`${sourceName}: result ${index} has no '${name}' array.`);
    }
  }
}

/**
 * Reads one axe-core result object or an array of them, one per page.
 * @param {string} json The results text axe wrote.
 * @param {string} sourceName The file name, for the messages.
 * @returns {{url: string, findings: A11yFinding[], importedRules: object[]}[]} One page result per page, in file order.
 * @throws {AxeImportError} The text is not JSON, or not a result object or array of them with the fields the import needs.
 */
export function parseAxeResults(json, sourceName) {
  if (typeof json !== "string" || json.trim() === "") {
    throw new TypeError("An axe import needs the results text.");
  }
  if (typeof sourceName !== "string" || sourceName.trim() === "") {
    throw new TypeError("An axe import needs the name of the file, for its messages.");
  }

  let root;
  try {
    root = JSON.parse(json);
  } catch (error) {
    logWarning("axe.parseAxeResults", `The axe results in ${sourceName} are not valid JSON, so the import stops.`, error);
    let where = "";
    const position = /at position (\d+)/.exec(error.message);
    if (position !== null) {
      const offset = Number(position[1]);
      const before = json.slice(0, offset);
      where = ` at line ${before.split("\n").length}, byte ${offset - before.lastIndexOf("\n")}`;
    }
    throw new AxeImportError(`${sourceName}: the axe results are not valid JSON${where}: ${error.message}`);
  }

  if (root === null || typeof root !== "object") {
    throw new AxeImportError(`${sourceName}: the axe results must be one result object or an array of result objects.`);
  }
  if (Array.isArray(root)) {
    return root.map((result, index) => readResult(result, index, sourceName));
  }
  return [readResult(root, 0, sourceName)];
}

/** Removes the fragment and a trailing slash from a page URL, so two spellings match. */
function pageKey(url) {
  let value = url.trim();
  const fragment = value.indexOf("#");
  if (fragment >= 0) {
    value = value.slice(0, fragment);
  }
  return value.endsWith("/") ? value.slice(0, -1) : value;
}

/** Decodes the entities escapeHtml writes, so a native snippet and an axe snippet compare as text. */
function decodeHtml(value) {
  return value
    .replaceAll("&#39;", "'")
    .replaceAll("&quot;", "\"")
    .replaceAll("&gt;", ">")
    .replaceAll("&lt;", "<")
    .replaceAll("&amp;", "&");
}

/** The start tag of a snippet, decoded and with its whitespace collapsed. */
function startTag(snippet) {
  const decoded = decodeHtml(snippet);
  const end = decoded.indexOf(">");
  const tag = end < 0 ? decoded : decoded.slice(0, end + 1);
  return tag.replace(/\s+/g, " ").trim();
}

/** Copies a finding with another source. */
function withSource(finding, source) {
  return A11yFinding.fromOptions({
    ruleId: finding.ruleId,
    status: finding.status,
    impact: finding.impact,
    pageUrl: finding.pageUrl,
    path: finding.path,
    snippet: decodeHtml(finding.snippet),
    message: finding.message,
    line: finding.line,
    column: finding.column,
    source,
  });
}

/** Finds the native finding an axe finding duplicates: same criteria and same element start tag. */
function findMatch(findings, axeFinding, axeCriteria, nativeCriteria) {
  const imported = axeCriteria.get(axeFinding.ruleId);
  if (imported === undefined) {
    throw new Error(`The axe rule '${axeFinding.ruleId}' has no mapped criteria. Parsing the file registers every imported rule, so this is a bug.`);
  }
  for (let index = 0; index < findings.length; index++) {
    const native = findings[index];
    if (native.source !== A11ySource.Native && native.source !== A11ySource.Both) {
      continue;
    }
    const tested = nativeCriteria.get(native.ruleId);
    if (tested === undefined) {
      continue;
    }
    if (!tested.some((criterion) => imported.includes(criterion))) {
      continue;
    }
    if (startTag(native.snippet) === startTag(axeFinding.snippet)) {
      return index;
    }
  }
  return -1;
}

/**
 * Merges imported axe findings into a site result. A page is matched by URL after the fragment and a trailing slash are
 * removed; an import for a page the audit did not read is added as a new page. An axe finding and a native finding are
 * one finding when their criteria intersect and their element start tags are equal, so the report lists a problem once
 * with source Both. Native and both findings keep document order, then the axe-only findings follow in file order.
 * @param {object} site The audited site.
 * @param {{url: string, findings: A11yFinding[], importedRules: object[]}[]} imports The parsed axe results, in file order.
 * @returns {object} A new site result with the merged pages and the imported rules.
 */
export function mergeAxeResults(site, imports) {
  validateMergeInputs(site, imports);
  const nativeCriteria = nativeCriteriaMap();
  const importedRules = Array.isArray(site.importedRules) ? [...site.importedRules] : [];
  const importedIds = new Set(importedRules.map((rule) => rule.id));
  const pages = site.pages.map((page) => ({ ...page, findings: [...page.findings] }));
  for (const axePage of imports) {
    mergeAxePage(axePage, pages, nativeCriteria, importedRules, importedIds);
  }
  const siteFindings = Array.isArray(site.siteFindings) ? site.siteFindings : [];
  const all = [...pages.flatMap((page) => page.findings), ...siteFindings];
  return {
    ...site,
    pages,
    pagesAudited: pages.length,
    pagesFailed: pages.filter((page) => page.failure !== null && page.failure !== undefined).length,
    needsReviewCount: all.filter((finding) => finding.status === A11yStatus.NeedsReview).length,
    failedByImpact: failedByImpact(all),
    importedRules,
  };
}

function validateMergeInputs(site, imports) {
  if (site === null || typeof site !== "object" || !Array.isArray(site.pages)) {
    throw new TypeError("A merge needs a site result.");
  }
  if (!Array.isArray(imports)) {
    throw new TypeError("A merge needs a list of axe page results.");
  }
}

function nativeCriteriaMap() {
  const nativeCriteria = new Map();
  for (const rule of ruleRegistry.allRules()) {
    nativeCriteria.set(rule.id, rule.criteria);
  }
  return nativeCriteria;
}

function importRule(rule, importedRules, importedIds) {
  if (!importedIds.has(rule.id)) {
    importedIds.add(rule.id);
    importedRules.push(rule);
  }
}

function newAxePage(axePage) {
  return {
    url: axePage.url,
    finalUrl: axePage.url,
    statusCode: null,
    contentType: null,
    bytesRead: 0,
    truncated: false,
    failure: null,
    findings: [...axePage.findings],
  };
}

function mergeAxePage(axePage, pages, nativeCriteria, importedRules, importedIds) {
  const axeCriteria = new Map(axePage.importedRules.map((rule) => [rule.id, rule.criteria]));
  for (const rule of axePage.importedRules) {
    importRule(rule, importedRules, importedIds);
  }
  const key = pageKey(axePage.url);
  const pageIndex = pages.findIndex((page) => pageKey(page.url) === key);
  if (pageIndex < 0) {
    pages.push(newAxePage(axePage));
    return;
  }
  const findings = pages[pageIndex].findings;
  for (const axeFinding of axePage.findings) {
    const match = findMatch(findings, axeFinding, axeCriteria, nativeCriteria);
    if (match < 0) {
      findings.push(axeFinding);
    } else if (findings[match].source !== A11ySource.Both) {
      findings[match] = withSource(findings[match], A11ySource.Both);
    }
  }
}
