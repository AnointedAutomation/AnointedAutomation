// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { DnsStatus, statusLabel } from "./dns.js";

const TAG_DOC = "https://www.rfc-editor.org/rfc/rfc7489#section-6.3";
const DISCOVERY_DOC = "https://www.rfc-editor.org/rfc/rfc7489#section-6.6.3";
const EXTERNAL_DOC = "https://www.rfc-editor.org/rfc/rfc7489#section-7.1";

const VERSION_TAG = "v";
const VERSION_VALUE = "DMARC1";

/**
 * The policy a DMARC record asks receivers to apply to mail that fails both SPF and DKIM alignment. `none` is the
 * undetermined value and is reported only when DNS gave no usable answer; `missing` means the domain publishes no
 * usable record, and `noneMonitor` is the published `p=none`, which monitors without blocking.
 */
export const DmarcPolicy = Object.freeze({
  None: "none",
  Missing: "missing",
  NoneMonitor: "noneMonitor",
  Quarantine: "quarantine",
  Reject: "reject",
});

/**
 * Where the DMARC record that decided the policy was read. `none` is reported when no record was used.
 */
export const DmarcRecordSource = Object.freeze({
  None: "none",
  Domain: "domain",
  Organizational: "organizational",
});

/**
 * What `checkDmarc` found: the record it used, where it came from, the effective policy the readiness score reads, the
 * published `pct`, `adkim` and `aspf` values, the aggregate and forensic report URIs and the typed findings.
 */
