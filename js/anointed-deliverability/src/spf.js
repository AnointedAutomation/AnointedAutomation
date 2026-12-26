// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { DnsStatus, statusLabel } from "./dns.js";

const VERSION = "v=spf1";
const MAX_LOOKUPS = 10;
const MAX_VOID_LOOKUPS = 2;
const MAX_TRAVERSAL_LOOKUPS = 50;
const MAX_MX_HOSTS = 10;
const MAX_RANGES = 500;
const MAX_RECORD_BYTES = 450;
const DOC = "https://www.rfc-editor.org/rfc/rfc7208#section-";

/**
 * What `checkSpf` found: the record it read, the RFC 7208 lookup and void counts, the path those lookups took, the
 * flattened authorized ranges and the typed findings. Every list is a frozen copy, so the answer never changes after
 * the check returns.
 */
export class SpfResult {
  /**
   * @param {string} domain The domain that was checked.
   * @param {string|null} record The SPF record that was read, or null when the domain has none or several.
   * @param {number} lookupCount How many RFC 7208 lookups the tree needs.
   * @param {number} voidLookupCount How many of those lookups came back NXDOMAIN or NODATA.
   * @param {string[]} lookupPath Each lookup in the order it was counted, for example `include:_spf.example.net`.
   * @param {string[]} authorizedRanges The IPv4 and IPv6 ranges the tree authorizes, sorted and deduplicated.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   */
  constructor(domain, record, lookupCount, voidLookupCount, lookupPath, authorizedRanges, findings) {
    this.domain = domain;
    this.record = record;
    this.lookupCount = lookupCount;
    this.voidLookupCount = voidLookupCount;
    this.lookupPath = Object.freeze([...lookupPath]);
    this.authorizedRanges = Object.freeze([...authorizedRanges]);
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * Checks a domain's SPF publication against RFC 7208: that a record exists and is alone, that every token is valid,
 * that the tree of `include` and `redirect` terms stays inside the 10-lookup and 2-void-lookup limits, that it has no
 * loop, and that the record that decides the policy gives receivers a usable verdict. That record is the checked
 * domain's own record and, when a `redirect` is followed, the record it names, because a `redirect` target replaces
 * the root's verdict (RFC 7208 section 6.1); an `include` never does. It also flattens the tree to the IPv4 and IPv6
 * ranges it authorizes. A normal audit outcome, including a missing or broken record, is a finding; only a blank
 * domain or a missing resolver throws.
 *
 * @param {string} domain The domain, for example `example.com`.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every DNS read goes through.
 * @returns {Promise<SpfResult>} The record, the counts, the authorized ranges and the findings.
 * @throws {TypeError} The domain is blank, or the resolver does not answer TXT queries.
 */
export async function checkSpf(domain, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (resolver === null || typeof resolver !== "object" || typeof resolver.queryTxt !== "function") {
    throw new TypeError("A DNS resolver is required.");
  }
  return checkCore(normalizeName(domain), resolver);
}

/**
 * Reads the record and walks it.
 *
 * @param {string} domain The normalized domain.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {Promise<SpfResult>} The result.
 */
async function checkCore(domain, resolver) {
  const answer = await resolver.queryTxt(domain);
  if (answer.status !== DnsStatus.ok) {
    const report = new DeliverabilityReport();
    if (answer.status === DnsStatus.timeout || answer.status === DnsStatus.servfail) {
      report.add(dnsError("TXT", domain, answer.status));
    } else {
      report.add(missing(domain));
    }
    return new SpfResult(domain, null, 0, 0, [], [], report.findings);
  }

  const records = selectRecords(answer.records);
  if (records.length === 1) {
    const walker = new SpfWalker(resolver);
    await walker.walk(domain, records[0], [domain], true);
    return walker.build(domain, records[0]);
  }

  const one = new DeliverabilityReport();
  if (records.length === 0) {
    one.add(missing(domain));
  } else {
    one.add(multipleRecords(domain, records));
  }
  return new SpfResult(domain, null, 0, 0, [], [], one.findings);
}

/**
 * Keeps the TXT records that are SPF records, trimmed, in answer order.
 *
 * @param {readonly string[]} records The TXT records of one name.
 * @returns {string[]} The SPF records.
 */
function selectRecords(records) {
  const spf = [];
  for (const record of records) {
    const trimmed = record.trim();
    if (isVersion(trimmed)) {
      spf.push(trimmed);
    }
  }
  return spf;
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
 * Builds a finding whose documentation is a section of RFC 7208.
 *
 * @param {string} code The stable dotted code.
 * @param {"info"|"warning"|"error"} severity How much it matters.
 * @param {string} message The explanation.
 * @param {string} evidence The record, token or name it is about.
 * @param {string} section The RFC 7208 section number.
 * @returns {DeliverabilityFinding} The finding.
 */
function finding(code, severity, message, evidence, section) {
  return new DeliverabilityFinding(code, severity, message, evidence, DOC + section);
}

/**
 * Builds the finding for a domain that publishes no SPF record.
 *
 * @param {string} domain The domain with no record.
 * @returns {DeliverabilityFinding} The error finding.
 */
function missing(domain) {
  return finding(
    "spf.missing",
    DeliverabilitySeverity.Error,
    `The domain ${domain} publishes no SPF record, so receivers cannot check which hosts may send as it.`,
    `no ${VERSION} TXT record at ${domain}`,
    "4.5",
  );
}

/**
 * Builds the finding for a domain that publishes more than one SPF record.
 *
 * @param {string} domain The domain with several records.
 * @param {string[]} records The SPF records found.
 * @returns {DeliverabilityFinding} The error finding.
 */
function multipleRecords(domain, records) {
  return finding(
    "spf.multiple-records",
    DeliverabilitySeverity.Error,
    `The domain ${domain} publishes ${records.length} SPF records, and RFC 7208 allows one, so receivers return permerror.`,
    [...records].sort().join(" | "),
    "4.5",
  );
}

/**
 * Builds the finding for a DNS answer that stops a branch of the tree.
 *
 * @param {string} type The record type queried.
 * @param {string} name The name queried.
 * @param {string} status The answer status.
 * @returns {DeliverabilityFinding} The warning finding.
 */
function dnsError(type, name, status) {
  return finding(
    "spf.dns-error",
    DeliverabilitySeverity.Warning,
    `The DNS ${type} query for ${name} returned ${statusLabel(status)}, so that branch of the SPF tree is not followed.`,
    `${type} ${name} returned ${statusLabel(status)}`,
    "4.4",
  );
}

/**
 * Walks one tree and collects its counts, ranges and findings.
 */
class SpfWalker {
  #resolver;

  #findings = new DeliverabilityReport();

  #lookupPath = [];

  #ranges = new Set();

  #lookupCount = 0;

  #voidCount = 0;

  #capped = false;

  /**
   * @param {import("./dns.js").DnsResolver} resolver The resolver every read goes through.
   */
  constructor(resolver) {
    this.#resolver = resolver;
  }

  /**
   * Builds the result once the tree has been walked.
   *
   * @param {string} domain The domain that was checked.
   * @param {string} record The record that was read.
   * @returns {SpfResult} The result, with every finding sorted.
   */
  build(domain, record) {
    const ranges = [];
    for (const range of [...this.#ranges].sort()) {
      if (ranges.length === MAX_RANGES) {
        this.#findings.add(
          finding(
            "spf.ranges-truncated",
            DeliverabilitySeverity.Info,
            `The SPF tree for ${domain} authorizes more than ${MAX_RANGES} address ranges, so the list stops at ${MAX_RANGES}.`,
            `${MAX_RANGES} ranges`,
            "5.6",
          ),
        );
        break;
      }
      ranges.push(range);
    }

    if (this.#lookupCount > MAX_LOOKUPS) {
      this.#findings.add(
        finding(
          "spf.too-many-lookups",
          DeliverabilitySeverity.Error,
          `The SPF tree for ${domain} needs ${this.#lookupCount} DNS lookups, over the RFC 7208 limit of ${MAX_LOOKUPS}, so receivers return permerror.`,
          `${this.#lookupCount} lookups: ${this.#lookupPath.join(", ")}`,
          "4.6.4",
        ),
      );
    }
    if (this.#voidCount > MAX_VOID_LOOKUPS) {
      this.#findings.add(
        finding(
          "spf.too-many-void-lookups",
          DeliverabilitySeverity.Error,
          `The SPF tree for ${domain} has ${this.#voidCount} void lookups, over the RFC 7208 limit of ${MAX_VOID_LOOKUPS}.`,
          `${this.#voidCount} void lookups`,
          "4.6.4",
        ),
      );
    }
    if (this.#capped) {
      this.#findings.add(
        finding(
          "spf.lookup-traversal-capped",
          DeliverabilitySeverity.Info,
          `The SPF tree for ${domain} was not followed past ${MAX_TRAVERSAL_LOOKUPS} lookups, so the counts and the ranges are a lower bound.`,
          `${MAX_TRAVERSAL_LOOKUPS} lookups`,
          "4.6.4",
        ),
      );
    }

    return new SpfResult(
      domain,
      record,
      this.#lookupCount,
      this.#voidCount,
      this.#lookupPath,
      ranges,
      this.#findings.findings,
    );
  }

