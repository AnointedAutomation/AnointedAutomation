// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
export { DnsResult, DnsStatus } from "./dns.js";
export { createNodeDnsResolver } from "./node-dns-resolver.js";
export { checkSpf, SpfResult } from "./spf.js";
export { checkDkim, DkimCommonSelectors, DkimResult, DkimSelectorResult } from "./dkim.js";
export { checkDmarc, DmarcPolicy, DmarcRecordSource, DmarcResult } from "./dmarc.js";
export { checkPtr } from "./ptr.js";
export { checkUnsubscribeHeaders, MessageKind, parseHeaderBlock } from "./unsubscribe.js";
export {
  readDefaultRequirementsJson,
  RequirementStatus,
  scoreReadiness,
  scoreReadinessWithTable,
  SenderVolume,
} from "./readiness.js";
export {
  CampaignUseCase,
  checkTenDlc,
  loadCampaignRegistration,
  loadTenDlcRules,
  OptInMethod,
  readDefaultTenDlcRulesJson,
} from "./tendlc.js";
export { run } from "./cli.js";