export class DmarcResult {
  /**
   * @param {string} domain The domain that was checked.
   * @param {string|null} record The DMARC record that was used, or null when none was.
   * @param {string} source Where the record was read: `domain`, `organizational` or `none`.
   * @param {string} effectivePolicy The policy that applies to the checked domain.
   * @param {number|null} pct The published `pct` value, or null when the record has none.
   * @param {string|null} adkim The published `adkim` value, `r` or `s`, or null when absent.
   * @param {string|null} aspf The published `aspf` value, `r` or `s`, or null when absent.
   * @param {string[]} rua The aggregate report URIs, in record order.
   * @param {string[]} ruf The forensic report URIs, in record order.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   */
  constructor(domain, record, source, effectivePolicy, tags, reports, findings) {
    this.domain = domain;
    this.record = record;
    this.source = source;
    this.effectivePolicy = effectivePolicy;
    this.pct = tags.pct;
    this.adkim = tags.adkim;
    this.aspf = tags.aspf;
    this.rua = Object.freeze([...reports.rua]);
    this.ruf = Object.freeze([...reports.ruf]);
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * Checks a domain's DMARC publication against RFC 7489: the record at `_dmarc.<domain>`, the fall back to the
 * organizational domain (section 6.6.3), the `v`, `p`, `sp`, `pct`, `adkim`, `aspf`, `rua` and `ruf` tags (section
 * 6.3) and the external reporting destination authorization (section 7.1), and reports the effective policy the
 * readiness score reads. The organizational domain is the caller's registrable domain: this check bundles no Public
 * Suffix List, so the caller says where the organizational domain is. A normal audit outcome, including a missing or
 * broken record, is a finding; only a blank domain, an organizational domain that is not the domain or a subdomain of
 * it, or a missing resolver throws.
 *
 * @param {string} domain The domain to check, for example `mail.example.com`.
 * @param {string} organizationalDomain The registrable domain the caller knows the domain belongs to, for example
 *   `example.com`. It must equal `domain` or be a dot-suffix of it.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every DNS read goes through.
 * @returns {Promise<DmarcResult>} The record, where it was found, the effective policy and the findings.
 * @throws {TypeError} The domain or the organizational domain is blank, the organizational domain is neither the
 *   domain nor one of its dot-suffixes, or the resolver does not answer TXT queries.
 */
export async function checkDmarc(domain, organizationalDomain, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (typeof organizationalDomain !== "string" || organizationalDomain.trim() === "") {
    throw new TypeError("The organizational domain is required.");
  }
  if (resolver === null || typeof resolver !== "object" || typeof resolver.queryTxt !== "function") {
    throw new TypeError("A DNS resolver is required.");
  }

  const checkedDomain = normalizeName(domain);
  const organization = normalizeName(organizationalDomain);
  if (!isSameOrSubdomain(checkedDomain, organization)) {
    throw new TypeError(
      `The organizational domain ${organization} must equal ${checkedDomain} or be one of its dot-suffixes.`,
    );
  }

  return checkCore(checkedDomain, organization, resolver);
}

/**
 * Reads the record at the domain, falls back to the organizational domain, then builds the result.
 *
 * @param {string} domain The normalized domain.
 * @param {string} organizationalDomain The normalized organizational domain.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {Promise<DmarcResult>} The result.
 */
async function checkCore(domain, organizationalDomain, resolver) {
  const report = new DeliverabilityReport();
  const name = `_dmarc.${domain}`;
  const answer = await resolver.queryTxt(name);

  if (answer.status === DnsStatus.timeout || answer.status === DnsStatus.servfail) {
    report.add(dnsError("TXT", name, answer.status));
    return unusable(domain, DmarcPolicy.None, report);
  }

  reportMisplacedRecords(name, answer.records, report);
  const records = selectRecords(answer.records);
  if (records.length > 1) {
    report.add(multipleRecords(name, records));
    return unusable(domain, DmarcPolicy.Missing, report);
  }
  if (records.length === 1) {
    return build(domain, organizationalDomain, records[0], DmarcRecordSource.Domain, false, report, resolver);
  }

  if (domain === organizationalDomain) {
    report.add(missing(domain, null));
    return unusable(domain, DmarcPolicy.Missing, report);
  }

  // RFC 7489 section 6.6.3: no record at the subdomain means the organizational domain's record applies.
  const organizationalName = `_dmarc.${organizationalDomain}`;
  const organizationalAnswer = await resolver.queryTxt(organizationalName);
  if (organizationalAnswer.status === DnsStatus.timeout || organizationalAnswer.status === DnsStatus.servfail) {
    report.add(dnsError("TXT", organizationalName, organizationalAnswer.status));
    return unusable(domain, DmarcPolicy.None, report);
  }

  reportMisplacedRecords(organizationalName, organizationalAnswer.records, report);
  const organizationalRecords = selectRecords(organizationalAnswer.records);
  if (organizationalRecords.length > 1) {
    report.add(multipleRecords(organizationalName, organizationalRecords));
    return unusable(domain, DmarcPolicy.Missing, report);
  }
  if (organizationalRecords.length === 1) {
    return build(
      domain,
      organizationalDomain,
      organizationalRecords[0],
      DmarcRecordSource.Organizational,
      true,
      report,
      resolver,
    );
  }

  report.add(missing(domain, organizationalDomain));
  return unusable(domain, DmarcPolicy.Missing, report);
}

/**
 * Parses the record, checks its report destinations and computes the effective policy.
 *
 * @param {string} domain The normalized domain that was checked.
 * @param {string} organizationalDomain The normalized organizational domain.
 * @param {string} record The DMARC record text.
 * @param {string} source Where the record was read.
 * @param {boolean} useSubdomainPolicy True when the record is the organizational one that covers a subdomain.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {Promise<DmarcResult>} The result.
 */
async function build(domain, organizationalDomain, record, source, useSubdomainPolicy, report, resolver) {
  // The record belongs to the domain that published it: a subdomain falls back to the organizational record, and
  // RFC 7489 section 7.1 names the publishing domain, not the checked one, in the authorization query.
  const publishingDomain = source === DmarcRecordSource.Organizational ? organizationalDomain : domain;
  const parsed = parse(publishingDomain, record, report);

  await checkAuthorization(publishingDomain, organizationalDomain, parsed.rua, "rua", report, resolver);
  await checkAuthorization(publishingDomain, organizationalDomain, parsed.ruf, "ruf", report, resolver);

  reportPolicyFindings(parsed, publishingDomain, record, report);

  return new DmarcResult(
    domain,
    record,
    source,
    effectivePolicy(parsed, useSubdomainPolicy),
    { pct: parsed.pct, adkim: parsed.adkim, aspf: parsed.aspf },
    { rua: parsed.rua, ruf: parsed.ruf },
    report.findings,
  );
}

/**
 * Tells whether the parsed record names a usable policy.
 *
 * @param {object} parsed The parsed tags.
 * @returns {boolean} True when a valid p tag was read.
 */
function hasPublishedPolicy(parsed) {
  return parsed.hasPolicy && parsed.policy !== null;
}

/**
 * Computes the policy that applies to the checked domain.
 *
 * @param {object} parsed The parsed tags.
 * @param {boolean} useSubdomainPolicy True when the organizational record covers a subdomain.
 * @returns {string} The effective policy.
 */
function effectivePolicy(parsed, useSubdomainPolicy) {
  if (!hasPublishedPolicy(parsed)) {
    return DmarcPolicy.Missing;
  }
  if (useSubdomainPolicy && parsed.subdomainPolicy !== null) {
    return toPolicy(parsed.subdomainPolicy);
  }
  return toPolicy(parsed.policy);
}

/**
 * Reports the policy, rua and pct findings of one record, in the order the findings are listed.
 *
 * @param {object} parsed The parsed tags.
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} record The record text.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportPolicyFindings(parsed, publishingDomain, record, report) {
  reportPolicyStrength(parsed, publishingDomain, report);
  reportSubdomainWeakness(parsed, publishingDomain, report);
  reportMissingRua(parsed, publishingDomain, record, report);
  reportPartialPct(parsed, publishingDomain, report);
}

/**
 * Reports a published p=none policy.
 *
 * @param {object} parsed The parsed tags.
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportPolicyStrength(parsed, publishingDomain, report) {
  if (!hasPublishedPolicy(parsed) || parsed.policy !== "none") {
    return;
  }
  report.add(
    finding(
      "dmarc.policy-none",
      DeliverabilitySeverity.Info,
      `The DMARC record at ${publishingDomain} asks receivers to take no action on a failed message (p=none), which meets the Gmail and Yahoo minimum for bulk senders; quarantine or reject protects the domain.`,
      "p=none",
      TAG_DOC,
    ),
  );
}

/**
 * Reports a subdomain policy weaker than the domain policy.
 *
 * @param {object} parsed The parsed tags.
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportSubdomainWeakness(parsed, publishingDomain, report) {
  const published = parsed.policy;
  const subdomain = parsed.subdomainPolicy;
  if (!hasPublishedPolicy(parsed) || subdomain === null) {
    return;
  }
  if (strength(subdomain) >= strength(published)) {
    return;
  }
  report.add(
    finding(
      "dmarc.subdomain-weaker",
      DeliverabilitySeverity.Info,
      `The DMARC record at ${publishingDomain} asks for ${published} on the domain but only ${subdomain} on its subdomains, so a subdomain is easier to spoof than the domain itself.`,
      `p=${published} sp=${subdomain}`,
      TAG_DOC,
    ),
  );
}

/**
 * Reports a record that names no aggregate report address.
 *
 * @param {object} parsed The parsed tags.
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} record The record text.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportMissingRua(parsed, publishingDomain, record, report) {
  if (parsed.ruaPresent) {
    return;
  }
  report.add(
    finding(
      "dmarc.no-rua",
      DeliverabilitySeverity.Warning,
      `The DMARC record at ${publishingDomain} names no rua, so receivers send no aggregate reports and the domain owner cannot see who sends as it.`,
      record,
      TAG_DOC,
    ),
  );
}

/**
 * Reports a pct value below 100.
 *
 * @param {object} parsed The parsed tags.
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportPartialPct(parsed, publishingDomain, report) {
  if (parsed.pct === null || parsed.pct >= 100) {
    return;
  }
  report.add(
    finding(
      "dmarc.pct-partial",
      DeliverabilitySeverity.Warning,
      `The DMARC record at ${publishingDomain} applies its policy to ${parsed.pct} percent of messages, so the other ${100 - parsed.pct} percent is monitored only.`,
      `pct=${parsed.pct}`,
      TAG_DOC,
    ),
  );
}

/**
 * Reads the tags of one record and reports the tag-level problems.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} record The record text.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {object} The parsed tags and whether they name a usable policy.
 */
function parse(publishingDomain, record, report) {
  const parsed = createParsedRecord();
  const tags = parseTags(publishingDomain, record, report);

  const policyIndex = findPolicyIndex(tags);
  parsed.hasPolicy = validatePolicyTag(publishingDomain, record, tags, policyIndex, parsed, report);

  for (let i = 1; i < tags.length; i++) {
    applyTag(publishingDomain, tags[i], parsed, report);
  }

  return parsed;
}

/**
 * Creates the parsed record holder with every tag unset.
 *
 * @returns {object} The empty parsed record.
 */
function createParsedRecord() {
  return {
    policy: null,
    subdomainPolicy: null,
    pct: null,
    adkim: null,
    aspf: null,
    rua: [],
    ruf: [],
    ruaPresent: false,
    hasPolicy: false,
  };
}

/**
 * Splits a record into tags and reports a part that is not tag=value.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} record The record text.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {object[]} The tags, each with `name`, `value` and `raw`.
 */
function parseTags(publishingDomain, record, report) {
  const tags = [];
  for (const segment of tagSegments(record)) {
    const tag = splitTag(segment);
    if (tag === null) {
      report.add(
        finding(
          "dmarc.syntax",
          DeliverabilitySeverity.Error,
          `The DMARC record at ${publishingDomain} has a part that is not tag=value: ${segment}.`,
          segment,
          TAG_DOC,
        ),
      );
      continue;
    }
    tags.push({ name: tag.name, value: tag.value, raw: segment });
  }
  return tags;
}

/**
 * Finds the first p tag in record order.
 *
 * @param {object[]} tags The tags.
 * @returns {number} The index of the p tag, or -1 when there is none.
 */
function findPolicyIndex(tags) {
  for (let i = 0; i < tags.length; i++) {
    if (tags[i].name.toLowerCase() === "p") {
      return i;
    }
  }
  return -1;
}

/**
 * Validates the p tag and reports what is wrong with it.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} record The record text.
 * @param {object[]} tags The tags.
 * @param {number} policyIndex The index of the p tag.
 * @param {object} parsed The parsed record that receives a valid policy.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @returns {boolean} True when the p tag is valid.
 */
function validatePolicyTag(publishingDomain, record, tags, policyIndex, parsed, report) {
  if (policyIndex < 0) {
    report.add(
      finding(
        "dmarc.policy-invalid",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} has no p tag, and RFC 7489 requires one that names the policy.`,
        record,
        TAG_DOC,
      ),
    );
    return false;
  }
  if (policyIndex !== 1) {
    report.add(
      finding(
        "dmarc.syntax",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} does not put the p tag second, which the RFC 7489 section 6.3 grammar requires.`,
        tags[policyIndex].raw,
        TAG_DOC,
      ),
    );
    return false;
  }
  const policy = policyName(tags[policyIndex].value);
  if (policy === null) {
    report.add(
      finding(
        "dmarc.policy-invalid",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} sets p=${tags[policyIndex].value}, which is not none, quarantine or reject.`,
        tags[policyIndex].raw,
        TAG_DOC,
      ),
    );
    return false;
  }
  parsed.policy = policy;
  return true;
}

/**
 * Applies one non-version tag to the parsed record.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {object} tag The tag.
 * @param {object} parsed The parsed record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function applyTag(publishingDomain, tag, parsed, report) {
  const name = tag.name.toLowerCase();
  if (name === "p") {
    return;
  }
  if (name === "sp") {
    applySubdomainPolicy(publishingDomain, tag, parsed, report);
    return;
  }
  if (name === "pct") {
    applyPct(publishingDomain, tag, parsed, report);
    return;
  }
  if (name === "adkim" || name === "aspf") {
    applyAlignment(publishingDomain, name, tag, parsed, report);
    return;
  }
  if (name === "rua") {
    parsed.ruaPresent = true;
    addReportUris(publishingDomain, "rua", tag.value, parsed.rua, report);
    return;
  }
  if (name === "ruf") {
    addReportUris(publishingDomain, "ruf", tag.value, parsed.ruf, report);
  }
}

/**
 * Applies an sp tag and reports an invalid policy name.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {object} tag The tag.
 * @param {object} parsed The parsed record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function applySubdomainPolicy(publishingDomain, tag, parsed, report) {
  const subdomain = policyName(tag.value);
  if (subdomain === null) {
    report.add(
      finding(
        "dmarc.policy-invalid",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} sets sp=${tag.value}, which is not none, quarantine or reject.`,
        tag.raw,
        TAG_DOC,
      ),
    );
    return;
  }
  parsed.subdomainPolicy = subdomain;
}