  /**
   * Walks one record, then follows its includes and redirect.
   *
   * @param {string} domain The domain that publishes the record.
   * @param {string} record The record text.
   * @param {string[]} path The domains on the current include and redirect path, including this one.
   * @param {boolean} isPolicyRecord True for the record that decides the policy: the checked domain's own record and
   *   any record reached by a redirect, because a redirect target replaces the root's verdict (RFC 7208 section 6.1).
   * @returns {Promise<void>} A promise that ends when the branch is walked.
   */
  async walk(domain, record, path, isPolicyRecord) {
    const parsed = parseRecord(record);
    this.#recordPrelude(domain, record, parsed);

    const state = { hasAll: false, allQualifier: "+" };
    for (const term of parsed.terms) {
      const result = await this.#dispatchTerm(term, domain, path, isPolicyRecord, state);
      if (result === "return") {
        return;
      }
    }

    await this.#finalizeWalk(domain, record, parsed, state, isPolicyRecord, path);
  }

  /**
   * Records the findings that come before the terms are followed.
   *
   * @param {string} domain The domain that publishes the record.
   * @param {string} record The record text.
   * @param {object} parsed The parsed record.
   */
  #recordPrelude(domain, record, parsed) {
    if (record.length > MAX_RECORD_BYTES) {
      this.#findings.add(
        finding(
          "spf.record-large",
          DeliverabilitySeverity.Info,
          `The SPF record at ${domain} is ${record.length} bytes, over 450, so it can exceed a UDP answer and need a TCP retry.`,
          record,
          "3.4",
        ),
      );
    }
    for (const token of parsed.syntaxErrors) {
      this.#findings.add(
        finding(
          "spf.syntax",
          DeliverabilitySeverity.Error,
          `The SPF record at ${domain} has a token that is not valid SPF: ${token}.`,
          token,
          "4.6",
        ),
      );
    }
    if (parsed.hasMacro) {
      this.#findings.add(
        finding(
          "spf.macros-not-evaluated",
          DeliverabilitySeverity.Info,
          `The SPF record at ${domain} uses a macro, which is checked for syntax only, so the terms that use it are not followed.`,
          record,
          "7",
        ),
      );
    }
  }

  /**
   * Finishes a walk after its terms have been followed.
   *
   * @param {string} domain The domain that publishes the record.
   * @param {string} record The record text.
   * @param {object} parsed The parsed record.
   * @param {{hasAll: boolean, allQualifier: string}} state The running state.
   * @param {boolean} isPolicyRecord True when the record decides the policy.
   * @param {string[]} path The domains on the current path.
   * @returns {Promise<void>} A promise that ends when the tail is handled.
   */
  async #finalizeWalk(domain, record, parsed, state, isPolicyRecord, path) {
    if (state.hasAll) {
      if (parsed.redirect !== null) {
        this.#findings.add(
          finding(
            "spf.redirect-ignored",
            DeliverabilitySeverity.Info,
            `The SPF record at ${domain} has both all and redirect, so redirect is ignored (RFC 7208 section 6.1).`,
            `redirect=${parsed.redirect}`,
            "6.1",
          ),
        );
      }
      if (isPolicyRecord) {
        this.#addAllFinding(domain, state.allQualifier, record);
      }
      return;
    }

    if (parsed.redirect !== null) {
      if (!this.#takeLookup(`redirect:${normalizeName(parsed.redirect)}`)) {
        return;
      }
      if (parsed.redirect.indexOf("%") >= 0) {
        return;
      }
      await this.#follow(normalizeName(parsed.redirect), path, true, isPolicyRecord);
      return;
    }

    if (isPolicyRecord) {
      this.#findings.add(
        finding(
          "spf.no-all",
          DeliverabilitySeverity.Warning,
          `The SPF record at ${domain} has no all mechanism and no redirect, so receivers get no verdict for a sender the record does not name.`,
          record,
          "4.7",
        ),
      );
    }
  }

  /**
   * Dispatches one parsed term to its handler.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @param {string[]} path The domains on the current path.
   * @param {boolean} isPolicyRecord True when the record decides the policy.
   * @param {{hasAll: boolean, allQualifier: string}} state The running state.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #dispatchTerm(term, domain, path, isPolicyRecord, state) {
    const handlers = {
      all: this.#handleAllTerm.bind(this),
      ip4: this.#handleIpTerm.bind(this),
      ip6: this.#handleIpTerm.bind(this),
      ptr: this.#handlePtrTerm.bind(this),
      include: this.#handleIncludeTerm.bind(this),
      exists: this.#handleExistsTerm.bind(this),
      a: this.#handleAddressTerm.bind(this),
      mx: this.#handleMxTerm.bind(this),
    };
    const handler = handlers[term.name];
    if (!handler) {
      return "continue";
    }
    return handler(term, domain, path, isPolicyRecord, state);
  }

  /**
   * Handles an `all` term.
   *
   * @param {object} term The parsed term.
   * @param {{hasAll: boolean, allQualifier: string}} state The running state.
   * @returns {Promise<string>} `continue`.
   */
  async #handleAllTerm(term, domain, path, isPolicyRecord, state) {
    state.hasAll = true;
    state.allQualifier = term.qualifier;
    return "continue";
  }

  /**
   * Handles an `ip4` or `ip6` term.
   *
   * @param {object} term The parsed term.
   * @returns {Promise<string>} `continue`.
   */
  async #handleIpTerm(term) {
    this.#ranges.add(`${term.address}/${term.prefixLength}`);
    return "continue";
  }

  /**
   * Handles a `ptr` term.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #handlePtrTerm(term, domain) {
    const ptrTarget = normalizeName(effectiveDomain(term, domain));
    if (!this.#takeLookup(`ptr:${ptrTarget}`)) {
      return "return";
    }
    this.#findings.add(
      finding(
        "spf.ptr-used",
        DeliverabilitySeverity.Warning,
        `The SPF record at ${domain} uses ptr, which RFC 7208 discourages because the lookup is slow and easy to fool.`,
        term.raw,
        "5.5",
      ),
    );
    return "continue";
  }

  /**
   * Handles an `include` term.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @param {string[]} path The domains on the current path.
   * @param {boolean} isPolicyRecord True when the record decides the policy.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #handleIncludeTerm(term, domain, path, isPolicyRecord) {
    const includeTarget = normalizeName(requiredDomain(term));
    if (!this.#takeLookup(`include:${includeTarget}`)) {
      return "return";
    }
    if (term.hasMacro) {
      return "continue";
    }
    await this.#follow(includeTarget, path, false, isPolicyRecord);
    return "continue";
  }

  /**
   * Handles an `exists` term.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #handleExistsTerm(term, domain) {
    const existsTarget = normalizeName(requiredDomain(term));
    if (!this.#takeLookup(`exists:${existsTarget}`)) {
      return "return";
    }
    if (term.hasMacro) {
      return "continue";
    }
    await this.#followExists(existsTarget);
    return "continue";
  }

  /**
   * Handles an `a` term.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #handleAddressTerm(term, domain) {
    const addressTarget = normalizeName(effectiveDomain(term, domain));
    if (!this.#takeLookup(`a:${addressTarget}`)) {
      return "return";
    }
    if (term.hasMacro) {
      return "continue";
    }
    await this.#followAddress(addressTarget);
    return "continue";
  }

  /**
   * Handles an `mx` term.
   *
   * @param {object} term The parsed term.
   * @param {string} domain The domain that publishes the record.
   * @returns {Promise<string>} `continue` or `return`.
   */
  async #handleMxTerm(term, domain) {
    const mxTarget = normalizeName(effectiveDomain(term, domain));
    if (!this.#takeLookup(`mx:${mxTarget}`)) {
      return "return";
    }
    if (term.hasMacro) {
      return "continue";
    }
    await this.#followMx(mxTarget);
    return "continue";
  }

  /**
   * Reports the verdict an `all` term gives.
   *
   * @param {string} domain The checked domain.
   * @param {string} qualifier The qualifier of the `all` term.
   * @param {string} record The record, for evidence.
   */
  #addAllFinding(domain, qualifier, record) {
    if (qualifier === "-") {
      return;
    }
    if (qualifier === "~") {
      this.#findings.add(
        finding(
          "spf.all-softfail",
          DeliverabilitySeverity.Info,
          `The SPF record at ${domain} ends with ~all, so unlisted senders are a soft failure that receivers may still deliver.`,
          record,
          "5.1",
        ),
      );
      return;
    }
    if (qualifier === "?") {
      this.#findings.add(
        finding(
          "spf.all-neutral",
          DeliverabilitySeverity.Warning,
          `The SPF record at ${domain} ends with ?all, so receivers get no verdict about unlisted senders.`,
          record,
          "5.1",
        ),
      );
      return;
    }
    this.#findings.add(
      finding(
        "spf.all-pass",
        DeliverabilitySeverity.Error,
        `The SPF record at ${domain} ends with +all or a bare all, which authorizes every sender in the world to send as the domain.`,
        record,
        "5.1",
      ),
    );
  }

  /**
   * Follows an `include` or a `redirect` to its target record.
   *
   * @param {string} target The normalized target domain.
   * @param {string[]} path The domains on the current path.
   * @param {boolean} isRedirect True for a redirect, false for an include.
   * @param {boolean} isPolicyRecord True when the record that names this term decides the policy.
   * @returns {Promise<void>} A promise that ends when the branch is walked.
   */
  async #follow(target, path, isRedirect, isPolicyRecord) {
    if (path.includes(target)) {
      this.#findings.add(
        finding(
          "spf.include-loop",
          DeliverabilitySeverity.Error,
          `The ${termName(isRedirect)} of ${target} closes a loop in the SPF tree (${describePath(path, target)}), so evaluation would never end.`,
          `${termName(isRedirect)}:${target}`,
          "4.6.4",
        ),
      );
      return;
    }

    const answer = await this.#resolver.queryTxt(target);
    if (answer.status !== DnsStatus.ok) {
      if (answer.status === DnsStatus.nxdomain || answer.status === DnsStatus.nodata) {
        this.#voidCount++;
        this.#findings.add(isRedirect ? redirectMissing(target) : includeMissing(target));
        return;
      }
      this.#findings.add(dnsError("TXT", target, answer.status));
      return;
    }

    const records = selectRecords(answer.records);
    if (records.length === 0) {
      this.#findings.add(isRedirect ? redirectMissing(target) : includeMissing(target));
      return;
    }
    if (records.length > 1) {
      this.#findings.add(multipleRecords(target, records));
      return;
    }

    // A redirect replaces the verdict of the record that names it, but an include never sets the root's verdict
    // (RFC 7208 section 5.2), so a redirect inside an include stays off the policy path.
    await this.walk(target, records[0], [...path, target], isPolicyRecord && isRedirect);
  }

  /**
   * Reads the addresses an `a` mechanism selects, and counts a void lookup when none exists.
   *
   * @param {string} target The normalized target domain.
   * @returns {Promise<void>} A promise that ends when the answers are read.
   */
  async #followAddress(target) {
    const v4 = await this.#resolver.queryA(target);
    const v6 = await this.#resolver.queryAaaa(target);
    let resolved = false;

    if (v4.status === DnsStatus.ok) {
      resolved = true;
      this.#addAddresses(v4.records, true);
    } else if (v4.status === DnsStatus.timeout || v4.status === DnsStatus.servfail) {
      this.#findings.add(dnsError("A", target, v4.status));
    }

    if (v6.status === DnsStatus.ok) {
      resolved = true;
      this.#addAddresses(v6.records, false);
    } else if (v6.status === DnsStatus.timeout || v6.status === DnsStatus.servfail) {
      this.#findings.add(dnsError("AAAA", target, v6.status));
    }

    if (!resolved) {
      this.#voidCount++;
    }
  }

  /**
   * Reads an `exists` name, and counts a void lookup when it does not exist.
   *
   * @param {string} target The normalized target name.
   * @returns {Promise<void>} A promise that ends when the answer is read.
   */
  async #followExists(target) {
    const answer = await this.#queryWithError(target, (name) => this.#resolver.queryA(name), "A");
    if (answer === null) {
      return;
    }
  }

  /**
   * Runs a DNS query and handles void and error answers in one place.
   *
   * @param {string} target The name being queried.
   * @param {(name: string) => Promise<object>} query The query function.
   * @param {string} type The record type, for an error finding.
   * @returns {Promise<object|null>} The answer when it is ok, or null after handling a void or error answer.
   */
  async #queryWithError(target, query, type) {
    const answer = await query(target);
    if (answer.status === DnsStatus.nxdomain || answer.status === DnsStatus.nodata) {
      this.#voidCount++;
      return null;
    }
    if (answer.status !== DnsStatus.ok) {
      this.#findings.add(dnsError(type, target, answer.status));
      return null;
    }
    return answer;
  }

  /**
   * Reads the MX hosts an `mx` mechanism selects and their addresses.
   *
   * @param {string} target The normalized target domain.
   * @returns {Promise<void>} A promise that ends when the answers are read.
   */
  async #followMx(target) {
    const answer = await this.#queryWithError(target, (name) => this.#resolver.queryMx(name), "MX");
    if (answer === null) {
      return;
    }

    if (answer.records.length > MAX_MX_HOSTS) {
      this.#findings.add(
        finding(
          "spf.too-many-mx-hosts",
          DeliverabilitySeverity.Error,
          `The mx term for ${target} names ${answer.records.length} hosts, over the RFC 7208 limit of ${MAX_MX_HOSTS}.`,
          `mx:${target}`,
          "4.6.4",
        ),
      );
    }

    for (const record of answer.records) {
      const host = hostOf(record);
      if (host.length === 0) {
        continue;
      }
      await this.#processMxHost(host);
    }
  }

  /**
   * Reads the addresses of one MX host.
   *
   * @param {string} host The host name.
   * @returns {Promise<void>} A promise that ends when both address families are read.
   */
  async #processMxHost(host) {
    const v4 = await this.#resolver.queryA(host);
    if (v4.status === DnsStatus.ok) {
      this.#addAddresses(v4.records, true);
    } else if (v4.status === DnsStatus.timeout || v4.status === DnsStatus.servfail) {
      this.#findings.add(dnsError("A", host, v4.status));
    }
    const v6 = await this.#resolver.queryAaaa(host);
    if (v6.status === DnsStatus.ok) {
      this.#addAddresses(v6.records, false);
    } else if (v6.status === DnsStatus.timeout || v6.status === DnsStatus.servfail) {
      this.#findings.add(dnsError("AAAA", host, v6.status));
    }
  }

  /**
   * Adds resolved addresses as /32 or /128 ranges.
   *
   * @param {readonly string[]} records The addresses as text.
   * @param {boolean} ipv4 True for IPv4 answers.
   */
  #addAddresses(records, ipv4) {
    for (const record of records) {
      const address = parseAddress(record);
      if (address === null) {
        continue;
      }
      if ((address.family === 4) !== ipv4) {
        continue;
      }
      this.#ranges.add(`${address.text}/${ipv4 ? 32 : 128}`);
    }
  }

  /**
   * Counts one lookup, or stops the walk when the traversal cap is reached.
   *
   * @param {string} step The lookup as a path step, for example `include:_spf.example.net`.
   * @returns {boolean} True when the lookup was counted and its branch may be followed.
   */
  #takeLookup(step) {
    if (this.#lookupCount >= MAX_TRAVERSAL_LOOKUPS) {
      this.#capped = true;
      return false;
    }
    this.#lookupCount++;
    this.#lookupPath.push(step);
    return true;
  }
}

