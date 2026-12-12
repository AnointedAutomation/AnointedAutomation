// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
export { DnsResult, DnsStatus } from "./dns.js";
export { createNodeDnsResolver } from "./node-dns-resolver.js";
export { checkSpf, SpfResult } from "./spf.js";
export { checkDkim, DkimCommonSelectors, DkimResult, DkimSelectorResult } from "./dkim.js";
export { checkDmarc, DmarcPolicy, DmarcRecordSource, DmarcResult } from "./dmarc.js";
export { checkUnsubscribe, MessageKind, UnsubscribeResult } from "./unsubscribe.js";
export { checkPtr, PtrIpResult, PtrResult } from "./ptr.js";
export {
  ProviderReadiness,
  ReadinessInput,
  ReadinessReport,
  ReadinessScorer,
  RequirementResult,
  RequirementStatus,
  scoreReadiness,
  SenderProfile,
  SenderVolume,
} from "./readiness.js";
export {
  CampaignRegistration,
  CampaignUseCase,
  checkTenDlc,
  OptInMethod,
  parseCampaignRegistration,
  TenDlcPreflight,
  TenDlcResult,
} from "./tendlc.js";
