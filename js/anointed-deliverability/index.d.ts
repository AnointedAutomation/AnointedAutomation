// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export declare const DeliverabilitySeverity: {
  readonly None: 0;
  readonly Info: 1;
  readonly Warning: 2;
  readonly Error: 3;
};

export type DeliverabilitySeverityValue = 1 | 2 | 3;

export interface DeliverabilityFindingFields {
  code: string;
  severity: DeliverabilitySeverityValue;
  message: string;
  subject?: string | null;
}

export declare class DeliverabilityFinding {
  constructor(fields: DeliverabilityFindingFields);
  readonly code: string;
  readonly severity: DeliverabilitySeverityValue;
  readonly message: string;
  readonly subject: string | null;
  toString(): string;
}

export interface DnsTxtRecord {
  readonly segments: readonly string[];
  readonly text: string;
}

export interface DnsMxRecord {
  readonly preference: number;
  readonly exchange: string;
}

export interface DnsResolver {
  resolveTxt(name: string, options?: object): Promise<DnsTxtRecord[]>;
  resolveAddresses(name: string, options?: object): Promise<string[]>;
  resolveMx(name: string, options?: object): Promise<DnsMxRecord[]>;
  resolvePtr(address: string, options?: object): Promise<string[]>;
}

export declare function assertDnsResolver<T extends DnsResolver>(resolver: T): T;
