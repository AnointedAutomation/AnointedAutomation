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
