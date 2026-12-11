// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export type DeliverabilitySeverityValue = "none" | "info" | "warning" | "error";

/** Severity values, matching the .NET `DeliverabilitySeverity` without the undetermined `none`. */
export declare const DeliverabilitySeverity: {
  readonly None: "none";
  readonly Info: "info";
  readonly Warning: "warning";
  readonly Error: "error";
};

export declare class DeliverabilityFinding {
  constructor(
    code: string,
    severity: Exclude<DeliverabilitySeverityValue, "none">,
    message: string,
    evidence: string,
    docUrl: string,
  );
  readonly code: string;
  readonly severity: "info" | "warning" | "error";
  readonly message: string;
  readonly evidence: string;
  readonly docUrl: string;
  toString(): string;
}

export interface DeliverabilityFindingJson {
  code: string;
  severity: "info" | "warning" | "error";
  message: string;
  evidence: string;
  docUrl: string;
}

export interface DeliverabilityReportJson {
  passed: boolean;
  errorCount: number;
  warningCount: number;
  infoCount: number;
  findings: DeliverabilityFindingJson[];
}

export declare class DeliverabilityReport {
  readonly findings: DeliverabilityFinding[];
  readonly passed: boolean;
  readonly errorCount: number;
  readonly warningCount: number;
  readonly infoCount: number;
  add(finding: DeliverabilityFinding): this;
  addRange(findings: Iterable<DeliverabilityFinding>): this;
  count(severity: DeliverabilitySeverityValue): number;
  toJSON(): DeliverabilityReportJson;
}

export type DnsStatusValue = "ok" | "nxdomain" | "nodata" | "timeout" | "servfail";

/** The outcome of one DNS query; ordinary failures are statuses, never exceptions. */
export declare const DnsStatus: {
  readonly ok: "ok";
  readonly nxdomain: "nxdomain";
  readonly nodata: "nodata";
  readonly timeout: "timeout";
  readonly servfail: "servfail";
};

export declare class DnsResult {
  constructor(status: DnsStatusValue, records: string[]);
  readonly status: DnsStatusValue;
  readonly records: readonly string[];
}

export interface DnsResolver {
  queryTxt(name: string): Promise<DnsResult>;
  queryA(name: string): Promise<DnsResult>;
  queryAaaa(name: string): Promise<DnsResult>;
  queryMx(name: string): Promise<DnsResult>;
  queryPtr(ipAddress: string): Promise<DnsResult>;
  queryCname(name: string): Promise<DnsResult>;
}

/** The documentation URLs every finding cites. */
export declare const Docs: {
  readonly spf: string;
  readonly dkim: string;
  readonly dmarc: string;
  readonly oneClick: string;
  readonly listUnsubscribe: string;
  readonly google: string;
  readonly yahoo: string;
  readonly tenDlc: string;
};

export declare function normalizeName(name: string): string;
export declare function spfRecords(answer: DnsResult): string[];
export declare function checkSpf(domain: string, resolver: DnsResolver): Promise<DeliverabilityReport>;

export declare function checkDkim(domain: string, selectors: string[], resolver: DnsResolver): Promise<DeliverabilityReport>;
export declare function rsaKeyBits(base64: string): number;

export declare function checkDmarc(domain: string, resolver: DnsResolver): Promise<DeliverabilityReport>;

export declare function checkUnsubscribe(headers: Record<string, string>): DeliverabilityReport;

export interface BulkSenderProfile {
  spamRatePercent: number;
  tlsEnabled: boolean;
  reverseDnsValid: boolean;
}

export interface BulkSenderResultShape {
  score: number;
  report: DeliverabilityReport;
}

export declare function checkBulk(
  spf: DeliverabilityReport,
  dkim: DeliverabilityReport,
  dmarc: DeliverabilityReport,
  unsubscribe: DeliverabilityReport,
  profile: BulkSenderProfile | null,
): BulkSenderResultShape;

export interface CampaignRegistration {
  brand: string;
  useCase: string;
  description: string;
  sampleMessages: string[];
  optInDescription: string;
  privacyPolicyUrl?: string | null;
  frequency?: string | null;
  dataSharingStatement?: string | null;
}

export interface CampaignUseCase {
  name: string;
  descriptionKeywords: string[];
}

/** The carrier rules table, read from `src/rules/campaign-rules.json`. */
export interface CampaignRulesShape {
  version: number;
  minimumDescriptionLength: number;
  minimumSampleMessages: number;
  minimumOptInLength: number;
  maximumMessagesPerMonth: number;
  vagueTerms: string[];
  publicShorteners: string[];
  verbalOptInPhrases: string[];
  optOutKeywords: string[];
  helpKeywords: string[];
  frequencyWords: string[];
  dataSharingPhrases: string[];
  useCases: CampaignUseCase[];
}

export declare const campaignRules: Readonly<CampaignRulesShape>;
export declare const MINIMUM_DESCRIPTION_LENGTH: number;
export declare const MINIMUM_SAMPLE_MESSAGES: number;
export declare const MINIMUM_OPT_IN_LENGTH: number;
export declare function checkCampaign(
  registration: CampaignRegistration,
  rules?: CampaignRulesShape,
): DeliverabilityReport;

/** Every finding code and its severity; the same catalogue the .NET package ships in FindingCodes. */
export declare const FINDING_CODES: Readonly<Record<string, "info" | "warning" | "error">>;

export interface AuditOptions {
  selectors: string[];
  headers?: Record<string, string> | null;
  profile?: BulkSenderProfile | null;
  campaign?: CampaignRegistration | null;
}

export declare class DeliverabilityAuditResult {
  readonly domain: string;
  readonly spf: DeliverabilityReport;
  readonly dkim: DeliverabilityReport;
  readonly dmarc: DeliverabilityReport;
  readonly unsubscribe: DeliverabilityReport;
  readonly bulk: BulkSenderResultShape;
  readonly campaign: DeliverabilityReport | null;
  readonly report: DeliverabilityReport;
  readonly score: number;
  readonly passed: boolean;
  toJSON(): DeliverabilityReportJson;
  toText(): string;
}

export declare function audit(domain: string, options: AuditOptions, resolver: DnsResolver): Promise<DeliverabilityAuditResult>;

export interface NodeResolverOptions {
  logger?: { warn: (message: string) => void };
  timeoutMilliseconds?: number;
  tries?: number;
  resolver?: object;
}

/**
 * The default resolver: `node:dns/promises` against the operating system's nameservers. A caught failure is logged at
 * warning level with the query name, type and error code, then mapped to a status.
 */
export declare function createNodeResolver(options?: NodeResolverOptions): DnsResolver;

/** Wraps a resolver so an audit never sends the same query twice. */
export declare function createCachingResolver(resolver: DnsResolver): DnsResolver;
