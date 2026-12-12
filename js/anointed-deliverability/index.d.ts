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
  constructor(status: DnsStatusValue, records: string[], error?: string | null);
  readonly status: DnsStatusValue;
  readonly records: readonly string[];
  /** The resolver's error code, for a `servfail` answer only; null otherwise. */
  readonly error: string | null;
}

export interface DnsResolver {
  queryTxt(name: string): Promise<DnsResult>;
  queryA(name: string): Promise<DnsResult>;
  queryAaaa(name: string): Promise<DnsResult>;
  queryMx(name: string): Promise<DnsResult>;
  queryPtr(ipAddress: string): Promise<DnsResult>;
  queryCname(name: string): Promise<DnsResult>;
}

/** The `node:dns/promises` calls the default resolver makes; inject one in a test instead of a real resolver. */
export interface NodeDnsClient {
  resolveTxt(name: string): Promise<string[][]>;
  resolve4(name: string): Promise<string[]>;
  resolve6(name: string): Promise<string[]>;
  resolveMx(name: string): Promise<{ priority: number; exchange: string }[]>;
  resolveCname(name: string): Promise<string[]>;
  reverse(ipAddress: string): Promise<string[]>;
}

export interface NodeDnsResolverOptions {
  /** The name servers to use, or `"system"` for the operating system's list. */
  servers: string[] | "system";
  /** How long one query may take, an integer from 100 to 60000. */
  timeoutMs: number;
  /** How many times a query is tried, an integer from 1 to 4. */
  tries: number;
  /** Test seam: the client the resolver calls instead of `node:dns/promises`. */
  client?: NodeDnsClient;
  /**
   * Called with one line per failed lookup, before the outcome is mapped or the failure is rethrown. Defaults to
   * `process.emitWarning`.
   */
  logger?: (message: string) => void;
}

/**
 * The default resolver over `node:dns/promises`: every ordinary DNS failure becomes a `DnsResult` status, and each
 * name and type is asked at most once per resolver.
 */
export declare function createNodeDnsResolver(options: NodeDnsResolverOptions): DnsResolver;

export declare class SpfResult {
  readonly domain: string;
  readonly record: string | null;
  readonly lookupCount: number;
  readonly voidLookupCount: number;
  readonly lookupPath: readonly string[];
  readonly authorizedRanges: readonly string[];
  readonly findings: readonly DeliverabilityFinding[];
}

/** Checks a domain's SPF publication against RFC 7208. */
export declare function checkSpf(domain: string, resolver: DnsResolver): Promise<SpfResult>;

export declare class DkimSelectorResult {
  readonly selector: string;
  readonly found: boolean;
  readonly keyType: string | null;
  readonly keyBits: number | null;
  readonly revoked: boolean;
  readonly testMode: boolean;
}

export declare class DkimResult {
  readonly domain: string;
  readonly selectors: readonly DkimSelectorResult[];
  readonly findings: readonly DeliverabilityFinding[];
}

/** The generic selector names worth probing when the caller does not know them. */
export declare const DkimCommonSelectors: readonly string[];

export interface DkimCheckOptions {
  /** When true, an empty selector list probes `DkimCommonSelectors`. Off by default. */
  discoverCommonSelectors?: boolean;
}

/** Checks the DKIM key records of a domain per RFC 6376 section 3.6.1. */
export declare function checkDkim(
  domain: string,
  selectors: string[],
  options: DkimCheckOptions,
  resolver: DnsResolver,
): Promise<DkimResult>;

export declare const DmarcPolicy: {
  readonly None: "none";
  readonly Missing: "missing";
  readonly NoneMonitor: "noneMonitor";
  readonly Quarantine: "quarantine";
  readonly Reject: "reject";
};

export declare const DmarcRecordSource: {
  readonly None: "none";
  readonly Domain: "domain";
  readonly Organizational: "organizational";
};

