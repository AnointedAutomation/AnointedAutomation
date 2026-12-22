// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export type Severity = "none" | "info" | "warning" | "error";

export const SeoSeverity: {
  readonly None: "none";
  readonly Info: "info";
  readonly Warning: "warning";
  readonly Error: "error";
};

export class SeoFinding {
  constructor(code: string, severity: Severity, message: string, page?: string);
  readonly code: string;
  readonly severity: Severity;
  readonly message: string;
  readonly page?: string;
  toString(): string;
}

export class SeoReport {
  constructor(findings?: Iterable<SeoFinding>);
  readonly findings: SeoFinding[];
  readonly passed: boolean;
  readonly score: number;
  readonly errorCount: number;
  readonly warningCount: number;
  readonly infoCount: number;
  add(finding: SeoFinding): this;
  addRange(report: SeoReport): this;
  count(severity: Severity): number;
}

export interface MetaCheckOptions {
  [key: string]: unknown;
}

export const META_DEFAULTS: Readonly<MetaCheckOptions>;

export class MetaHead {
  static parse(html: string): MetaHead;
  title: string | null;
  titles: string[];
  description: string | null;
  canonical: string | null;
  lang: string | null;
  [key: string]: unknown;
}

export class MetaChecker {
  constructor(options?: MetaCheckOptions);
  check(html: string, page?: string | { url: string }): SeoReport;
  checkPages(pages: Iterable<{ url: string; html: string }>): SeoReport;
}

export function checkMeta(html: string, page?: string | { url: string }, options?: MetaCheckOptions): SeoReport;
export function checkMetaPages(pages: Iterable<{ url: string; html: string }>, options?: MetaCheckOptions): SeoReport;
export function checkMetaUrl(url: string, fetchImpl?: typeof fetch, options?: MetaCheckOptions): Promise<SeoReport>;
export function metaReportToJson(report: SeoReport): string;

export interface RedirectResultShape {
  applies: boolean;
  location: string | null;
  statusCode: number;
  chain: string[];
  loop: boolean;
}

export class RedirectRule {
  constructor(from: string, to: string, statusCode?: number);
  readonly from: string;
  readonly to: string;
  readonly statusCode: number;
  readonly isWildcard: boolean;
}

export class RedirectTable {
  add(from: string | RedirectRule, to?: string, statusCode?: number): this;
  addRule(rule: RedirectRule): this;
  readonly rules: RedirectRule[];
  readonly count: number;
  find(path: string): RedirectRule | null;
  validate(): SeoReport;
  apply(path: string): RedirectResultShape;
}

export class RedirectEngine {
  constructor(table: RedirectTable, origin?: string);
  evaluate(pathAndQuery: string): RedirectResultShape;
}

export function canonicalizeUrl(url: string, rules?: Record<string, unknown>): string;
export function canonicalizePath(path: string, rules?: Record<string, unknown>): string;
export function isTrackingParameter(name: string): boolean;
export function toNextRedirects(table: RedirectTable): Array<{ source: string; destination: string; permanent: boolean }>;
export function createExpressRedirectHandler(table: RedirectTable, options?: Record<string, unknown>): unknown;
export function createNextRedirectMiddleware(table: RedirectTable, options?: Record<string, unknown>): (path: string) => unknown;

export class SitemapUrl {
  constructor(loc: string, lastModified?: string | Date);
}

export class SitemapImage {
  constructor(loc: string);
}

export class SitemapVideo {
  constructor(thumbnailLoc: string, title: string, description: string);
}

export class SitemapNews {
  constructor(publicationName: string, language: string, publicationDate: string | Date, title: string);
}

export class SitemapAlternate {
  constructor(hreflang: string, href: string);
}

export class SitemapAgentResources {
  constructor(origin: string);
  origin: string;
  llmsTxt: boolean;
  llmsFullTxt: boolean;
  llmsJson: boolean;
  markdownPages: string[];
  feeds: string[];
  mcpUrl?: string;
  apiDocsUrl?: string;
  lastModified?: string | Date;
  urls(): string[];
}