/**
 * Applies a pct tag and reports a value outside 0 to 100.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {object} tag The tag.
 * @param {object} parsed The parsed record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function applyPct(publishingDomain, tag, parsed, report) {
  const pct = /^[0-9]+$/.test(tag.value) ? Number.parseInt(tag.value, 10) : Number.NaN;
  if (Number.isNaN(pct) || pct < 0 || pct > 100) {
    report.add(
      finding(
        "dmarc.syntax",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} sets pct=${tag.value}, which is not a whole number from 0 to 100.`,
        tag.raw,
        TAG_DOC,
      ),
    );
    return;
  }
  parsed.pct = pct;
}

/**
 * Applies an adkim or aspf tag and reports an invalid alignment mode.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} name The lower-cased tag name, `adkim` or `aspf`.
 * @param {object} tag The tag.
 * @param {object} parsed The parsed record.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function applyAlignment(publishingDomain, name, tag, parsed, report) {
  const alignment = alignmentOf(tag.value);
  if (alignment === null) {
    report.add(
      finding(
        "dmarc.alignment-invalid",
        DeliverabilitySeverity.Error,
        `The DMARC record at ${publishingDomain} sets ${name}=${tag.value}, which is neither r (relaxed) nor s (strict).`,
        tag.raw,
        TAG_DOC,
      ),
    );
    return;
  }
  if (name === "adkim") {
    parsed.adkim = alignment;
  } else {
    parsed.aspf = alignment;
  }
}

/**
 * Splits one `rua` or `ruf` value into URIs and reports a scheme that cannot receive a report.
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} tagName The tag name, `rua` or `ruf`.
 * @param {string} value The tag value.
 * @param {string[]} target The list the URIs go into.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function addReportUris(publishingDomain, tagName, value, target, report) {
  for (const entry of value.split(",")) {
    const trimmed = entry.trim();
    if (trimmed.length === 0) {
      continue;
    }

    // A trailing !size sets the report size limit (RFC 7489 section 6.3); the URI itself is what matters here.
    const bang = trimmed.indexOf("!");
    const uri = bang >= 0 ? trimmed.slice(0, bang).trim() : trimmed;
    if (uri.length === 0) {
      continue;
    }

    target.push(uri);
    const scheme = schemeOf(uri);
    if (scheme === null || (scheme.toLowerCase() !== "mailto" && scheme.toLowerCase() !== "https")) {
      report.add(
        finding(
          "dmarc.report-uri-scheme",
          DeliverabilitySeverity.Error,
          `The ${tagName} URI ${uri} at ${publishingDomain} does not use mailto or https, so receivers cannot send a report to it.`,
          uri,
          TAG_DOC,
        ),
      );
    }
  }
}

/**
 * Checks that every external `mailto` destination authorizes the domain, by reading the
 * `<domain>._report._dmarc.<target>` TXT record (RFC 7489 section 7.1).
 *
 * @param {string} publishingDomain The domain that publishes the record.
 * @param {string} organizationalDomain The organizational domain, whose addresses need no authorization.
 * @param {string[]} uris The report URIs of one tag.
 * @param {string} tagName The tag name, `rua` or `ruf`.
 * @param {DeliverabilityReport} report The report the findings go into.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {Promise<void>} A promise that ends when every destination is checked.
 */
