// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import {
  addSoftNotFound,
  checkJsonLd,
  checkLlms,
  checkLlmsJson,
  checkRobots,
  checkSitemap,
  isHtmlResponse,
} from "./agent-files.js";
import { SeoSeverity, SeoFinding, SeoReport } from "./severity.js";
import { checkMeta, checkXRibots } from "./meta.js";

/** One resource the audit fetched, and what came back. */
export class AuditResource {
  constructor(path, statusCode, contentType) {
    this.path = path;
    this.statusCode = statusCode;
    this.contentType = contentType;
  }

  get found() {
    return this.statusCode === 200;
  }
}

/** Conventional paths the audit asks for. */
export const AUDIT_DEFAULT_PATHS = Object.freeze({
  robots: "/robots.txt",
  sitemap: "/sitemap.xml",
  llms: "/llms.txt",
  llmsJson: "/llms.json",
  feeds: Object.freeze(["/openai.json", "/feed.json", "/products.jsonl"]),
});

/** The audit's answer: the scored report, the resources it read, and readable or JSON output. */
export class SeoAuditResult {
  constructor(url, report, resources) {
    this.url = url;
    this.report = report;
    this.resources = resources;
  }

  toText() {
    const lines = [
      `SEO audit ${this.url}: ${this.report.score}/100 (${this.report.passed ? "passed" : "failed"})`,
      ...this.report.findings.map((finding) => finding.toString()),
      "Resources:",
      ...this.resources.map(
        (resource) =>
          `  ${resource.path} -> ${resource.statusCode}${resource.contentType ? ` (${resource.contentType})` : ""}`,
      ),
    ];
    return `${lines.join("\n")}\n`;
  }

  toJson() {
    return JSON.stringify(
      {
        url: this.url,
        passed: this.report.passed,
        score: this.report.score,
        errors: this.report.errorCount,
        warnings: this.report.warningCount,
        info: this.report.infoCount,
        findings: this.report.findings.map((finding) => ({
          code: finding.code,
          severity: finding.severity,
          message: finding.message,
          ...(finding.page ? { page: finding.page } : {}),
        })),
        resources: this.resources.map((resource) => ({
          path: resource.path,
          status: resource.statusCode,
          contentType: resource.contentType ?? null,
          found: resource.found,
        })),
      },
      null,
      2,
    );
  }
}

function isAbsoluteHttpUrl(value) {
  try {
    const parsed = new URL(value);
    return parsed.protocol === "http:" || parsed.protocol === "https:";
  } catch {
    return false;
  }
}

function originOf(value) {
  const parsed = new URL(value);
  return parsed.origin;
}

function combine(origin, path) {
  return path.startsWith("/") ? `${origin}${path}` : `${origin}/${path}`;
}

async function get(fetchImpl, url, accept) {
  try {
    const response = await fetchImpl(url, {
      headers: accept ? { accept } : {},
      redirect: "follow",
    });
    const body = await response.text();
    return {
      statusCode: response.status,
      body,
      contentType: response.headers.get("content-type"),
      vary: response.headers.get("vary"),
      xRobotsTag: response.headers.get("x-robots-tag"),
    };
  } catch {
    return { statusCode: 0, body: "", contentType: null, vary: null, xRobotsTag: null };
  }
}

async function getAgentFile(fetchImpl, origin, path, resources, maxBytes = 4000000) {
  const answer = await get(fetchImpl, combine(origin, path), null);
  resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
  if (answer.statusCode !== 200) {
    return null;
  }
  return { body: answer.body.slice(0, maxBytes), contentType: answer.contentType };
}

async function checkAgentFile(
  fetchImpl,
  origin,
  path,
  resources,
  report,
  kind,
  missingCode,
  missingSeverity,
  missingMessage,
  check,
) {
  const answer = await getAgentFile(fetchImpl, origin, path, resources);
  if (answer === null) {
    report.add(new SeoFinding(missingCode, missingSeverity, missingMessage, path));
    return;
  }
  if (isHtmlResponse(answer.contentType, answer.body)) {
    addSoftNotFound(report, kind, path);
    return;
  }
  check(answer.body, path, report);
}

/**
 * Fetches a page and the agent facing files beside it, runs every checker that applies and returns one scored report.
 *
 * @param {string} url Absolute http or https URL of the page to audit.
 * @param {{ fetch?: typeof fetch, paths?: Partial<typeof AUDIT_DEFAULT_PATHS>, checkMarkdown?: boolean }} [options]
 * @returns {Promise<SeoAuditResult>}
 */
export async function auditSite(url, options = {}) {
  if (!isAbsoluteHttpUrl(url)) {
    throw new TypeError("auditSite() needs an absolute http or https URL.");
  }
  const fetchImpl = options.fetch ?? globalThis.fetch;
  if (typeof fetchImpl !== "function") {
    throw new TypeError("auditSite() needs a fetch function.");
  }
  const paths = { ...AUDIT_DEFAULT_PATHS, ...(options.paths || {}) };
  const report = new SeoReport();
  const resources = [];

  const page = await get(fetchImpl, url, null);
  resources.push(new AuditResource(url, page.statusCode, page.contentType));
  if (page.statusCode !== 200) {
    report.add(
      new SeoFinding("audit.page.unreachable", SeoSeverity.Error, `The audited page answered ${page.statusCode}.`, url),
    );
  } else {
    report.addRange(checkMeta(page.body, url));
    if (page.xRobotsTag) {
      checkXRibots([page.xRobotsTag], url, report);
    }
    checkJsonLd(page.body, url, report);
  }

  const origin = originOf(url);

  await checkAgentFile(
    fetchImpl, origin, paths.robots, resources, report, "robots",
    "audit.robots.missing", SeoSeverity.Warning, "robots.txt is missing, so crawlers get no policy.", checkRobots,
  );
  await checkAgentFile(
    fetchImpl, origin, paths.sitemap, resources, report, "sitemap",
    "audit.sitemap.missing", SeoSeverity.Warning, "No XML sitemap at the conventional path.", checkSitemap,
  );
  await checkAgentFile(
    fetchImpl, origin, paths.llms, resources, report, "llms",
    "audit.llms.missing", SeoSeverity.Info, "No llms.txt, so agents get no curated index.", checkLlms,
  );
  await checkAgentFile(
    fetchImpl, origin, paths.llmsJson, resources, report, "llmsJson",
    "audit.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", checkLlmsJson,
  );

  let feedFound = false;
  for (const path of paths.feeds) {
    const answer = await get(fetchImpl, combine(origin, path), null);
    resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
    if (answer.statusCode === 200) {
      feedFound = true;
      break;
    }
  }
  if (!feedFound) {
    report.add(new SeoFinding("feed.missing", SeoSeverity.Info, "No agent product feed at the conventional paths.", null));
  }

  if (options.checkMarkdown !== false && page.statusCode === 200) {
    const markdown = await get(fetchImpl, url, "text/markdown");
    const served = (markdown.contentType || "").toLowerCase().includes("text/markdown");
    if (!served) {
      report.add(
        new SeoFinding(
          "markdown.negotiation.missing",
          SeoSeverity.Info,
          "Accept: text/markdown is not served a Markdown representation.",
          url,
        ),
      );
    } else if (!markdown.vary || !/accept/i.test(markdown.vary)) {
      report.add(
        new SeoFinding(
          "markdown.vary.missing",
          SeoSeverity.Warning,
          "The Markdown answer does not set Vary: Accept, so caches can mix the two representations.",
          url,
        ),
      );
    }
  }

  return new SeoAuditResult(url, report, resources);
}