export class SitemapBuilder {
  constructor(options?: { maxUrlsPerSitemap?: number; maxBytesPerSitemap?: number });
  readonly count: number;
  add(url: SitemapUrl): this;
  addAgentResources(resources: SitemapAgentResources): this;
  validate(now?: Date): SeoReport;
  build(): string[];
  buildGzipped(): Uint8Array[];
  buildSite(documentUrl: (index: number) => string, lastModified?: string | Date): { documents: string[]; locations: string[]; index: string | null };
  buildGzippedSite(documentUrl: (index: number) => string, lastModified?: string | Date): { documents: Uint8Array[]; locations: string[]; index: string | null };
}

export const ChangeFrequency: Record<string, string>;
export const NEWS_MAX_URLS: number;
export const NEWS_WINDOW_MS: number;
export function buildSitemapIndex(locations: string[], lastModified?: string | Date): string;
export function escapeXml(value: string): string;
export function isoDate(value: string | Date): string;

export const IndexNowStatus: Record<string, string>;
export const DEFAULT_ENDPOINT: string;
export const BING_ENDPOINT: string;
export const YANDEX_ENDPOINT: string;
export const INDEXNOW_ENGINES: ReadonlyArray<{ name: string; endpoint: string }>;
export const MAX_URLS_PER_CALL: number;

export interface IndexNowOptionsShape {
  key: string;
  keyLocation?: string;
  endpoint?: string;
  host?: string;
}

export class IndexNowClient {
  constructor(options: IndexNowOptionsShape, fetchImpl?: typeof fetch);
  readonly key: string;
  submit(urls: Iterable<string>): Promise<IndexNowResult>;
  submitToEngines(urls: Iterable<string>, engines?: ReadonlyArray<{ name: string; endpoint: string }>): Promise<IndexNowEngineResult[]>;
  createPayload(urls: Iterable<string>): unknown;
}

export class IndexNowEngineResult {
  constructor(engine: string, endpoint: string, result: IndexNowResult);
  readonly engine: string;
  readonly endpoint: string;
  readonly result: IndexNowResult;
  readonly accepted: boolean;
}

export class IndexNowBatchResult {
  readonly statusCode: string;
  readonly httpStatusCode: number;
  readonly count: number;
  readonly message?: string;
  readonly accepted: boolean;
}

export class IndexNowResult {
  readonly accepted: boolean;
  readonly statusCode: string;
  readonly urlCount: number;
  readonly message?: string;
  readonly batches: IndexNowBatchResult[];
}

export function isValidKey(key: string): boolean;
export function keyFileContent(key: string): string;
export function indexNowKeyPath(key: string): string;
export function handleIndexNowKey(request: Request, key: string): Response | null;
export function createIndexNowKeyWebHandler(options: { key: string }): (request: Request) => Response | null;
export function createIndexNowKeyHandler(options: { key: string }): (req: unknown, res: unknown, next: () => void) => void;
export function createKey(length?: number): string;
export function mapStatus(statusCode: number): string;
export function resolveHost(url: string): string;

export class JsonLdNode {
  toJson(): string;
  toScriptTag(): string;
  validate(): SeoReport;
}