async function checkAuthorization(publishingDomain, organizationalDomain, uris, tagName, report, resolver) {
  for (const uri of uris) {
    const scheme = schemeOf(uri);
    if (scheme === null || scheme.toLowerCase() !== "mailto") {
      continue;
    }

    const target = mailtoDomain(uri);
    if (target === null) {
      report.add(
        finding(
          "dmarc.syntax",
          DeliverabilitySeverity.Error,
          `The ${tagName} URI ${uri} at ${publishingDomain} names no destination domain.`,
          uri,
          TAG_DOC,
        ),
      );
      continue;
    }
    if (isSameOrSubdomain(target, organizationalDomain)) {
      continue;
    }

    const authorizationName = `${publishingDomain}._report._dmarc.${target}`;
    const answer = await resolver.queryTxt(authorizationName);
    if (answer.status === DnsStatus.timeout || answer.status === DnsStatus.servfail) {
      report.add(dnsError("TXT", authorizationName, answer.status));
      continue;
    }
    if (answer.status === DnsStatus.ok && hasVersionRecord(answer.records)) {
      continue;
    }

    report.add(
      finding(
        "dmarc.report-uri-unauthorized",
        DeliverabilitySeverity.Warning,
        `The ${tagName} URI ${uri} at ${publishingDomain} sends reports to ${target}, which publishes no v=DMARC1 TXT record at ${authorizationName} to authorize them.`,
        uri,
        EXTERNAL_DOC,
      ),
    );
  }
}

