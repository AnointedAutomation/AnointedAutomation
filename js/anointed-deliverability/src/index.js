// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

export { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
export { DnsResult, DnsStatus } from "./dns.js";
export { Docs } from "./docs.js";
export { checkSpf, normalizeName, spfRecords } from "./spf.js";
export { checkDkim, rsaKeyBits } from "./dkim.js";
export { checkDmarc } from "./dmarc.js";
export { checkUnsubscribe } from "./unsubscribe.js";
export { checkBulk } from "./bulk.js";
export { checkCampaign, campaignRules, MINIMUM_DESCRIPTION_LENGTH, MINIMUM_SAMPLE_MESSAGES, MINIMUM_OPT_IN_LENGTH } from "./campaign.js";
export { audit, DeliverabilityAuditResult } from "./audit.js";
export { createNodeResolver } from "./resolver-node.js";
export { createCachingResolver } from "./cache.js";
export { FINDING_CODES } from "./codes.js";