export class JsonLdProduct extends JsonLdNode {
  constructor(name: string, offers: JsonLdOffer | JsonLdOffer[], options?: Record<string, unknown>);
}
export class JsonLdOrganization extends JsonLdNode {
  constructor(name: string, url: string, options?: Record<string, unknown>);
}
export class JsonLdWebSite extends JsonLdNode {
  constructor(name: string, url: string, options?: Record<string, unknown>);
}
export class JsonLdBreadcrumbList extends JsonLdNode {
  constructor(items: JsonLdBreadcrumbItem[]);
}
export class JsonLdFaqPage extends JsonLdNode {
  constructor(questions: JsonLdQuestion[]);
}
export class JsonLdArticle extends JsonLdNode {
  constructor(headline: string, author: JsonLdPerson | string, published: string | Date, image: string, options?: Record<string, unknown>);
}
export class JsonLdLocalBusiness extends JsonLdNode {
  constructor(name: string, address: JsonLdPostalAddress, options?: Record<string, unknown>);
}
export class JsonLdOffer {
  constructor(price: number | string, currency: string, options?: Record<string, unknown>);
}
export class JsonLdAggregateRating {
  constructor(ratingValue: number, ratingCount: number, options: { bestRating: number; worstRating: number });
}
export class JsonLdSearchAction {
  constructor(target: string, queryInput?: string);
}
export class JsonLdPostalAddress {
  constructor(options: Record<string, unknown>);
}
export class JsonLdPerson {
  constructor(name: string, options?: Record<string, unknown>);
}
export class JsonLdBreadcrumbItem {
  constructor(name: string, url: string);
}
export class JsonLdQuestion {
  constructor(name: string, answer: string);
}

export class LlmsLink {
  constructor(name: string, url: string, description?: string, content?: string);
}
export class LlmsSection {
  constructor(title: string, details?: string);
  add(link: LlmsLink | string, url?: string, description?: string): this;
}
export class LlmsSiteModel {
  constructor(title: string, summary?: string, details?: string);
  addSection(title: string, details?: string): LlmsSection;
}
export function buildLlmsTxt(model: LlmsSiteModel): string;
export function buildLlmsFullTxt(model: LlmsSiteModel): string;
export function buildLlmsJson(model: LlmsSiteModel): string;
export function validateLlms(model: LlmsSiteModel): SeoReport;

export class RobotsPolicyBuilder {
  startGroup(...userAgents: string[]): this;
  allow(path: string): this;
  disallow(path: string): this;
  crawlDelay(seconds: number): this;
  sitemap(url: string): this;
  comment(text: string): this;
  contentSignals(search: string, aiInput: string, aiTrain: string): this;
  allowEverything(): this;
  /** The default policy: allow only search engines, block every AI crawler, search=yes, ai-input=no, ai-train=no. */
  searchEnginesOnly(): this;
  /** Adds a comment pointing AI agents to an API or MCP server instead of crawling. */
  pointAgentsTo(url: string): this;
  blockTrainingBots(): this;
  allowSearchAndCitationBots(): this;
  noteUserTriggeredFetchers(): this;
  build(): RobotsPolicy;
}

export class RobotsPolicy {
  validate(): SeoReport;
  toText(): string;
  toString(): string;
}

export const CrawlerCategory: {
  readonly None: "none";
  readonly SearchEngine: "search_engine";
  readonly AiTraining: "ai_training";
  readonly AiSearch: "ai_search";
  readonly AiUserFetcher: "ai_user_fetcher";
};

export class CrawlerBot {
  constructor(name: string, category: string, userAgentFragments?: string[], hostSuffixes?: string[]);
  readonly name: string;
  readonly category: string;
  readonly userAgentFragments: readonly string[];
  readonly hostSuffixes: readonly string[];
  readonly isAi: boolean;
  matches(userAgent: string): boolean;
}

export const CrawlerBots: {
  All: readonly CrawlerBot[];
  SearchEngines: readonly CrawlerBot[];
  Ai: readonly CrawlerBot[];
  Training: readonly CrawlerBot[];
  Search: readonly CrawlerBot[];
  UserFetchers: readonly CrawlerBot[];
  find(userAgent: string | null): CrawlerBot | null;
};

export const MARKDOWN_CONTENT_TYPE: string;
export const HTML_CONTENT_TYPE: string;

export class MarkdownResponse {
  constructor(statusCode: number, body: string, contentType: string, handled: boolean);
  readonly statusCode: number;
  readonly body: string;
  readonly contentType: string;
  readonly handled: boolean;
  readonly vary: string;
}