/**
 * Builds the finding for a redirect target that publishes no SPF record.
 *
 * @param {string} target The target domain.
 * @returns {DeliverabilityFinding} The error finding.
 */
function redirectMissing(target) {
  return finding(
    "spf.missing",
    DeliverabilitySeverity.Error,
    `The redirect target ${target} publishes no SPF record, so the redirect cannot be followed.`,
    `redirect:${target}`,
    "4.5",
  );
}

/**
 * Builds the finding for an include target that publishes no SPF record.
 *
 * @param {string} target The target domain.
 * @returns {DeliverabilityFinding} The error finding.
 */
function includeMissing(target) {
  return finding(
    "spf.include-missing",
    DeliverabilitySeverity.Error,
    `The include target ${target} publishes no TXT record, which is a permanent error for the domain.`,
    `include:${target}`,
    "5.2",
  );
}

/**
 * Takes the domain a term names, or the record's own domain when it names none.
 *
 * @param {object} term The term.
 * @param {string} domain The domain that publishes the record.
 * @returns {string} The target domain.
 */
function effectiveDomain(term, domain) {
  if (term.domain === null) {
    return domain;
  }
  return term.domain;
}

/**
 * Takes the domain an `include` or `exists` term must name.
 *
 * @param {object} term The term.
 * @returns {string} The target domain.
 */