/**
 * Keeps the TXT records that carry a `v=DMARC1` tag, trimmed, in answer order.
 *
 * @param {readonly string[]} records The TXT records of one name.
 * @returns {string[]} The DMARC records.
 */
function selectRecords(records) {
  const dmarc = [];
  for (const record of records) {
    const trimmed = record.trim();
    if (isDmarcRecord(trimmed)) {
      dmarc.push(trimmed);
    }
  }
  return dmarc;
}

/**
 * Reports a TXT record that carries `v=DMARC1` outside the first tag position. Discovery discards such a record
 * (RFC 7489 section 6.6.3), so it never decides the policy, but the order is still the publisher's mistake and the
 * record is reported as `dmarc.syntax`.
 *
 * @param {string} name The name that was queried.
 * @param {readonly string[]} records The TXT records of that name.
 * @param {DeliverabilityReport} report The report the findings go into.
 */
function reportMisplacedRecords(name, records, report) {
  for (const record of records) {
    const trimmed = record.trim();
    if (trimmed.length === 0 || isDmarcRecord(trimmed)) {
      continue;
    }
    if (!carriesVersionTag(trimmed)) {
      continue;
    }
    report.add(
      finding(
        "dmarc.syntax",
        DeliverabilitySeverity.Error,
        `The TXT record at ${name} carries v=DMARC1 but not as its first tag, so receivers discard it as a DMARC record.`,
        trimmed,
        TAG_DOC,
      ),
    );
  }
}