export declare class DmarcResult {
  readonly domain: string;
  readonly record: string | null;
  readonly source: "none" | "domain" | "organizational";
  readonly effectivePolicy: "none" | "missing" | "noneMonitor" | "quarantine" | "reject";
  readonly pct: number | null;
  readonly adkim: "r" | "s" | null;
  readonly aspf: "r" | "s" | null;
  readonly rua: readonly string[];
  readonly ruf: readonly string[];
  readonly findings: readonly DeliverabilityFinding[];
}

/** Checks a domain's DMARC publication against RFC 7489. */
export declare function checkDmarc(
  domain: string,
  organizationalDomain: string,
  resolver: DnsResolver,
): Promise<DmarcResult>;

export type MessageKindValue = "none" | "marketing" | "transactional";

/** What kind of mail the checked message is; `none` is the undetermined value and is rejected. */
export declare const MessageKind: {
  readonly None: "none";
  readonly Marketing: "marketing";
  readonly Transactional: "transactional";
};

/** A header name and value, or one `[name, value]` pair, in message order. */
export type HeaderPair = { name: string; value: string } | [string, string];

export declare class UnsubscribeResult {
  readonly unsubscribeUris: readonly string[];
  readonly oneClickReady: boolean;
  readonly findings: readonly DeliverabilityFinding[];
}

/** Checks the List-Unsubscribe headers and the RFC 8058 one-click rules of one sample message, offline. */
export declare function checkUnsubscribe(
  headers: string | HeaderPair[],
  kind: Exclude<MessageKindValue, "none">,
): UnsubscribeResult;

export declare class PtrIpResult {
  readonly ip: string;
  readonly ptrName: string | null;
  readonly forwardConfirmed: boolean;
}

export declare class PtrResult {
  readonly ips: readonly PtrIpResult[];
  readonly findings: readonly DeliverabilityFinding[];
}

/** Checks the forward-confirmed reverse DNS of the sending addresses. */
export declare function checkPtr(sendingIps: string[], resolver: DnsResolver): Promise<PtrResult>;

export type SenderVolumeValue = "none" | "bulk" | "nonBulk";

/** How much mail the sender sends a day; `none` is the undetermined value and a profile rejects it. */
export declare const SenderVolume: {
  readonly None: "none";
  readonly Bulk: "bulk";
  readonly NonBulk: "nonBulk";
};

export type RequirementStatusValue = "none" | "passed" | "failed" | "notAssessed" | "notApplicable";

/** How one readiness requirement came out. */
export declare const RequirementStatus: {
  readonly None: "none";
  readonly Passed: "passed";
  readonly Failed: "failed";
  readonly NotAssessed: "notAssessed";
  readonly NotApplicable: "notApplicable";
};

export declare class SenderProfile {
  constructor(volume: Exclude<SenderVolumeValue, "none">, kind: Exclude<MessageKindValue, "none">, spamRatePercent?: number | null);
  readonly volume: "bulk" | "nonBulk";
  readonly kind: "marketing" | "transactional";
  readonly spamRatePercent: number | null;
}

export declare class ReadinessInput {
  constructor(
    spf: SpfResult,
    dkim: DkimResult,
    dmarc: DmarcResult,
    unsubscribe?: UnsubscribeResult | null,
    ptr?: PtrResult | null,
  );
  readonly spf: SpfResult;
  readonly dkim: DkimResult;
  readonly dmarc: DmarcResult;
  readonly unsubscribe: UnsubscribeResult | null;
  readonly ptr: PtrResult | null;
}

export declare class RequirementResult {
  readonly id: string;
  readonly status: Exclude<RequirementStatusValue, "none">;
  readonly hard: boolean;
  readonly weight: number;
}

export declare class ProviderReadiness {
  readonly provider: string;
  readonly ready: boolean;
  readonly score: number | null;
  readonly requirements: readonly RequirementResult[];
  readonly failed: readonly string[];
  readonly notAssessed: readonly string[];
}

export interface ReadinessProviderJson {
  provider: string;
  ready: boolean;
  score: number | null;
  requirements: { id: string; status: string; hard: boolean; weight: number }[];
  failed: string[];
  notAssessed: string[];
}

export interface ReadinessReportJson {
  providers: ReadinessProviderJson[];
  findings: DeliverabilityFindingJson[];
}

