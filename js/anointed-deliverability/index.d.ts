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

/** How one sending address's reverse DNS came out. */
export interface PtrIpResultJson {
  ip: string;
  ptrName: string | null;
  forwardConfirmed: boolean;
}

export interface PtrResultJson {
  ips: readonly PtrIpResultJson[];
  findings: readonly DeliverabilityFinding[];
}

/**
 * Checks the reverse DNS of the sending addresses: a PTR name for every address, confirmed by an A or AAAA record that
 * is the address again. The .NET `PtrChecker`.
 */
export declare function checkPtr(sendingIps: string[], resolver: DnsResolver): Promise<PtrResultJson>;

/** The message kind a check reads; `none` is the undetermined value and every check rejects it. */
export declare const MessageKind: {
  readonly None: "none";
  readonly Marketing: "marketing";
  readonly Transactional: "transactional";
};

export interface UnsubscribeResult {
  readonly unsubscribeUris: readonly string[];
  readonly oneClickReady: boolean;
  readonly findings: readonly DeliverabilityFinding[];
}

/** Splits a raw header block into name and value pairs, unfolding folded lines and stopping at the first empty line. */
export declare function parseHeaderBlock(raw: string): Array<[string, string]>;

/** Checks the List-Unsubscribe headers of one sample message offline, per RFC 2369 and RFC 8058. */
export declare function checkUnsubscribeHeaders(
  headers: string | Array<[string, string]>,
  kind: "marketing" | "transactional",
): UnsubscribeResult;

/** How much mail the sender sends a day. `none` is rejected by a sender profile. */
export declare const SenderVolume: {
  readonly None: "none";
  readonly Bulk: "bulk";
  readonly NonBulk: "nonBulk";
};

/** How one readiness requirement came out. */
export declare const RequirementStatus: {
  readonly None: "none";
  readonly Passed: "passed";
  readonly Failed: "failed";
  readonly NotAssessed: "notAssessed";
  readonly NotApplicable: "notApplicable";
};

export interface SenderProfile {
  volume: "bulk" | "nonBulk";
  kind: "marketing" | "transactional";
  /** The spam rate as a percentage of up to four decimal places, or null when it is unknown. */
  spamRatePercent?: string | number | null;
}

export interface ReadinessInput {
  spf: { findings: readonly DeliverabilityFinding[] };
  dkim: { selectors: readonly { found: boolean; revoked: boolean; testMode: boolean; keyType: string | null; keyBits: number | null }[] };
  dmarc: { effectivePolicy: string; findings: readonly DeliverabilityFinding[] };
  unsubscribe?: UnsubscribeResult | null;
  ptr?: { ips: readonly string[]; findings: readonly DeliverabilityFinding[] } | null;
}

export interface RequirementResultJson {
  id: string;
  status: "passed" | "failed" | "notAssessed" | "notApplicable";
  hard: boolean;
  weight: number;
}

export interface ProviderReadiness {
  provider: "gmail" | "yahoo";
  ready: boolean;
  score: number | null;
  requirements: readonly RequirementResultJson[];
  failed: readonly string[];
  notAssessed: readonly string[];
}

export interface ReadinessReport {
  providers: readonly ProviderReadiness[];
  findings: readonly DeliverabilityFinding[];
}

/** Scores both providers against the readiness weight table this package ships. */
export declare function scoreReadiness(input: ReadinessInput, profile: SenderProfile): ReadinessReport;

/** Scores both providers against an alternative requirements table. */
export declare function scoreReadinessWithTable(
  input: ReadinessInput,
  profile: SenderProfile,
  requirementsJson: string,
): ReadinessReport;

/** Reads the readiness weight table this package ships, the .NET `requirements.json` copied byte for byte. */
export declare function readDefaultRequirementsJson(): string;

/** The campaign use case a 10DLC registration declares, written with the .NET member names. */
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

export interface CampaignRegistration {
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

export interface TenDlcResult {
  readyToSubmit: boolean;
  findings: readonly DeliverabilityFinding[];
}

/** Reads a campaign registration from JSON, with camelCase field names and no unknown fields. */
export declare function loadCampaignRegistration(json: string): CampaignRegistration;

/** Checks a 10DLC campaign registration draft against the rules table this package ships. */
export declare function checkTenDlc(
  registration: CampaignRegistration,
  options?: { rulesJson?: string; rules?: object },
): TenDlcResult;

/** Loads and validates a 10DLC rules table from JSON. */
export declare function loadTenDlcRules(rulesJson: string): { parameters: object; rules: readonly object[] };

/** Reads the 10DLC rules table this package ships, the .NET `tendlc-rules.json` copied byte for byte. */
export declare function readDefaultTenDlcRulesJson(): string;

/** The parsed command line `run` reads; `none` is the undetermined command and a run never dispatches it. */
export interface DeliverabilityCliOptions {
  command: "none" | "check" | "headers" | "sms";
  target: string | null;
  selectors: string[];
  discoverSelectors: boolean;
  senderIps: string[];
  profile: "none" | "marketing" | "transactional";
  profileGiven: boolean;
  bulk: boolean;
  /** The rate as the caller wrote it, or null when `--spam-rate` was not given. */
  spamRatePercent: string | null;
  nameservers: string[];
  /** The per-query timeout, or null when `--timeout` was not given. */
  timeoutMs: number | null;
  json: boolean;
  failUnder: number | null;
  help: boolean;
  version: boolean;
}

/** Where a run writes, reads standard input and gets the resolver a `check` run uses. */
export interface DeliverabilityCliIo {
  /** Called with each piece of standard output. Required, so a run never writes to a stream the caller did not name. */
  stdout: (text: string) => void;
  /** Called with each piece of standard error, including the `warning:` line. Required, for the same reason. */
  stderr: (text: string) => void;
  /** The text `headers -` reads, or a function that returns it. */
  stdin?: string | (() => string | Promise<string>);
  /** The resolver, or a function that builds one from the parsed `--nameserver` and `--timeout` values. */
  resolver?: DnsResolver | ((options: DeliverabilityCliOptions) => DnsResolver);
}

/**
 * Runs the `anointed-deliverability` command, the same commands, flags, output and exit codes as the .NET tool.
 *
 * @returns The exit code: 0 passed, 1 failed, 2 invalid arguments.
 */
export declare function run(argv: string[], io: DeliverabilityCliIo): Promise<number>;