export function htmlToMarkdown(html: string): string;
export function acceptsMarkdown(acceptHeader?: string): boolean;
export function normalizePath(path?: string): string;
export function handleMarkdown(request: {
  method?: string;
  path?: string;
  accept?: string;
  htmlFor: (path: string) => string | null | undefined;
}): MarkdownResponse;
export function createExpressHandler(options: { htmlFor: (path: string) => string | null | undefined }): unknown;
export function createWebHandler(options: { htmlFor: (path: string) => string | null | undefined }): unknown;

export class FeedProduct {
  constructor(id: string, title: string, description: string, link: string, imageLink: string);
  readonly id: string;
  readonly title: string;
  readonly description: string;
  readonly link: string;
  readonly imageLink: string;
  brand?: string;
  sellerName?: string;
  sellerUrl?: string;
  offerId?: string;
  targetCountries?: string[];
  storeCountry?: string;
  isEligibleSearch?: boolean;
  gtin?: string;
  mpn?: string;
  itemGroupId?: string;
  condition: string;
  availability: string;
  priceAmount?: number;
  currency?: string;
  salePriceAmount?: number;
  variantAttributes?: Record<string, string>;
}

export const ProductCondition: Record<string, string>;
export const ProductAvailability: Record<string, string>;
export const FeedTarget: Record<"OpenAi" | "Merchant" | "All", "openai" | "merchant" | "all">;
export type FeedTargetValue = "openai" | "merchant" | "all";
export const ACP_COLUMNS: readonly string[];
export function validateFeed(products: Iterable<FeedProduct>, target?: FeedTargetValue): SeoReport;
export function isPublishable(products: Iterable<FeedProduct>, target?: FeedTargetValue): boolean;
export function toRow(product: FeedProduct): Record<string, unknown>;
export function toAcpJsonLines(products: FeedProduct[]): string;
export function toAcpTsv(products: FeedProduct[]): string;
export function toGzippedJsonLines(products: FeedProduct[]): Uint8Array;
export function toGzippedTsv(products: FeedProduct[]): Uint8Array;
export function toMerchantXml(products: FeedProduct[], options?: Record<string, unknown>): string;
export function toGzippedMerchantXml(products: FeedProduct[], options?: Record<string, unknown>): Uint8Array;

export class AuditResource {
  constructor(path: string, statusCode: number, contentType?: string);
  readonly path: string;
  readonly statusCode: number;
  readonly contentType?: string;
  readonly found: boolean;
}

export class SeoAuditResult {
  constructor(url: string, report: SeoReport, resources: AuditResource[]);
  readonly url: string;
  readonly report: SeoReport;
  readonly resources: AuditResource[];
  toText(): string;
  toJson(): string;
}

export const AUDIT_DEFAULT_PATHS: Readonly<{
  robots: string;
  sitemap: string;
  llms: string;
  llmsJson: string;
  feeds: readonly string[];
}>;

export type PageSource = "sitemap" | "list";

export interface PageAuditOptions {
  /** "sitemap" reads the sitemap; "list" uses urls. Required. */
  source: PageSource;
  /** Absolute http or https page URLs, in order. Required in list mode. */
  urls?: string[];
  /** How many pages to audit, 1 to 500. Default 25. */
  maxPages?: number;
  /** Page requests in flight at once, 1 to 16. Default 4. */
  concurrency?: number;
}

export class PageAuditEntry {
  constructor(url: string, finalUrl: string, statusCode: number | null, redirectCount: number, score: number, findings: SeoFinding[]);
  readonly url: string;
  readonly finalUrl: string;
  readonly statusCode: number | null;
  readonly redirectCount: number;
  readonly score: number;
  readonly findings: SeoFinding[];
}

export interface PageFindingCount {
  code: string;
  count: number;
}

export interface PageScore {
  url: string;
  score: number;
}

export interface PageAuditSummary {
  pagesAudited: number;
  pagesSkippedByCap: number;
  pagesFailed: number;
  errors: number;
  warnings: number;
  info: number;
  topFindingCodes: PageFindingCount[];
  worstPages: PageScore[];
  pageScoreAverage: number | null;
  pageScoreMin: number | null;
  crossPageFindings: SeoFinding[];
}

