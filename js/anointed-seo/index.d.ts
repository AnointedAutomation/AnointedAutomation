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
  description: string | null;
  canonical: string | null;
  lang: string | null;
  [key: string]: unknown;
}

export class MetaChecker {
  constructor(options?: MetaCheckOptions);
  check(html: string, page?: string): SeoReport;
  checkPages(pages: Iterable<{ url: string; html: string }>): SeoReport;
}

export function checkMeta(html: string, page?: string, options?: MetaCheckOptions): SeoReport;
export function checkMetaPages(pages: Iterable<{ url: string; html: string }>, options?: MetaCheckOptions): SeoReport;
export function checkMetaUrl(url: string, fetchImpl?: typeof fetch, options?: MetaCheckOptions): Promise<SeoReport>;
export function metaReportToJson(report: SeoReport): string;

export interface SitemapEntryOptions {
  lastModified?: string | Date;
  changeFrequency?: string;
  priority?: number;
  images?: SitemapImage[];
  videos?: SitemapVideo[];
  news?: SitemapNews;
  alternates?: SitemapAlternate[];
}

export class SitemapImage {
  constructor(loc: string, options?: Record<string, unknown>);
}

export class SitemapVideo {
  constructor(options: Record<string, unknown>);
}

export class SitemapNews {
  constructor(options: Record<string, unknown>);
}

export class SitemapAlternate {
  constructor(hreflang: string, href: string);
}

export class SitemapUrl {
  constructor(loc: string, options?: SitemapEntryOptions);
}

export class SitemapBuilder {
  constructor(maxUrlsPerSitemap?: number, maxBytesPerSitemap?: number);
  readonly count: number;
  add(url: SitemapUrl | string): this;
  validate(): SeoReport;
  build(): string[];
  buildGzipped(): Uint8Array[];
}

export const ChangeFrequency: Record<string, string>;
export function buildSitemapIndex(locations: string[], lastModified?: string | Date): string;
export function escapeXml(value: string): string;
export function isoDate(value: string | Date): string;

export const IndexNowStatus: Record<string, string>;
export const DEFAULT_ENDPOINT: string;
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
  createPayload(urls: Iterable<string>): unknown;
}

export class IndexNowBatchResult {
  readonly statusCode: number;
  readonly status: string;
  readonly urlCount: number;
}

export class IndexNowResult {
  readonly accepted: boolean;
  readonly statusCode: number;
  readonly urlCount: number;
  readonly batches: IndexNowBatchResult[];
}

export function isValidKey(key: string): boolean;
export function keyFileContent(key: string): string;
export function createKey(length?: number): string;
export function mapStatus(statusCode: number): string;
export function resolveHost(url: string): string | null;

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
  constructor(ratingValue: number, reviewCount: number, options?: Record<string, unknown>);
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

export class CrawlerBot {
  readonly name: string;
  readonly userAgent: string;
  readonly category: string;
}

export const CrawlerBots: {
  all: readonly CrawlerBot[];
  training: readonly CrawlerBot[];
  search: readonly CrawlerBot[];
  userFetchers: readonly CrawlerBot[];
  find(userAgent: string): CrawlerBot | null;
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
  constructor(fields: Record<string, unknown>);
  readonly id: string;
  readonly title: string;
  readonly link: string;
}

export const ProductCondition: Record<string, string>;
export const ProductAvailability: Record<string, string>;
export const ACP_COLUMNS: readonly string[];
export function validateFeed(products: Iterable<FeedProduct>): SeoReport;
export function isPublishable(products: Iterable<FeedProduct>): boolean;
export function toRow(product: FeedProduct): string[];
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

export function auditSite(
  url: string,
  options?: {
    fetch?: typeof fetch;
    paths?: Partial<{ robots: string; sitemap: string; llms: string; llmsJson: string; feeds: string[] }>;
    checkMarkdown?: boolean;
  },
): Promise<SeoAuditResult>;

export interface WebBotAuthResult {
  verified: boolean;
  status: string;
  reason?: string;
}

export function verifyWebBotAuth(request: unknown, options?: Record<string, unknown>): Promise<WebBotAuthResult>;
