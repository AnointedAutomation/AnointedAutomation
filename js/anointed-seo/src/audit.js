// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoSeverity, SeoFinding, SeoReport } from "./severity.js";
import { checkMeta } from "./meta.js";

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

const JSON_LD_PATTERN = /<script[^>]*type\s*=\s*["']application\/ld\+json["'][^>]*>([\s\S]*?)<\/script>/gi;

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
    };
  } catch {
    return { statusCode: 0, body: "", contentType: null, vary: null };
  }
}

function checkJsonLd(html, url, report) {
  const matches = [...html.matchAll(JSON_LD_PATTERN)];
  if (matches.length === 0) {
    report.add(new SeoFinding("jsonld.missing", SeoSeverity.Info, "The page carries no JSON-LD structured data.", url));
    return;
  }
  for (const match of matches) {
    const json = match[1].trim();
    try {
      const root = JSON.parse(json);
      const hasContext = root && typeof root === "object" && ("@context" in root || "@graph" in root);
      const hasType = root && typeof root === "object" && ("@type" in root || "@graph" in root);
      if (!hasContext || !hasType) {
        report.add(
          new SeoFinding("jsonld.block.invalid", SeoSeverity.Warning, "A JSON-LD block has no @context or @type.", url),
        );
      }
    } catch {
      report.add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Error, "A JSON-LD block is not valid JSON.", url));
    }
  }
}

async function checkText(fetchImpl, origin, path, resources, maxBytes = 4000000) {
  const answer = await get(fetchImpl, combine(origin, path), null);
  resources.push(new AuditResource(path, answer.statusCode, answer.contentType));
  return answer.statusCode === 200 ? answer.body.slice(0, maxBytes) : null;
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
    checkJsonLd(page.body, url, report);
  }

  const origin = originOf(url);

  const robots = await checkText(fetchImpl, origin, paths.robots, resources);
  if (robots !== null) {
    if (!/sitemap:/i.test(robots)) {
      report.add(
        new SeoFinding(
          "robots.sitemap.missing",
          SeoSeverity.Info,
          "robots.txt names no Sitemap, so the sitemap is only found by convention.",
          paths.robots,
        ),
      );
    }
    if (!/gptbot|content-signal/i.test(robots)) {
      report.add(
        new SeoFinding(
          "robots.ai-policy.missing",
          SeoSeverity.Info,
          "robots.txt states no AI crawler policy (named bots or Content Signals).",
          paths.robots,
        ),
      );
    }
  } else {
    report.add(
      new SeoFinding(
        "audit.robots.missing",
        SeoSeverity.Warning,
        "robots.txt is missing, so crawlers get no policy.",
        paths.robots,
      ),
    );
  }

  const sitemap = await checkText(fetchImpl, origin, paths.sitemap, resources);
  if (sitemap === null) {
    report.add(
      new SeoFinding("audit.sitemap.missing", SeoSeverity.Warning, "No XML sitemap at the conventional path.", paths.sitemap),
    );
  } else if (!/<urlset|<sitemapindex/i.test(sitemap)) {
    report.add(
      new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", paths.sitemap),
    );
  }

  const llms = await checkText(fetchImpl, origin, paths.llms, resources);
  if (llms === null) {
    report.add(new SeoFinding("audit.llms.missing", SeoSeverity.Info, "No llms.txt, so agents get no curated index.", paths.llms));
  } else if (!llms.trimStart().startsWith("# ")) {
    report.add(new SeoFinding("llms.title.missing", SeoSeverity.Warning, "llms.txt does not start with an H1 title.", paths.llms));
  }

  const llmsJson = await checkText(fetchImpl, origin, paths.llmsJson, resources);
  if (llmsJson === null) {
    report.add(new SeoFinding("audit.llms-json.missing", SeoSeverity.Info, "No llms.json beside llms.txt.", paths.llmsJson));
  } else if (!llmsJson.trimStart().startsWith("{")) {
    report.add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not a JSON object.", paths.llmsJson));
  }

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