/**
 * Tells whether a TXT record carries the `v=DMARC1` tag in any position.
 *
 * @param {string} record The TXT record, trimmed.
 * @returns {boolean} True when one part is the version tag.
 */
/**
 * Splits a record on semicolons into its non-empty trimmed tag segments.
 *
 * @param {string} record The record text.
 * @returns {string[]} The tag segments in record order.
 */
function tagSegments(record) {
  const segments = [];
  for (const part of record.split(";")) {
    const segment = part.trim();
    if (segment.length > 0) {
      segments.push(segment);
    }
  }
  return segments;
}

/**
 * Splits one tag segment into its trimmed name and value.
 *
 * @param {string} segment The trimmed tag segment.
 * @returns {{name: string, value: string}|null} The tag parts, or null when the segment is not tag=value.
 */
function splitTag(segment) {
  const equals = segment.indexOf("=");
  if (equals <= 0) {
    return null;
  }
  return {
    name: segment.slice(0, equals).trim(),
    value: segment.slice(equals + 1).trim(),
  };
}

function carriesVersionTag(record) {
  for (const segment of tagSegments(record)) {
    const tag = splitTag(segment);
    if (tag === null) {
      continue;
    }
    if (tag.name.toLowerCase() === VERSION_TAG && tag.value === VERSION_VALUE) {
      return true;
    }
  }
  return false;
}