function requiredDomain(term) {
  if (term.domain === null) {
    throw new Error(`The SPF parser produced an ${term.name} term without a domain.`);
  }
  return term.domain;
}

/**
 * Renders the path a loop closes.
 *
 * @param {string[]} path The normalized domains on the current path.
 * @param {string} domain The domain that closes the loop.
 * @returns {string} The path as `a -> b -> a`.
 */
function describePath(path, domain) {
  return `${path.join(" -> ")} -> ${domain}`;
}

/**
 * The term name, for a message.
 *
 * @param {boolean} isRedirect True for a redirect.
 * @returns {string} `redirect` or `include`.
 */
function termName(isRedirect) {
  return isRedirect ? "redirect" : "include";
}

/**
 * Takes the host out of an MX record such as `10 mail.example.com`.
 *
 * @param {string} record The MX record.
 * @returns {string} The host, or the whole record when it has no preference.
 */
function hostOf(record) {
  const trimmed = record.trim();
  const space = trimmed.indexOf(" ");
  if (space < 0) {
    return trimmed;
  }
  return trimmed.slice(space + 1).trim();
}

/**
 * Tells whether the text is an SPF record, by its version at the start.
 *
 * @param {string} record The record text.
 * @returns {boolean} True when the text starts with `v=spf1` and then a space or the end.
 */
