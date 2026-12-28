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
    elementText?: string | null,
    headingText?: string | null,
  );
  /** Builds a finding from one options object with the same fields as the positional constructor. */
  static fromOptions(options: {
    ruleId: string;
    status: A11yStatusValue;
    impact: A11yImpactValue;
    pageUrl: string;
    path: string;
    snippet: string;
    message: string;
    line: number;
    column: number;
    source: A11ySourceValue;
    elementText?: string | null;
    headingText?: string | null;
  }): A11yFinding;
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
  /** The element's own visible text, or null when it has none. The plain-language report reads it first. */
  readonly elementText: string | null;
  /** The text of the nearest heading before the element, or null when there is none. */
  readonly headingText: string | null;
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
  /** How many pages the run read, which is every page whose fetch did not fail. */
  pagesRead: number;
  /** True when the run read no page at all, so the site was never audited and the gate fails. */
  readNothing: boolean;
  /** True when the run read at least one page and its new failures are at most failUnder. */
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
export type A11yLogLevel = import("@anointedautomation/anointed-seo").SeoLogLevel;

/** The sink of the kit's log lines, called before a caught failure is returned, rethrown or handled. */
export type A11yLogger = import("@anointedautomation/anointed-seo").SeoLogger;

/** The prefix of every log line the kit writes. */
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
export function baselineFromFindings(findings: A11yFinding[]): Baseline;
export function baselineFromSite(site: SiteResult): Baseline;
export function evaluateGate(site: SiteResult, failUnder: number, baseline: Baseline | null): GateResult;

/** The weight one failed finding of each impact subtracts from a page's 100. */
export const SCORE_WEIGHTS: {
  readonly critical: number;
  readonly serious: number;
  readonly moderate: number;
  readonly minor: number;
};

/** The weight of one impact value; an unknown impact weighs as minor. */
export function impactWeight(impact: A11yImpactValue): number;
/** The score of one page: 100 minus the weight of its failed findings, never below 0. */
export function pageScore(page: PageResult): number;
/** The score of a site: the mean of its page scores, rounded; 0 when it read no page. */
export function siteScore(site: SiteResult): number;
/** The SHA-256 of the finding's rule id, page URL, path and snippet, as lower-case hex. */
export function fingerprint(finding: A11yFinding): string;

/** How many rule groups the report lists as the first fixes. */
export const TOP_RULE_COUNT: number;
/** The page a rule without its own help page points at. */
export const QUICK_REFERENCE: string;
/** The note every report format ends with, about what a static check cannot see. */
export const LIMITATION: string;
/** The one-sentence summary the text, the Markdown and the HTML report share. */
export function summary(site: SiteResult): string;
/** Groups the failed findings by rule, most places first, then by rule id. */
export function ruleGroups(site: SiteResult): { ruleId: string; count: number; help: string; helpUrl: string }[];
/** The lower-case impact name the JSON, the text, the Markdown and the HTML use. */
export function impactName(impact: A11yImpactValue): string;

/** The exit codes of the anointed-a11y command. */
export const CLI_EXIT: {
  readonly Passed: 0;
  readonly GateFailed: 1;
  readonly Usage: 2;
};

/** The command's help text. */
export const CLI_USAGE: string;

/** A bad argument: the call cannot run, and the command answers with exit code 2. */
export class CliArgumentError extends Error {}

/** The options of one call. */
export interface CliOptions {
  help: boolean;
  version: boolean;
  listRules: boolean;
  siteUrl: string | null;
  pageUrls: string[];
  format: "text" | "markdown" | "html" | "json" | "sarif";
  outputPath: string | null;
  failUnder: number;
  maxPages: number;
  delayMs: number;
  axePaths: string[];
  baselinePath: string | null;
  writeBaselinePath: string | null;
}

/** Reads the command line; a bad option throws CliArgumentError with the option's name. */
export function parseCliArgs(argv: string[]): CliOptions;

/** Runs the command and returns its exit code: 0 pass, 1 gate failure, 2 bad argument or unreadable input. */
export function runA11yCli(argv: string[], io?: {
  stdout?: { write: (chunk: string) => unknown };
  stderr?: { write: (chunk: string) => unknown };
  fetcher?: (url: string) => Promise<FetchResult>;
}): Promise<number>;

