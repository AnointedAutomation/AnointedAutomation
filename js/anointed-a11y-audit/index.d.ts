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
  pages: PageResult[];
  siteFindings: A11yFinding[];
  /** The rules an axe-core import registered, one per axe id; empty when no axe results were merged. */
  importedRules?: A11yRule[];
}

/** The findings one page of an axe-core results file holds. */
export interface AxePageResults {
  url: string;
  findings: A11yFinding[];
  importedRules: A11yRule[];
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

/** An axe results file this kit cannot read: bad text, or JSON that is not a result shape the import needs. */
export class AxeImportError extends Error {}

/** Reads one axe-core result object or an array of them, one per page, in file order. */
export function parseAxeResults(json: string, sourceName: string): AxePageResults[];

/**
 * Merges imported axe findings into a site result: a page is matched by URL, and a finding that duplicates a native one
 * becomes one finding with source Both. Native and both findings keep document order, then the axe-only ones follow.
 */
export function mergeAxeResults(site: SiteResult, imports: AxePageResults[]): SiteResult;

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
  limits: { maxBytes: number; timeoutMs: number },
) => Promise<{ statusCode: number; contentType: string | null; body: Buffer; location: string | null }>;

export function isBlockedAddress(host: string): boolean;
export function normalizeUrl(url: string): string;
export function resolveLink(baseUrl: string, href: string): string | null;
export function createGuardedFetch(options?: {
  read?: ReadFunction;
  maxBytes?: number;
  timeoutMs?: number;
}): (url: string) => Promise<FetchResult>;

/**
 * How far a crawl reads. A pageUrls value that is not a list of URLs throws a TypeError, and so does an axeImports
 * value that is not a list of axe page results; a crawl never reads a malformed option as an empty one.
 */
export interface CrawlOptions {
  maxPages?: number;
  respectRobots?: boolean;
  useSitemap?: boolean;
  pageUrls?: string[];
  fetcher?: (url: string) => Promise<FetchResult>;
  axeImports?: AxePageResults[];
}

export function crawlSite(
  startUrl: string,
  options?: CrawlOptions,
): Promise<{ pages: FetchResult[]; pagesSkippedByCap: number; pagesSkippedByRobots: number }>;

export function auditSite(startUrl: string, options?: CrawlOptions): Promise<SiteResult>;