export function isVersion(record) {
  if (record.length < VERSION.length) {
    return false;
  }
  if (record.slice(0, VERSION.length).toLowerCase() !== VERSION) {
    return false;
  }
  return record.length === VERSION.length || record[VERSION.length] === " ";
}

/**
 * Parses one SPF record into its directives and modifiers, following the grammar of RFC 7208 section 12. Names are
 * case-insensitive, an unknown mechanism is a syntax error that names the token, an unknown modifier is ignored
 * (section 6), and every macro is checked against the grammar of section 7.1 without being expanded.
 *
 * @param {string} record The record text, starting with `v=spf1`.
 * @returns {{terms: object[], syntaxErrors: string[], redirect: string|null, hasMacro: boolean}} The parsed record.
 * @throws {TypeError} The record is not an SPF record.
 */
export function parseRecord(record) {
  const trimmed = record.trim();
  if (!isVersion(trimmed)) {
    throw new TypeError("An SPF record starts with v=spf1.");
  }

  const terms = [];
  const syntaxErrors = [];
  const state = { redirect: null, hasMacro: false };

  const tokens = trimmed.split(/[ \t]+/).filter((token) => token.length > 0);
  for (let i = 1; i < tokens.length; i++) {
    const token = tokens[i];
    if (token.indexOf("=") >= 0) {
      parseModifier(token, state, syntaxErrors);
      continue;
    }
    parseDirective(token, terms, syntaxErrors, state);
  }

  return { terms, syntaxErrors, redirect: state.redirect, hasMacro: state.hasMacro };
}

/**
 * Parses one `name=value` modifier.
 *
 * @param {string} token The token, as written.
 * @param {{redirect: string|null, hasMacro: boolean}} state The redirect target seen so far and the macro flag.
 * @param {string[]} syntaxErrors The list a bad token is added to.
 */