/**
 * Tells whether a TXT record is a DMARC record: its first tag is `v=DMARC1` (RFC 7489 section 6.6.3 step 3 discards a
 * record that does not begin with it), with the tag name compared ignoring case and the value exactly as section 6.4
 * requires.
 *
 * @param {string} record The TXT record.
 * @returns {boolean} True when the record begins with the version tag.
 */
function isDmarcRecord(record) {
  const segments = tagSegments(record);
  if (segments.length === 0) {
    return false;
  }
  const tag = splitTag(segments[0]);
  if (tag === null) {
    return false;
  }
  return tag.name.toLowerCase() === VERSION_TAG && tag.value === VERSION_VALUE;
}

/**
 * Tells whether an authorization answer carries the version tag, which is all RFC 7489 section 7.1 requires of the
 * record.
 *
 * @param {readonly string[]} records The TXT records of the authorization name.
 * @returns {boolean} True when one record starts with `v=DMARC1`.
 */
function hasVersionRecord(records) {
  return records.some((record) => isDmarcRecord(record.trim()));
}

/**
 * Normalizes a DNS name: trimmed, one trailing dot removed, lower case.
 *
 * @param {string} name The name.
 * @returns {string} The normalized name.
 */
function normalizeName(name) {
  let trimmed = name.trim();
  if (trimmed.endsWith(".")) {
    trimmed = trimmed.slice(0, -1);
  }
  return trimmed.toLowerCase();
}

/**
 * Tells whether a name is a domain or one of its subdomains.
 *
 * @param {string} name The normalized name.
 * @param {string} parent The normalized parent domain.
 * @returns {boolean} True when the name equals the parent or ends with a dot and the parent.
 */
function isSameOrSubdomain(name, parent) {
  const lowerName = name.toLowerCase();
  const lowerParent = parent.toLowerCase();
  return lowerName === lowerParent || lowerName.endsWith(`.${lowerParent}`);
}

/**
 * Takes the lower-cased policy name of a valid `p` or `sp` value.
 *
 * @param {string} value The tag value.
 * @returns {string|null} `none`, `quarantine` or `reject`, or null when the value names no policy.
 */
function policyName(value) {
  const lower = value.toLowerCase();
  if (lower === "none" || lower === "quarantine" || lower === "reject") {
    return lower;
  }
  return null;
}

/**
 * Takes the alignment mode of an `adkim` or `aspf` value.
 *
 * @param {string} value The tag value.
 * @returns {string|null} `r` or `s`, or null when the value is neither.
 */
function alignmentOf(value) {
  if (value.length !== 1) {
    return null;
  }
  const mode = value.toLowerCase();
  return mode === "r" || mode === "s" ? mode : null;
}

/**
 * Takes the scheme of a URI, or null when it has none.
 *
 * @param {string} uri The URI.
 * @returns {string|null} The text before the first colon, or null.
 */
function schemeOf(uri) {
  const colon = uri.indexOf(":");
  if (colon <= 0) {
    return null;
  }
  return uri.slice(0, colon);
}

/**
 * Takes the destination domain of a `mailto` URI.
 *
 * @param {string} uri The URI.
 * @returns {string|null} The lower-cased domain after the last at sign, or null when the URI names none.
 */
function mailtoDomain(uri) {
  const colon = uri.indexOf(":");
  if (colon < 0) {
    return null;
  }
  let rest = uri.slice(colon + 1);
  const query = rest.indexOf("?");
  if (query >= 0) {
    rest = rest.slice(0, query);
  }
  const fragment = rest.indexOf("#");
  if (fragment >= 0) {
    rest = rest.slice(0, fragment);
  }
  const at = rest.lastIndexOf("@");
  if (at < 0 || at === rest.length - 1) {
    return null;
  }
  const target = rest.slice(at + 1).trim().replace(/\.+$/, "");
  if (target.length === 0) {
    return null;
  }
  return target.toLowerCase();
}

