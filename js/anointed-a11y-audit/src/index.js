// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The whole kit: the rule and finding model, the native rules, the HTML parser, the engine, the axe-core JSON import,
 * the guarded crawler, the plain-language report, the CI gate and its baseline. The names and the numbers match the
 * .NET AnointedAutomation.A11yAudit, so both stacks report one site the same way.
 */

export { A11yFinding, A11yImpact, A11yLevel, A11yRule, A11ySource, A11yStatus, MAX_SNIPPET, escapeHtml } from "./model.js";
export { HtmlDocument, HtmlElement, parseHtml } from "./html.js";
export { pageRules, siteRules } from "./rules.js";
export { ruleRegistry } from "./registry.js";
export { allFindings, auditPages, compareFindings, evaluatePage, evaluateSite, failedByImpact } from "./engine.js";
export { AxeImportError, mergeAxeResults, parseAxeResults } from "./axe-import.js";
export { LOG_PREFIX, logError, logWarning, resetLogger, setLogger } from "./log.js";
export { jsonReport, toHtml, toJson, toMarkdown, toText } from "./report.js";
export { LIMITATION, QUICK_REFERENCE, TOP_RULE_COUNT, impactName, ruleGroups, summary } from "./report-common.js";
export { fingerprint, impactWeight, pageScore, siteScore, SCORE_WEIGHTS } from "./score.js";
export { CLI_EXIT, CLI_USAGE, CliArgumentError, parseCliArgs, runA11yCli } from "./cli.js";
export { toSarif, SARIF_VERSION } from "./sarif.js";
export {
  CLEAN_PAGES_PREFIX,
  DEVELOPER_LABEL,
  HOW_TO_FIX_LABEL,
  NEEDS_REVIEW_ONLY_PAGE,
  REPORT_FOOTER,
  REPORT_TITLE,
  WHERE_LABEL,
  WHO_LABEL,
  buildReport,
  renderReportHtml,
  renderReportMarkdown,
  renderReportText,
  templateSentences,
} from "./plain-report.js";
export {
  CRAWLER_IDS,
  FixEase,
  UNKNOWN_HOW_TO_FIX,
  UNKNOWN_WHY_IT_MATTERS,
  allPlainText,
  hasPlainText,
  plainText,
} from "./plain-text.js";
export { countSyllables, countWords, fleschKincaidGrade } from "./reading-level.js";
export { BASELINE_VERSION, baselineFromFindings, baselineFromSite, evaluateGate, parseBaseline } from "./gate.js";
export {
  DEFAULT_DELAY_MS,
  DEFAULT_MAX_BYTES,
  DEFAULT_MAX_PAGES,
  DEFAULT_TIMEOUT_MS,
  MAX_DELAY_MS,
  MAX_PAGE_CEILING,
  auditSite,
  crawlSite,
  createGuardedFetch,
  isBlockedAddress,
  normalizeUrl,
  resolveLink,
} from "./crawl.js";