function parseModifier(token, state, syntaxErrors) {
  const equals = token.indexOf("=");
  const name = token.slice(0, equals).toLowerCase();
  const value = token.slice(equals + 1);

  if (name === "redirect") {
    if (value.length === 0 || macroProblem(value) !== null || state.redirect !== null) {
      syntaxErrors.push(token);
      return;
    }
    if (containsMacro(value)) {
      state.hasMacro = true;
    }
    state.redirect = value;
    return;
  }

  if (name === "exp") {
    if (value.length === 0 || macroProblem(value) !== null) {
      syntaxErrors.push(token);
      return;
    }
    if (containsMacro(value)) {
      state.hasMacro = true;
    }
  }

  // Every other modifier is ignored (RFC 7208 section 6).
}

/**
 * Parses one mechanism with its qualifier.
 *
 * @param {string} token The token, as written.
 * @param {object[]} terms The list a valid term is added to.
 * @param {string[]} syntaxErrors The list a bad token is added to.
 * @param {{hasMacro: boolean}} state The macro flag.
 */
function parseDirective(token, terms, syntaxErrors, state) {
  const qualified = parseQualifier(token);
  if (qualified === null) {
    syntaxErrors.push(token);
    return;
  }
  const { qualifier, body } = qualified;

  const { hasValue, namePart, value } = splitValue(body);
  const { mechanismName, inlineCidr } = splitCidr(namePart);
  const name = mechanismName.toLowerCase();

  const context = { token, qualifier, body, hasValue, namePart, value, name, inlineCidr, terms, syntaxErrors, state };
  const handler = DIRECTIVE_HANDLERS[name];
  if (handler) {
    handler(context);
    return;
  }
  syntaxErrors.push(token);
}

/**
 * Reads an optional qualifier from the start of a directive.
 *
 * @param {string} token The token, as written.
 * @returns {{qualifier: string, body: string}|null} The qualifier and body, or null when the token is only a qualifier.
 */
function parseQualifier(token) {
  let start = 0;
  let qualifier = "+";
  const first = token[0];
  if (first === "+" || first === "-" || first === "~" || first === "?") {
    qualifier = first;
    start = 1;
  }
  if (start >= token.length) {
    return null;
  }
  return { qualifier, body: token.slice(start) };
}

/**
 * Splits a directive body into its name and its optional value.
 *
 * @param {string} body The body without the qualifier.
 * @returns {{hasValue: boolean, namePart: string, value: string}} The parts.
 */
function splitValue(body) {
  const colon = body.indexOf(":");
  const hasValue = colon >= 0;
  return {
    hasValue,
    namePart: hasValue ? body.slice(0, colon) : body,
    value: hasValue ? body.slice(colon + 1) : "",
  };
}

/**
 * Splits an inline CIDR off a mechanism name.
 *
 * @param {string} namePart The mechanism name, possibly with a slash.
 * @returns {{mechanismName: string, inlineCidr: string|null}} The name and the CIDR text.
 */
function splitCidr(namePart) {
  const slash = namePart.indexOf("/");
  if (slash < 0) {
    return { mechanismName: namePart, inlineCidr: null };
  }
  return { mechanismName: namePart.slice(0, slash), inlineCidr: namePart.slice(slash + 1) };
}

const DIRECTIVE_HANDLERS = Object.freeze({
  all: handleAllDirective,
  ip4: handleIpDirective,
  ip6: handleIpDirective,
  include: handleIncludeDirective,
  exists: handleIncludeDirective,
  a: handleAddressDirective,
  mx: handleAddressDirective,
  ptr: handlePtrDirective,
});

/**
 * Handles an `all` directive.
 *
 * @param {object} context The parsing context.
 */
function handleAllDirective(context) {
  const { hasValue, inlineCidr, token, terms, syntaxErrors } = context;
  if (hasValue || inlineCidr !== null) {
    syntaxErrors.push(token);
    return;
  }
  terms.push({ qualifier: context.qualifier, name: "all", domain: null, address: null, prefixLength: 0, hasMacro: false, raw: token });
}

/**
 * Handles an `ip4` or `ip6` directive.
 *
 * @param {object} context The parsing context.
 */
function handleIpDirective(context) {
  const { name, hasValue, inlineCidr, value, token, terms, syntaxErrors } = context;
  const ipv4 = name === "ip4";
  const network = hasValue && inlineCidr === null ? tryParseNetwork(value, ipv4) : null;
  if (network === null) {
    syntaxErrors.push(token);
    return;
  }
  terms.push({
    qualifier: context.qualifier,
    name,
    domain: null,
    address: network.address,
    prefixLength: network.prefixLength,
    hasMacro: false,
    raw: token,
  });
}

/**
 * Handles an `include` or `exists` directive.
 *
 * @param {object} context The parsing context.
 */
function handleIncludeDirective(context) {
  const { hasValue, value, inlineCidr, token, terms, syntaxErrors, state } = context;
  if (!hasValue || value.length === 0 || inlineCidr !== null || macroProblem(value) !== null) {
    syntaxErrors.push(token);
    return;
  }
  const macro = containsMacro(value);
  if (macro) {
    state.hasMacro = true;
  }
  terms.push({ qualifier: context.qualifier, name: context.name, domain: value, address: null, prefixLength: 0, hasMacro: macro, raw: token });
}

/**
 * Handles an `a` or `mx` directive.
 *
 * @param {object} context The parsing context.
 */
function handleAddressDirective(context) {
  const { hasValue, value, inlineCidr, token, terms, syntaxErrors, state } = context;
  let domain = null;
  let cidr = inlineCidr;
  if (hasValue) {
    if (inlineCidr !== null) {
      syntaxErrors.push(token);
      return;
    }
    const valueSlash = value.indexOf("/");
    if (valueSlash < 0) {
      domain = value;
      cidr = null;
    } else {
      domain = value.slice(0, valueSlash);
      cidr = value.slice(valueSlash + 1);
    }
    if (domain.length === 0) {
      syntaxErrors.push(token);
      return;
    }
    if (macroProblem(domain) !== null) {
      syntaxErrors.push(token);
      return;
    }
  }
  if (cidr !== null && !cidrValid(cidr)) {
    syntaxErrors.push(token);
    return;
  }
  let macro = false;
  if (domain !== null && containsMacro(domain)) {
    macro = true;
    state.hasMacro = true;
  }
  terms.push({ qualifier: context.qualifier, name: context.name, domain, address: null, prefixLength: 0, hasMacro: macro, raw: token });
}

