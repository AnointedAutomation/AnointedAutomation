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
