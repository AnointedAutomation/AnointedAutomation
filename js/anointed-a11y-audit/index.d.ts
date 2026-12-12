// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export const A11yLevel: {
  readonly None: 0;
  readonly A: 1;
  readonly AA: 2;
};

export const A11yImpact: {
  readonly None: 0;
  readonly Minor: 1;
  readonly Moderate: 2;
  readonly Serious: 3;
  readonly Critical: 4;
};

export const A11yStatus: {
  readonly None: 0;
  readonly Failed: 1;
  readonly NeedsReview: 2;
};

export const A11ySource: {
  readonly None: 0;
  readonly Native: 1;
  readonly Axe: 2;
  readonly Both: 3;
};

export type A11yLevelValue = 0 | 1 | 2;
export type A11yImpactValue = 0 | 1 | 2 | 3 | 4;
export type A11yStatusValue = 0 | 1 | 2;
export type A11ySourceValue = 0 | 1 | 2 | 3;

export const MAX_SNIPPET: number;

/** Escapes HTML the way the .NET WebUtility.HtmlEncode does. */
export function escapeHtml(value: string): string;

export class A11yRule {
  constructor(
    id: string,
    criteria: readonly string[],
    level: A11yLevelValue,
    impact: A11yImpactValue,
    help: string,
    helpUrl: string,
  );
  readonly id: string;
  readonly criteria: string[];
  readonly level: A11yLevelValue;
  readonly impact: A11yImpactValue;
  readonly help: string;
  readonly helpUrl: string;
  toString(): string;
}

export class A11yFinding {
  constructor(
    ruleId: string,
    status: A11yStatusValue,
    impact: A11yImpactValue,
    pageUrl: string,
    path: string,
    snippet: string,
    message: string,
    line: number,
    column: number,
    source: A11ySourceValue,
  );
  readonly ruleId: string;
  readonly status: A11yStatusValue;
  readonly impact: A11yImpactValue;
  readonly pageUrl: string;
  readonly path: string;
  /** The element's HTML, escaped, then cut to 200 characters. */
  readonly snippet: string;
  readonly message: string;
  readonly line: number;
  readonly column: number;
  readonly source: A11ySourceValue;
  toString(): string;
}

export interface A11yAttribute {
  name: string;
  value: string;
}

export class HtmlElement {
  readonly tagName: string;
  readonly parent: HtmlElement | null;
  readonly children: HtmlElement[];
  /** Names are lower case, except inside svg and math where the source case is kept. */
  readonly attributes: A11yAttribute[];
  readonly ownText: string;
  readonly line: number;
  readonly column: number;
  readonly sourceIndex: number;
  readonly startTagSource: string;
  /** The selector path, for example "html > body > img:nth-of-type(1)". */
  readonly path: string;
  getAttribute(name: string): string | null;
  hasAttribute(name: string): boolean;
  textContent(): string;
}

export class HtmlDocument {
  readonly root: HtmlElement;
  readonly allElements: HtmlElement[];
  getElementById(id: string): HtmlElement | null;
}

/**
 * Parses HTML into a tree. Any string parses, because the parser tolerates invalid markup; a non-string throws a
 * TypeError.
 */
export function parseHtml(html: string): HtmlDocument;

/** One page rule: its metadata and the check over one parsed page. */
export interface A11yPageRule {
  readonly rule: A11yRule;
  evaluate(document: HtmlDocument, context: PageContextShape): A11yFinding[];
}

/** One site rule: its metadata and the check over every page. */
export interface A11ySiteRule {
  readonly rule: A11yRule;
  evaluate(pages: { context: PageContextShape; document: HtmlDocument }[]): A11yFinding[];
}

/** What a rule knows about the page besides its HTML. */
export interface PageContextShape {
  pageUrl: string;
  truncated: boolean;
}

export const pageRules: readonly A11yPageRule[];
export const siteRules: readonly A11ySiteRule[];

export const ruleRegistry: {
  readonly pageRules: readonly A11yPageRule[];
  readonly siteRules: readonly A11ySiteRule[];
  find(id: string): A11yRule;
  allRules(): A11yRule[];
};

/** Counts of failed findings per impact. */
export interface ImpactCounts {
  critical: number;
  serious: number;
  moderate: number;
  minor: number;
}