/**
 * Maps a policy name to the reported policy.
 *
 * @param {string} name The policy name.
 * @returns {string} The policy.
 */
function toPolicy(name) {
  if (name === "none") {
    return DmarcPolicy.NoneMonitor;
  }
  if (name === "quarantine") {
    return DmarcPolicy.Quarantine;
  }
  return DmarcPolicy.Reject;
}

/**
 * Ranks a policy from weakest to strongest: none, quarantine, reject.
 *
 * @param {string} name The policy name.
 * @returns {number} 0, 1 or 2.
 */
function strength(name) {
  if (name === "none") {
    return 0;
  }
  if (name === "quarantine") {
    return 1;
  }
  return 2;
}

/**
 * Builds a finding.
 *
 * @param {string} code The stable dotted code.
 * @param {"info"|"warning"|"error"} severity How much it matters.
 * @param {string} message The explanation.
 * @param {string} evidence The record, tag or name it is about.
 * @param {string} docUrl The RFC 7489 section that explains the rule.
 * @returns {DeliverabilityFinding} The finding.
 */
function finding(code, severity, message, evidence, docUrl) {
  return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
}

/**
 * Builds the finding for a domain with no DMARC record anywhere it was looked for.
 *
 * @param {string} domain The domain with no record.
 * @param {string|null} organizationalDomain The organizational domain that was tried, or null when it was not.
 * @returns {DeliverabilityFinding} The error finding.
 */
function missing(domain, organizationalDomain) {
  if (organizationalDomain === null) {
    return finding(
      "dmarc.missing",
      DeliverabilitySeverity.Error,
      `The domain ${domain} publishes no DMARC record, so receivers have no policy for it and its subdomains.`,
      `no v=DMARC1 TXT record at _dmarc.${domain}`,
      DISCOVERY_DOC,
    );
  }
  return finding(
    "dmarc.missing",
    DeliverabilitySeverity.Error,
    `The domain ${domain} and its organizational domain ${organizationalDomain} publish no DMARC record, so receivers have no policy for it.`,
    `no v=DMARC1 TXT record at _dmarc.${domain} or _dmarc.${organizationalDomain}`,
    DISCOVERY_DOC,
  );
}

/**
 * Builds the finding for a name that publishes more than one DMARC record.
 *
 * @param {string} name The name that holds the records.
 * @param {string[]} records The DMARC records found.
 * @returns {DeliverabilityFinding} The error finding.
 */
function multipleRecords(name, records) {
  return finding(
    "dmarc.multiple-records",
    DeliverabilitySeverity.Error,
    `The name ${name} publishes ${records.length} DMARC records, and RFC 7489 allows one, so receivers treat the domain as having none.`,
    [...records].sort().join(" | "),
    DISCOVERY_DOC,
  );
}

/**
 * Builds the finding for a DNS answer that leaves the policy undetermined.
 *
 * @param {string} type The record type queried.
 * @param {string} name The name queried.
 * @param {string} status The answer status.
 * @returns {DeliverabilityFinding} The warning finding.
 */
function dnsError(type, name, status) {
  return finding(
    "dmarc.dns-error",
    DeliverabilitySeverity.Warning,
    `The DNS ${type} query for ${name} returned ${statusLabel(status)}, so the DMARC policy is undetermined.`,
    `${type} ${name} returned ${statusLabel(status)}`,
    DISCOVERY_DOC,
  );
}

/**
 * Builds a result for a record that could not be used.
 *
 * @param {string} domain The checked domain.
 * @param {string} policy The policy to report.
 * @param {DeliverabilityReport} report The report whose findings the result carries.
 * @returns {DmarcResult} The result.
 */
function unusable(domain, policy, report) {
  return new DmarcResult(
    domain,
    null,
    DmarcRecordSource.None,
    policy,
    { pct: null, adkim: null, aspf: null },
    { rua: [], ruf: [] },
    report.findings,
  );
}
