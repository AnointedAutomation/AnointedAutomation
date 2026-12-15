// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { isJsonLdBlock } from "./jsonld-check.js";
import { logWarning } from "./log.js";
import { CrawlerBots } from "./robots.js";
import { SeoFinding, SeoSeverity } from "./severity.js";

const JSON_LD_PATTERN = /<script[^>]*type\s*=\s*["']application\/ld\+json["'][^>]*>([\s\S]*?)<\/script>/gi;

const AGENT_FILE_SOFT_404 = Object.freeze({
  robots: { file: "robots.txt", code: "audit.robots.soft-404", severity: SeoSeverity.Warning },
  sitemap: { file: "sitemap.xml", code: "audit.sitemap.soft-404", severity: SeoSeverity.Warning },
  llms: { file: "llms.txt", code: "audit.llms.soft-404", severity: SeoSeverity.Info },
  llmsJson: { file: "llms.json", code: "audit.llms-json.soft-404", severity: SeoSeverity.Info },
});

/**
 * True when an answer is really the site's HTML page rather than the requested agent file: the content type
 * announces HTML, or the body opens with an HTML doctype or an <html> tag. A real robots.txt, sitemap or llms file
 * does neither, so a catch-all route cannot pass for one.
 *
 * @param {string|null|undefined} contentType The response content type, when there was one.
 * @param {string} body The response body.
 * @returns {boolean}
 */
export function isHtmlResponse(contentType, body) {
  if (typeof contentType === "string" && /(?:text\/html|application\/xhtml\+xml)/i.test(contentType)) {
    return true;
  }
  const start = String(body ?? "")
    .replace(/^\uFEFF/, "")
    .trimStart();
  return /^<!doctype html/i.test(start) || /^<html(?:[\s>]|$)/i.test(start);
}

/**
 * Reports an agent file that answered with the site's HTML page instead of the file.
 *
 * @param {import("./severity.js").SeoReport} report
 * @param {"robots"|"sitemap"|"llms"|"llmsJson"} kind
 * @param {string} path The requested path, for example "/robots.txt".
 */
export function addSoftNotFound(report, kind, path) {
  const meta = AGENT_FILE_SOFT_404[kind];
  if (!meta) {
    throw new TypeError(`Unknown agent file kind: ${kind}.`);
  }
  report.add(
    new SeoFinding(
      meta.code,
      meta.severity,
      `The server answered with an HTML page instead of ${meta.file}, so the file is missing behind a catch-all route.`,
      path,
    ),
  );
}

/**
 * Checks the robots.txt findings both audits report. Any catalogued AI crawler counts as a named policy, not only
 * GPTBot; a search engine alone does not.
 *
 * @param {string} text robots.txt body.
 * @param {string} path Report path.
 * @param {import("./severity.js").SeoReport} report
 */
export function checkRobots(text, path, report) {
  if (!/Sitemap:/i.test(text)) {
    report.add(
      new SeoFinding(
        "robots.sitemap.missing",
        SeoSeverity.Info,
        "robots.txt names no Sitemap, so the sitemap is only found by convention.",
        path,
      ),
    );
  }
  const hasAiPolicy =
    /Content-Signal/i.test(text) || CrawlerBots.Ai.some((bot) => text.toLowerCase().includes(bot.name.toLowerCase()));
  if (!hasAiPolicy) {
    report.add(
      new SeoFinding(
        "robots.ai-policy.missing",
        SeoSeverity.Info,
        "robots.txt states no AI crawler policy (named bots or Content Signals).",
        path,
      ),
    );
  }
}

/** Checks that a sitemap has a urlset or sitemapindex root and closes it. */
export function checkSitemap(text, path, report) {
  const root = /<\s*(urlset|sitemapindex)(?:\s|>)/i.exec(text);
  if (!root) {
    report.add(
      new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", path),
    );
    return;
  }
  if (!new RegExp(`<\\/\\s*${root[1]}\\s*>`, "i").test(text)) {
    report.add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not valid XML.", path));
  }
}

/** Checks the llms.txt title rule. */
export function checkLlms(text, path, report) {
  if (!text.trimStart().startsWith("# ")) {
    report.add(new SeoFinding("llms.title.missing", SeoSeverity.Warning, "llms.txt does not start with an H1 title.", path));
  }
}

/** Checks that llms.json is a JSON object, not merely a document that starts with a brace. */
export function checkLlmsJson(text, path, report) {
  try {
    const parsed = JSON.parse(text);
    if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
      report.add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not a JSON object.", path));
    }
  } catch (error) {
    logWarning("agent-files.checkLlmsJson", `llms.json at ${path} is not valid JSON, so the audit reports it as invalid.`, error);
    report.add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not valid JSON.", path));
  }
}

/** Parses every JSON-LD block in a document and checks its shape. */
export function checkJsonLd(html, page, report) {
  const blocks = [...html.matchAll(JSON_LD_PATTERN)];
  if (blocks.length === 0) {
    report.add(new SeoFinding("jsonld.missing", SeoSeverity.Info, "The page carries no JSON-LD structured data.", page));
    return;
  }
  for (const block of blocks) {
    try {
      if (!isJsonLdBlock(JSON.parse(block[1].trim()))) {
        report.add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Warning, "A JSON-LD block has no @context or @type.", page));
      }
    } catch (error) {
      logWarning("agent-files.checkJsonLd", `A JSON-LD block on ${page} is not valid JSON, so the audit reports it as invalid.`, error);
      report.add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Error, "A JSON-LD block is not valid JSON.", page));
    }
  }
}