/** One audited page. */
export interface PageResult {
  url: string;
  finalUrl: string | null;
  statusCode: number | null;
  contentType: string | null;
  bytesRead: number;
  truncated: boolean;
  failure: string | null;
  findings: A11yFinding[];
}

/** One audited site, in the shape the report writes. */
export interface SiteResult {
  siteUrl: string;
  pagesAudited: number;
  pagesFailed: number;
  pagesSkippedByCap: number;
  pagesSkippedByRobots: number;
  needsReviewCount: number;
  failedByImpact: ImpactCounts;
  /** Up to ten rules with the most failed findings, most places first, then rule id. */
  topRules: { ruleId: string; count: number }[];
  /** Up to ten pages with the most failed findings, most problems first, then URL. */
  worstPages: { url: string; count: number }[];
  pages: PageResult[];
  siteFindings: A11yFinding[];
}

/** One baseline of accepted problems. */
export interface Baseline {
  readonly count: number;
  readonly keys: Set<string>;
  contains(finding: A11yFinding): boolean;
  toJson?: () => string;
}

/** What the CI gate decided. */
export interface GateResult {
  failed: number;
  newFailed: number;
  acceptedByBaseline: number;
  needsReview: number;
  failUnder: number;
  passed: boolean;
}

/** One answer of the guarded fetcher. */
export interface FetchResult {
  url: string;
  finalUrl: string | null;
  statusCode: number | null;
  contentType: string | null;
  body: string;
  bytesRead: number;
  truncated: boolean;
  failure: string | null;
}

export function compareFindings(left: A11yFinding, right: A11yFinding): number;
export function evaluatePage(html: string, context: PageContextShape): A11yFinding[];
export function evaluateSite(pages: { context: PageContextShape; html: string }[]): A11yFinding[];
export function auditPages(siteUrl: string, pages: { url: string; html: string; truncated?: boolean }[]): SiteResult;
export function failedByImpact(findings: A11yFinding[]): ImpactCounts;
export function allFindings(site: SiteResult): A11yFinding[];

export function importAxe(json: string, pageUrl: string): A11yFinding[];
export function mergeFindings(native: A11yFinding[], imported: A11yFinding[]): A11yFinding[];

/** The level of a log line: Warning or Error, never lower. */
export type A11yLogLevel = "warning" | "error";

/** The sink of the kit's log lines, called before a caught failure is returned, rethrown or handled. */
export type A11yLogger = (level: A11yLogLevel, id: string, message: string, cause?: unknown) => void;

export const LOG_PREFIX: string;
/** Routes the log lines of the kit to another sink. */
export function setLogger(logger: A11yLogger): void;
/** Puts the default console logger back. */
export function resetLogger(): void;
export function logWarning(id: string, message: string, cause?: unknown): void;
export function logError(id: string, message: string, cause?: unknown): void;

export function toText(site: SiteResult): string;
export function toMarkdown(site: SiteResult): string;
export function toHtml(site: SiteResult): string;
export function toJson(site: SiteResult): string;
export function jsonReport(site: SiteResult): object;

export const BASELINE_VERSION: number;
export function parseBaseline(json: string): Baseline;
export function baselineFromFindings(findings: A11yFinding[], siteUrl: string): Baseline;
export function baselineFromSite(site: SiteResult): Baseline;
export function evaluateGate(site: SiteResult, failUnder: number, baseline: Baseline | null): GateResult;

export const DEFAULT_MAX_PAGES: number;
export const MAX_PAGE_CEILING: number;
export const DEFAULT_MAX_BYTES: number;
export const DEFAULT_TIMEOUT_MS: number;

/** The transport a test can replace, so a crawl runs offline. */
export type ReadFunction = (
  url: string,
  limits: { maxBytes: number; timeoutMs: number; userAgent: string; maxRedirects: number },
) => Promise<{ statusCode: number; contentType: string | null; body: Buffer; location: string | null }>;

export function isBlockedAddress(host: string): boolean;
export function isHtmlPage(page: FetchResult): boolean;
export function normalizeUrl(url: string): string;
export function resolveLink(baseUrl: string, href: string): string | null;
export function createGuardedFetch(options?: {
  read?: ReadFunction;
  maxBytes?: number;
  timeoutMs?: number;
  userAgent?: string;
  maxRedirects?: number;
  allowPrivateHosts?: boolean;
  /** Resolves a host before the read; a private address it returns refuses the page. */
  resolveHost?: (url: string) => Promise<string[]>;
}): (url: string) => Promise<FetchResult>;