export declare class ReadinessReport {
  readonly providers: readonly ProviderReadiness[];
  readonly findings: readonly DeliverabilityFinding[];
  toJSON(): ReadinessReportJson;
}

/** Scores Gmail and Yahoo bulk-sender readiness over a requirement table. */
export declare class ReadinessScorer {
  static loadDefault(): ReadinessScorer;
  static load(requirementsJson: string): ReadinessScorer;
  score(input: ReadinessInput, profile: SenderProfile): ReadinessReport;
}

/** Scores Gmail and Yahoo with the requirement table the package ships. */
export declare function scoreReadiness(input: ReadinessInput, profile: SenderProfile): ReadinessReport;

/** The campaign use case of a 10DLC registration, with The Campaign Registry's member names. */
export declare const CampaignUseCase: {
  readonly None: "None";
  readonly TwoFactorAuthentication: "TwoFactorAuthentication";
  readonly AccountNotification: "AccountNotification";
  readonly CustomerCare: "CustomerCare";
  readonly DeliveryNotification: "DeliveryNotification";
  readonly FraudAlert: "FraudAlert";
  readonly HigherEducation: "HigherEducation";
  readonly LowVolumeMixed: "LowVolumeMixed";
  readonly Marketing: "Marketing";
  readonly Mixed: "Mixed";
  readonly PollingVoting: "PollingVoting";
  readonly PublicServiceAnnouncement: "PublicServiceAnnouncement";
  readonly SecurityAlert: "SecurityAlert";
  readonly Charity: "Charity";
};

/** How a recipient agreed to receive the campaign's text messages. */
export declare const OptInMethod: {
  readonly None: "None";
  readonly WebForm: "WebForm";
  readonly Keyword: "Keyword";
  readonly PaperForm: "PaperForm";
  readonly Verbal: "Verbal";
  readonly Other: "Other";
};

export interface CampaignRegistrationDraft {
  brandLegalName: string;
  ein?: string | null;
  useCase: string;
  description: string;
  sampleMessages: string[];
  optInMethod: string;
  optInEvidence?: string | null;
  optOutKeywords: string[];
  helpKeywords: string[];
  helpResponse?: string | null;
  messageFrequency?: string | null;
  privacyPolicyUrl?: string | null;
  privacyPolicyText?: string | null;
  termsUrl?: string | null;
  messagesContainLinks: boolean;
  messagesContainPhoneNumbers: boolean;
  ageGatedContent: boolean;
  prohibitedContent: boolean;
}

export declare class CampaignRegistration {
  constructor(draft: CampaignRegistrationDraft);
  readonly brandLegalName: string;
  readonly ein: string | null;
  readonly useCase: string;
  readonly description: string;
  readonly sampleMessages: readonly string[];
  readonly optInMethod: string;
  readonly optInEvidence: string | null;
  readonly optOutKeywords: readonly string[];
  readonly helpKeywords: readonly string[];
  readonly helpResponse: string | null;
  readonly messageFrequency: string | null;
  readonly privacyPolicyUrl: string | null;
  readonly privacyPolicyText: string | null;
  readonly termsUrl: string | null;
  readonly messagesContainLinks: boolean;
  readonly messagesContainPhoneNumbers: boolean;
  readonly ageGatedContent: boolean;
  readonly prohibitedContent: boolean;
}

/** Reads a registration from JSON with the .NET field names, rejecting an unknown or missing field. */
export declare function parseCampaignRegistration(json: string): CampaignRegistration;

export declare class TenDlcResult {
  readonly readyToSubmit: boolean;
  readonly findings: readonly DeliverabilityFinding[];
}

/** The offline 10DLC campaign-registration preflight over a rules table. */
export declare class TenDlcPreflight {
  readonly ruleCount: number;
  static loadDefault(): TenDlcPreflight;
  static load(rulesJson: string): TenDlcPreflight;
  check(registration: CampaignRegistration): TenDlcResult;
}

/** Checks a draft with the rules table the package ships. */
export declare function checkTenDlc(registration: CampaignRegistration): TenDlcResult;