export class SitePageAuditResult {
  constructor(url: string, report: SeoReport, pages: PageAuditEntry[], summary: PageAuditSummary);
  readonly url: string;
  readonly report: SeoReport;
  readonly pages: PageAuditEntry[];
  readonly summary: PageAuditSummary;
  readonly score: number;
  readonly findings: SeoFinding[];
  toText(): string;
  toJson(): string;
}

export function auditPages(
  siteUrl: string,
  options: {
    pages: PageAuditOptions;
    fetch?: typeof fetch;
    paths?: Partial<{ robots: string; sitemap: string; llms: string; llmsJson: string; feeds: string[] }>;
    checkMarkdown?: boolean;
    checkLinks?: boolean;
    maxUrls?: number;
    concurrency?: number;
    allowPrivateHosts?: boolean;
    maxPageBytes?: number;
    maxFileBytes?: number;
    maxRedirects?: number;
    resolveHost?: (host: string) => Promise<string[] | null>;
  },
): Promise<SitePageAuditResult>;

export function auditSite(
  url: string,
  options?: {
    fetch?: typeof fetch;
    paths?: Partial<{ robots: string; sitemap: string; llms: string; llmsJson: string; feeds: string[] }>;
    checkMarkdown?: boolean;
    /** Check every sitemap URL and canonical target for status, redirects and loops. Default true. */
    checkLinks?: boolean;
    /** How many sitemap URLs the link integrity step checks. 0 turns it off. Default 50. */
    maxUrls?: number;
    /** How many link integrity requests may be in flight at once (1 to 16). Default 4. */
    concurrency?: number;
    allowPrivateHosts?: boolean;
    maxPageBytes?: number;
    maxFileBytes?: number;
    maxRedirects?: number;
    resolveHost?: (host: string) => Promise<string[] | null>;
  },
): Promise<SeoAuditResult>;

export interface PublicEndpoint {
  path: string;
  kind: "page" | "api";
  file: string;
  framework: "next-app" | "next-pages" | "sveltekit" | "astro" | "nuxt" | "remix" | "vite" | "router-config" | "html" | string;
}

export interface RepositoryResource {
  path: string;
  file: string;
  found: boolean;
}

export interface RepositoryAuditResult {
  root: string;
  endpoints: PublicEndpoint[];
  report: SeoReport;
  resources: RepositoryResource[];
  toText(): string;
  toJson(): string;
}

export const REPOSITORY_DEFAULTS: Readonly<{
  excludeDirectories: readonly string[];
  maxFiles: number;
  feedPaths: readonly string[];
  baseUrl: string | null;
}>;

export function auditRepository(
  root: string,
  options?: {
    excludeDirectories?: string[];
    maxFiles?: number;
    feedPaths?: string[];
    baseUrl?: string | null;
    reader?: {
      readdirSync(path: string, options: { withFileTypes: true }): unknown[];
      readFileSync(path: string, encoding: "utf8"): string;
    };
  },
): RepositoryAuditResult;

export const HARD_PAGE_CEILING: number;

export interface GuardedFetchSettings {
  maxBytes: number;
  maxRedirects: number;
  timeoutMs: number;
  allowPrivateHosts: boolean;
  userAgent: string;
  resolveHost: (host: string) => Promise<string[] | null>;
  fetchImpl: typeof fetch;
}

export interface FetchAnswer {
  statusCode: number | null;
  location?: string | null;
  contentType: string | null;
  body: string | null;
  vary: string | null;
  xRobotsTag: string | null;
  truncated?: boolean;
  error: string | null;
  blocked: string | null;
  blockedReason?: string | null;
  resolutionFailed?: boolean;
  finalUrl?: string;
  redirectCount?: number;
}

export interface GuardedFetcher {
  get(url: string, accept?: string | null, maxBytes?: number): Promise<FetchAnswer>;
  getOnce(url: string, accept?: string | null, maxBytes?: number): Promise<FetchAnswer>;
  getFollowing(url: string, accept?: string | null, maxBytes?: number): Promise<FetchAnswer>;
  getMany(urls: string[], concurrency: number): Promise<FetchAnswer[]>;
  isBlocked(url: string): Promise<{ url: string; reason: string | null; resolutionFailed?: boolean } | null>;
}