/**
 * How far a crawl reads. A pageUrls value that is not a list of URLs throws a TypeError, and so does an importedFindings
 * value that is not a list of findings; a crawl never reads a malformed option as an empty one.
 */
export interface CrawlOptions {
  maxPages?: number;
  respectRobots?: boolean;
  useSitemap?: boolean;
  pageUrls?: string[];
  fetcher?: (url: string) => Promise<FetchResult>;
  importedFindings?: A11yFinding[];
}

export function crawlSite(
  startUrl: string,
  options?: CrawlOptions,
): Promise<{ pages: FetchResult[]; pagesSkippedByCap: number; pagesSkippedByRobots: number }>;

export function auditSite(startUrl: string, options?: CrawlOptions | PlannedCrawlOptions): Promise<SiteResult>;

/** The crawler finding ids of #851, which are not WCAG rules. */
export const CRAWLER_FINDING_IDS: {
  readonly ForeignHost: "foreign-host";
  readonly PageNotHtml: "page.not-html";
  readonly PageFailed: "page.failed";
  readonly PageTruncated: "page.truncated";
  readonly RobotsDisallowed: "robots.disallowed";
  readonly RobotsUnavailable: "robots.unavailable";
};

export const DEFAULT_SITE_PAGES: number;
export const MAX_SITE_PAGES: number;
export const MAX_CONCURRENCY: number;
export const MAX_DELAY_MS: number;

/**
 * A crawl that reads only the pages the site owner asked for: a sitemap or an explicit list, in order, with the page
 * cap, robots.txt, the same-host rule and the concurrency limit the .NET A11yCrawlOptions uses. A value outside its
 * range throws a RangeError; it is never clamped.
 */
export interface PlannedCrawlOptions {
  /** Where the URLs come from. Required for a planned crawl. */
  sourceKind?: "sitemap" | "list";
  /** The absolute http or https sitemap URL, on the site host. Required when sourceKind is "sitemap". */
  sitemapUrl?: string;
  /** The pages to read, in order. Required when sourceKind is "list". */
  urls?: string[];
  /** How many pages to read at most, 1 to 500. Default 25. */
  maxPages?: number;
  /** How many requests are in flight at once, 1 to 16. Default 4. */
  concurrency?: number;
  /** True to obey robots.txt. Default true. */
  respectRobots?: boolean;
  /** Milliseconds between two requests, 0 to 60000. A value above 0 reads one page at a time. Default 0. */
  delayBetweenRequestsMs?: number;
  /** The byte cap of one page body. Default 2000000. */
  maxPageBytes?: number;
  /** How many redirects one page may take, 0 to 10. Default 5. */
  maxRedirects?: number;
  /** How long one read may take, 1 to 120. Default 20. */
  timeoutSeconds?: number;
  /** True to let the crawl read a private address. Default false. */
  allowPrivateHosts?: boolean;
  /** The agent the crawl names itself with, and the robots.txt product token. */
  userAgent?: string;
  /** A ready guarded fetcher, or null to build one from the other options. */
  fetcher?: (url: string) => Promise<FetchResult>;
  /** The transport a test can replace, so the crawl runs offline. */
  fetchImpl?: ReadFunction;
  /** Resolves a host before the read; a private address it returns refuses the page. */
  resolveHost?: (url: string) => Promise<string[]>;
  importedFindings?: A11yFinding[];
}

export function crawlPlanned(
  startUrl: string,
  options?: PlannedCrawlOptions,
): Promise<{ pages: FetchResult[]; pagesSkippedByCap: number; pagesSkippedByRobots: number; siteFindings: A11yFinding[] }>;

/** Builds a crawler finding, which is not a WCAG rule and carries no selector of a page element. */
export function crawlerFinding(
  ruleId: string,
  status: A11yStatusValue,
  impact: A11yImpactValue,
  url: string,
  message: string,
): A11yFinding;

/** The part of robots.txt the crawl obeys, per RFC 9309. */
export interface RobotsRules {
  readonly disallowAll: boolean;
  isAllowed(pathAndQuery: string): boolean;
}

export const DEFAULT_AGENT_TOKEN: string;
export function allowAllRobots(): RobotsRules;
export function disallowAllRobots(): RobotsRules;
export function parseRobots(text: string, agentToken?: string): RobotsRules;