/**
 * Handles a `ptr` directive.
 *
 * @param {object} context The parsing context.
 */
function handlePtrDirective(context) {
  const { hasValue, value, inlineCidr, token, terms, syntaxErrors, state } = context;
  if (inlineCidr !== null) {
    syntaxErrors.push(token);
    return;
  }
  let domain = null;
  let macro = false;
  if (hasValue) {
    if (value.length === 0 || value.indexOf("/") >= 0 || macroProblem(value) !== null) {
      syntaxErrors.push(token);
      return;
    }
    domain = value;
    if (containsMacro(value)) {
      macro = true;
      state.hasMacro = true;
    }
  }
  terms.push({ qualifier: context.qualifier, name: "ptr", domain, address: null, prefixLength: 0, hasMacro: macro, raw: token });
}

function tryParseNetwork(text, ipv4) {
  if (text.length === 0) {
    return null;
  }

  const slash = text.indexOf("/");
  const addressText = slash < 0 ? text : text.slice(0, slash);
  const parsed = parseAddress(addressText);
  if (parsed === null) {
    return null;
  }
  if (ipv4 !== (parsed.family === 4)) {
    return null;
  }

  let prefixLength = ipv4 ? 32 : 128;
  if (slash >= 0) {
    const lengthText = text.slice(slash + 1);
    if (!lengthValid(lengthText, ipv4 ? 32 : 128)) {
      return null;
    }
    prefixLength = Number.parseInt(lengthText, 10);
  }

  return { address: parsed.text, prefixLength };
}

/**
 * Checks the CIDR part an `a` or `mx` mechanism may carry (RFC 7208 section 5.3).
 *
 * @param {string} text The part after the first slash, for example `24`, `24//64` or `/64`.
 * @returns {boolean} True when the text is one IPv4 length, one IPv6 length or a dual length.
 */
function cidrValid(text) {
  if (text.length === 0) {
    return false;
  }
  if (text.startsWith("/")) {
    return lengthValid(text.slice(1), 128);
  }
  const dual = text.indexOf("//");
  if (dual >= 0) {
    return lengthValid(text.slice(0, dual), 32) && lengthValid(text.slice(dual + 2), 128);
  }
  return lengthValid(text, 32);
}

/**
 * Checks a decimal prefix length.
 *
 * @param {string} text The text, which must be digits only.
 * @param {number} maximum The largest accepted value.
 * @returns {boolean} True when the text is a number from 0 to the maximum.
 */
function lengthValid(text, maximum) {
  if (text.length === 0 || !/^[0-9]+$/.test(text)) {
    return false;
  }
  const length = Number.parseInt(text, 10);
  return length >= 0 && length <= maximum;
}

/**
 * Tells whether the text contains a macro.
 *
 * @param {string} text The text.
 * @returns {boolean} True when a percent sign appears.
 */
function containsMacro(text) {
  return text.indexOf("%") >= 0;
}

/**
 * Validates a macro-string against the grammar of RFC 7208 section 7.1 without expanding it.
 *
 * @param {string} text The text that may contain macros.
 * @returns {string|null} What is wrong with the syntax, or null when it is valid.
 */
function macroProblem(text) {
  let i = 0;
  while (i < text.length) {
    if (text[i] !== "%") {
      i++;
      continue;
    }
    const result = handlePercent(text, i);
    if (result.problem !== null) {
      return result.problem;
    }
    i = result.next;
  }
  return null;
}

/**
 * Handles one percent sign and returns the next index to scan and any problem found.
 *
 * @param {string} text The text.
 * @param {number} index The position of the percent sign.
 * @returns {{next: number, problem: string|null}} The next index and the problem, or null when valid.
 */
function handlePercent(text, index) {
  let i = index + 1;
  if (i >= text.length) {
    return { next: i, problem: "a macro ends with a bare percent sign" };
  }

  const next = text[i];
  if (next === "%" || next === "_" || next === "-") {
    return { next: i + 1, problem: null };
  }
  if (isMacroLetter(next)) {
    return { next: i + 1, problem: null };
  }
  if (next === "{") {
    const close = text.indexOf("}", i);
    if (close < 0) {
      return { next: i, problem: "a macro has no closing brace" };
    }
    const problem = transformerProblem(text.slice(i + 1, close));
    if (problem !== null) {
      return { next: i, problem };
    }
    return { next: close + 1, problem: null };
  }
  return { next: i, problem: `a percent sign is followed by ${next}` };
}

/**
 * Validates the body of a `%{...}` transformer.
 *
 * @param {string} body The text between the braces.
 * @returns {string|null} What is wrong with the transformer, or null when it is valid.
 */
function transformerProblem(body) {
  if (body.length === 0) {
    return "a macro transformer is empty";
  }
  if (!isMacroLetter(body[0])) {
    return "a macro transformer does not start with a macro letter";
  }
  for (let i = 1; i < body.length; i++) {
    if (!isTransformerCharacter(body[i])) {
      return `a macro transformer has the character ${body[i]}`;
    }
  }
  return null;
}

/**
 * Tells whether the character may follow the first letter of a macro transformer.
 *
 * @param {string} c The character.
 * @returns {boolean} True for a digit, a delimiter, a reversed marker or a macro letter.
 */
function isTransformerCharacter(c) {
  return isDigit(c) || isTransformerDelimiter(c) || c === "r" || c === "R" || isMacroLetter(c);
}