export interface CrawlPlan {
  urls: string[];
  foreignHostUrls: string[];
  skippedByCap: number;
}

export function createGuardedFetcher(options: GuardedFetchSettings): GuardedFetcher;
export function readSitemapUrls(xml: string): string[];
export function planCrawl(siteUrl: string, candidates: string[], maxPages: number): CrawlPlan;

export interface WebBotAuthResult {
  verified: boolean;
  status: string;
  reason?: string;
}

export function verifyWebBotAuth(request: unknown, options?: Record<string, unknown>): Promise<WebBotAuthResult>;

/** The level of a log line: Warning or Error, never lower. */
export type SeoLogLevel = "warning" | "error";

/** The sink of the kit's log lines, called before a caught failure is returned, rethrown or handled. */
export type SeoLogger = (level: SeoLogLevel, id: string, message: string, cause?: unknown) => void;

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX: string;
/** Builds one kit's own log sink: the console writer and the four calls, so kits never share a logger. */
export function createLogger(prefix: string): {
  setLogger(logger: SeoLogger): void;
  resetLogger(): void;
  logWarning(id: string, message: string, cause?: unknown): void;
  logError(id: string, message: string, cause?: unknown): void;
};
/** Routes the log lines of the kit to another sink. */
export function setLogger(logger: SeoLogger): void;
/** Puts the default console logger back. */
export function resetLogger(): void;
export function logWarning(id: string, message: string, cause?: unknown): void;
export function logError(id: string, message: string, cause?: unknown): void;

/**
 * The fixed paths and content types of the /.well-known discovery files, matching
 * AnointedAutomation.SEO.WellKnown.WellKnownPaths.
 */
export const WellKnownPaths: {
  readonly securityTxt: "/.well-known/security.txt";
  readonly securityTxtContentType: "text/plain; charset=utf-8";
  readonly changePassword: `/.well-known/change-password`;
  readonly apiCatalog: "/.well-known/api-catalog";
  readonly apiCatalogContentType: string;
};

/** Fluent builder for /.well-known/security.txt (RFC 9116). */
export class SecurityTxtBuilder {
  addContact(uri: string): this;
  withExpires(expires: Date): this;
  addEncryption(uri: string): this;
  addAcknowledgments(uri: string): this;
  addCanonical(uri: string): this;
  addPolicy(uri: string): this;
  addHiring(uri: string): this;
  withPreferredLanguages(...tags: string[]): this;
  addComment(text: string): this;
  build(): SecurityTxt;
}

/** A /.well-known/security.txt file (RFC 9116). */
export class SecurityTxt {
  readonly contacts: readonly string[];
  readonly expires: Date;
  readonly encryptions: readonly string[];
  readonly acknowledgments: readonly string[];
  readonly preferredLanguages: readonly string[];
  readonly canonicals: readonly string[];
  readonly policies: readonly string[];
  readonly hirings: readonly string[];
  readonly comments: readonly string[];
  toText(): string;
  validate(now: Date): SeoReport;
  static validate(text: string, now: Date): SeoReport;
}

/** The answer on /.well-known/change-password (W3C, provisional). */
export class ChangePasswordRedirect {
  constructor(target: string, statusCode: 302 | 303 | 307);
  readonly path: string;
  readonly location: string;
  readonly statusCode: number;
}

/** Fluent builder for /.well-known/api-catalog (RFC 9727, RFC 9264 JSON form). */
export class ApiCatalogBuilder {
  addApi(anchor: string, serviceDesc?: string | null, serviceDoc?: string | null, status?: string | null): this;
  build(): ApiCatalog;
}

/** A /.well-known/api-catalog Linkset document (RFC 9727). */
export class ApiCatalog {
  readonly count: number;
  readonly anchors: readonly string[];
  toJson(): string;
  static validate(json: string): SeoReport;
}