export const DEFAULT_MAX_PAGES: number;
export const MAX_PAGE_CEILING: number;
export const DEFAULT_DELAY_MS: number;
export const MAX_DELAY_MS: number;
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
  /** The transport below the guarded fetch of anointed-seo; a test injects one, and a run uses fetch. */
  fetchImpl?: (url: string, init?: object) => Promise<Response>;
  /** The host resolver of the guarded fetch; a test injects one, and a run uses the system resolver. */
  resolveHost?: (host: string) => Promise<string[]>;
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
  /** Milliseconds to wait before every page read but the first, 0 to 600000. The default is 250. */
  delayMs?: number;
  /** The sleeper a test injects; without it the crawl waits with setTimeout. */
  sleep?: (ms: number) => Promise<void>;
  fetcher?: (url: string) => Promise<FetchResult>;
  axeImports?: AxePageResults[];
}

export function crawlSite(
  startUrl: string,
  options?: CrawlOptions,
): Promise<{ pages: FetchResult[]; pagesSkippedByCap: number; pagesSkippedByRobots: number }>;

export function auditSite(startUrl: string, options?: CrawlOptions): Promise<SiteResult>;

/** How hard a fix is for a content editor. None is the undetermined value and a row never carries it. */
export const FixEase: {
  readonly None: 0;
  readonly Easy: 1;
  readonly Medium: 2;
  readonly Hard: 3;
};

export type FixEaseValue = 0 | 1 | 2 | 3;

/** One plain-language row of a rule: what is wrong, who it hurts, how to fix it and how hard that is. */
export interface PlainTextRow {
  readonly ruleId: string;
  readonly whatIsWrong: string;
  readonly whyItMatters: string;
  readonly howToFix: string;
  readonly ease: FixEaseValue;
}

/** The crawler finding ids, in the order the report lists them. */
export const CRAWLER_IDS: readonly string[];
export const UNKNOWN_WHY_IT_MATTERS: string;
export const UNKNOWN_HOW_TO_FIX: string;

/** Tells whether a rule id has a plain-language row. */
export function hasPlainText(ruleId: string): boolean;
/** Reads the plain-language row of a rule, or the fallback row when the table has none. */
export function plainText(ruleId: string, fallbackWhatIsWrong: string): PlainTextRow;
/** Every row, sorted by rule id. */
export function allPlainText(): PlainTextRow[];

/** The syllables of one word, by the short formula. */
export function countSyllables(word: string): number;
/** The words of a text, where a word is a run of letters or digits. */
export function countWords(text: string): number;
/** The Flesch-Kincaid grade of a text, where 8 means about the eighth school year. */
export function fleschKincaidGrade(text: string): number;

/** One impact and its count, with the word the report shows. */
export interface ImpactCount {
  word: string;
  count: number;
}

/** One of the top five fixes: the rule, what is wrong, how many places and how to fix it. */
export interface TopFix {
  ruleId: string;
  whatIsWrong: string;
  occurrences: number;
  howToFix: string;
}

/** One problem on one page: what is wrong, where, who it affects, the fix and the developer line. */
export interface ReportItem {
  whatIsWrong: string;
  where: string;
  whoItAffects: string;
  howToFix: string;
  developerLine: string;
}

/** One page of the report and the failed findings on it. */
export interface ReportPageSection {
  url: string;
  items: ReportItem[];
}

/** One thing the tool could not check. */
export interface CannotCheckItem {
  text: string;
}

/** The plain-language report as content, before it is rendered. */
export interface PlainReport {
  siteUrl: string;
  verdict: string;
  generatedOn: string;
  counts: readonly ImpactCount[];
  topFixes: readonly TopFix[];
  pages: readonly ReportPageSection[];
  cleanPages: readonly string[];
  cannotCheck: readonly CannotCheckItem[];
}

/** Builds the plain-language report of one site, from the site result and an injected yyyy-mm-dd date. */
export function buildReport(site: SiteResult, generatedOn: string): PlainReport;
export function renderReportHtml(report: PlainReport): string;
export function renderReportMarkdown(report: PlainReport): string;
export function renderReportText(report: PlainReport): string;
/** Every fixed sentence the report uses, so a test can score the templates on the reading level. */
export function templateSentences(): string[];

export const REPORT_TITLE: string;
export const REPORT_FOOTER: string;
export const NEEDS_REVIEW_ONLY_PAGE: string;
export const CLEAN_PAGES_PREFIX: string;
export const WHERE_LABEL: string;
export const WHO_LABEL: string;
export const HOW_TO_FIX_LABEL: string;
export const DEVELOPER_LABEL: string;

/** The SARIF version the writer produces. */
export const SARIF_VERSION: string;
/** Writes a run as a SARIF 2.1.0 document, with no trailing newline. */
export function toSarif(site: SiteResult): string;