/**
 * Tells whether the character is a decimal digit.
 *
 * @param {string} c The character.
 * @returns {boolean} True for 0 through 9.
 */
function isDigit(c) {
  return c >= "0" && c <= "9";
}

/**
 * Tells whether the character is a transformer delimiter.
 *
 * @param {string} c The character.
 * @returns {boolean} True for . - + , / _ or =.
 */
function isTransformerDelimiter(c) {
  return ".-+,/_=".includes(c);
}

/**
 * Tells whether the character is a macro letter (RFC 7208 section 7.1).
 *
 * @param {string} c The character.
 * @returns {boolean} True for s, l, o, d, i, p, v or h in either case.
 */
function isMacroLetter(c) {
  return "slodipvhSLODIPVH".includes(c);
}

/**
 * Parses an address as text into its family and canonical text, the way the .NET package renders one.
 *
 * @param {string} text The address text.
 * @returns {{family: number, text: string}|null} The address, or null when the text is not one.
 */
export function parseAddress(text) {
  if (typeof text !== "string") {
    return null;
  }
  const value = text.trim();
  if (value === "") {
    return null;
  }
  if (isIpv4(value)) {
    return { family: 4, text: value };
  }
  const groups = parseIpv6(value);
  if (groups === null) {
    return null;
  }
  return { family: 6, text: formatIpv6(groups) };
}

/**
 * Tells whether the text is a dotted-quad IPv4 address.
 *
 * @param {string} value The text.
 * @returns {boolean} True when it is four octets from 0 to 255 with no leading zero.
 */
function isIpv4(value) {
  if (!/^[0-9]{1,3}(\.[0-9]{1,3}){3}$/.test(value)) {
    return false;
  }
  for (const octet of value.split(".")) {
    if (octet.length > 1 && octet.startsWith("0")) {
      return false;
    }
    if (Number.parseInt(octet, 10) > 255) {
      return false;
    }
  }
  return true;
}

/**
 * Parses an IPv6 address into its eight groups.
 *
 * @param {string} value The text.
 * @returns {number[]|null} The groups, or null when the text is not an IPv6 address.
 */
function parseIpv6(value) {
  let groups = value;
  if (!isIpv6Text(groups)) {
    groups = null;
  }
  if (groups !== null) {
    groups = expandEmbeddedIpv4(groups);
  }
  if (groups !== null) {
    groups = splitIpv6Groups(groups);
  }
  if (groups !== null) {
    groups = parseIpv6Groups(groups);
  }
  return groups;
}

/**
 * Tells whether the text holds only IPv6 characters and at least one colon.
 *
 * @param {string} value The text.
 * @returns {boolean} True when the text can be an IPv6 address.
 */
function isIpv6Text(value) {
  return /^[0-9a-fA-F:.]+$/.test(value) && value.indexOf(":") >= 0;
}

/**
 * Replaces an embedded dotted-quad IPv4 tail with its two hexadecimal groups.
 *
 * @param {string} value The text.
 * @returns {string|null} The text with the tail expanded, or null when the tail is not an IPv4 address.
 */
function expandEmbeddedIpv4(value) {
  const lastColon = value.lastIndexOf(":");
  const tail = value.slice(lastColon + 1);
  if (tail.indexOf(".") < 0) {
    return value;
  }
  if (!isIpv4(tail)) {
    return null;
  }
  const octets = tail.split(".").map((octet) => Number.parseInt(octet, 10));
  const high = ((octets[0] << 8) | octets[1]).toString(16);
  const low = ((octets[2] << 8) | octets[3]).toString(16);
  return `${value.slice(0, lastColon + 1)}${high}:${low}`;
}

/**
 * Splits an IPv6 text into its eight textual groups, expanding `::`.
 *
 * @param {string} text The text.
 * @returns {string[]|null} The eight groups, or null when the text has too few or too many groups.
 */
function splitIpv6Groups(text) {
  const parts = text.split("::");
  if (parts.length > 2) {
    return null;
  }
  const head = splitGroupsPart(parts[0]);
  if (parts.length === 1) {
    return head.length === 8 ? head : null;
  }
  const rest = splitGroupsPart(parts[1]);
  const missing = 8 - head.length - rest.length;
  if (missing < 1) {
    return null;
  }
  return [...head, ...new Array(missing).fill("0"), ...rest];
}

/**
 * Splits one side of an IPv6 address into its colon-separated groups.
 *
 * @param {string} part One side of the `::` compression.
 * @returns {string[]} The groups, empty for an empty side.
 */
function splitGroupsPart(part) {
  return part === "" ? [] : part.split(":");
}

/**
 * Parses the textual IPv6 groups as numbers.
 *
 * @param {string[]} groups The eight groups.
 * @returns {number[]|null} The numbers, or null when a group has an invalid form.
 */
function parseIpv6Groups(groups) {
  const numbers = [];
  for (const group of groups) {
    if (!/^[0-9a-fA-F]{1,4}$/.test(group)) {
      return null;
    }
    numbers.push(Number.parseInt(group, 16));
  }
  return numbers;
}

/**
 * Renders eight IPv6 groups the way the .NET package does: lower case, no leading zeros, and the longest run of two
 * or more zero groups replaced by `::`.
 *
 * @param {number[]} groups The eight groups.
 * @returns {string} The address text.
 */
function formatIpv6(groups) {
  let bestStart = -1;
  let bestLength = 0;
  for (let i = 0; i < 8; i++) {
    if (groups[i] !== 0) {
      continue;
    }
    let j = i;
    while (j < 8 && groups[j] === 0) {
      j++;
    }
    if (j - i > bestLength) {
      bestStart = i;
      bestLength = j - i;
    }
    i = j;
  }

  const hex = groups.map((group) => group.toString(16));
  if (bestLength < 2) {
    return hex.join(":");
  }
  const head = hex.slice(0, bestStart).join(":");
  const tail = hex.slice(bestStart + bestLength).join(":");
  return `${head}::${tail}`;
}
