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
export { importAxe, mergeFindings } from "./axe.js";
export { LOG_PREFIX, logError, logWarning, resetLogger, setLogger } from "./log.js";
export { jsonReport, toHtml, toJson, toMarkdown, toText } from "./report.js";
export { BASELINE_VERSION, baselineFromFindings, baselineFromSite, evaluateGate, parseBaseline } from "./gate.js";
export {
  DEFAULT_MAX_BYTES,
  DEFAULT_MAX_PAGES,
  DEFAULT_TIMEOUT_MS,
  MAX_PAGE_CEILING,
  auditSite,
  crawlSite,
  createGuardedFetch,
  isBlockedAddress,
  isHtmlPage,
  normalizeUrl,
  resolveLink,
} from "./crawl.js";
export {
  CRAWLER_FINDING_IDS,
  DEFAULT_SITE_PAGES,
  MAX_CONCURRENCY,
  MAX_DELAY_MS,
  MAX_SITE_PAGES,
  crawlPlanned,
  crawlerFinding,
} from "./crawler.js";
export { DEFAULT_AGENT_TOKEN, allowAllRobots, disallowAllRobots, parseRobots } from "./robots.js";
