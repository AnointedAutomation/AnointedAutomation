// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { DnsStatus, statusLabel } from "./dns.js";

const KEY_RECORD_DOC_URL = "https://www.rfc-editor.org/rfc/rfc6376#section-3.6.1";
const SHA1_DOC_URL = "https://www.rfc-editor.org/rfc/rfc8301#section-3.1";
const MAX_CNAME_HOPS = 8;
const ED25519_KEY_BYTES = 32;
const ED25519_KEY_BITS = 256;

/**
 * Generic selector names worth probing when the caller does not know them: `default`, `selector1`, `selector2`, `s1`,
 * `s2`, `k1`, `google`, `mail` and `dkim`. Discovery is opt-in through `discoverCommonSelectors`.
 */
export const DkimCommonSelectors = Object.freeze([
  "default",
  "selector1",
  "selector2",
  "s1",
  "s2",
  "k1",
  "google",
  "mail",
  "dkim",
]);

/**
 * What `checkDkim` found for one selector: whether a key record exists, its type, the RSA modulus bit length or the
 * 256-bit ed25519 length, and whether the key is revoked or in test mode.
 */
export class DkimSelectorResult {
  /**
   * @param {string} selector The selector that was checked, lower case.
   * @param {boolean} found True when a key record exists at the selector name.
   * @param {string|null} keyType The `k=` value, `rsa` when the tag is absent, or null when no key was found.
   * @param {number|null} keyBits The key length in bits, or null when it is unknown.
   * @param {boolean} revoked True when `p=` is empty, which revokes the key.
   * @param {boolean} testMode True when `t=` contains `y`.
   */
  constructor(selector, found, keyType, keyBits, revoked, testMode) {
    this.selector = selector;
    this.found = found;
    this.keyType = keyType;
    this.keyBits = keyBits;
    this.revoked = revoked;
    this.testMode = testMode;
    Object.freeze(this);
  }
}

/**
 * What `checkDkim` found: the domain, one result per selector that was checked, in the order asked, and the typed
 * findings.
 */
export class DkimResult {
  /**
   * @param {string} domain The domain that was checked.
   * @param {DkimSelectorResult[]} selectors One result per selector, in the order checked.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   */
  constructor(domain, selectors, findings) {
    this.domain = domain;
    this.selectors = Object.freeze([...selectors]);
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * Checks the DKIM key records of a domain per RFC 6376 section 3.6.1. DKIM keys are not discoverable without a
 * selector, so the caller supplies the selectors it signs with, or opts into `DkimCommonSelectors`. For each selector
 * the checker follows a CNAME chain of at most eight hops, reads the TXT record at
 * `<selector>._domainkey.<domain>`, and reports a missing record, a revoked key, an unknown key type, an RSA key under
 * 1024 bits, an RSA key under 2048 bits, a test-mode key, a SHA-1-only `h=` tag, a bad base64 or DER key, or a DNS
 * failure as a typed finding. A normal audit outcome is a finding; only a blank domain, a blank selector, a missing
 * resolver or an empty selector list without discovery throws.
 *
 * @param {string} domain The domain, for example `example.com`.
 * @param {string[]} selectors The selectors the caller signs with. An empty list is rejected unless `options`
 *   enables common-selector discovery.
 * @param {{discoverCommonSelectors?: boolean}} options The check options. Required, so the caller states its choice.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every DNS read goes through.
 * @returns {Promise<DkimResult>} One result per selector and the findings.
 * @throws {TypeError} The domain is blank, a selector is blank, the selector list is empty and discovery is off, or
 *   the resolver does not answer CNAME and TXT queries.
 */
export async function checkDkim(domain, selectors, options, resolver) {
  validateCheckDkimArgs(domain, selectors, options, resolver);
  const { checkedSelectors, discovered } = resolveCheckedSelectors(selectors, options);
  return checkCore(normalizeName(domain), checkedSelectors, discovered, resolver);
}

/**
 * Validates the domain, selector list and options of a check.
 *
 * @param {string} domain The domain being checked.
 * @param {string[]} selectors The requested selectors.
 * @param {object} options The check options.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {void}
 * @throws {TypeError} An argument is missing, malformed or the resolver is unusable.
 */
function validateCheckDkimArgs(domain, selectors, options, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (!Array.isArray(selectors)) {
    throw new TypeError("checkDkim takes an array of selectors.");
  }
  if (options === null || typeof options !== "object" || Array.isArray(options)) {
    throw new TypeError("checkDkim takes an options object.");
  }
  validateDkimResolver(resolver);
}

/**
 * Validates that the resolver can answer the two query types a check needs.
 *
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {void}
 * @throws {TypeError} The resolver is missing or lacks queryTxt or queryCname.
 */
function validateDkimResolver(resolver) {
  if (resolver === null || typeof resolver !== "object") {
    throw new TypeError("A DNS resolver is required.");
  }
  if (typeof resolver.queryTxt !== "function") {
    throw new TypeError("A DNS resolver is required.");
  }
  if (typeof resolver.queryCname !== "function") {
    throw new TypeError("A DNS resolver is required.");
  }
}

/**
 * Resolves the selectors to check, using common-selector discovery when none were requested.
 *
 * @param {string[]} selectors The requested selectors.
 * @param {object} options The check options.
 * @returns {{checkedSelectors: string[], discovered: boolean}} The selectors and whether discovery supplied them.
 * @throws {TypeError} No selectors were requested and discovery is off.
 */
function resolveCheckedSelectors(selectors, options) {
  const requested = normalizeSelectors(selectors);
  if (requested.length > 0) {
    return { checkedSelectors: requested, discovered: false };
  }
  if (options.discoverCommonSelectors !== true) {
    throw new TypeError("Pass at least one selector or enable common-selector discovery.");
  }
  return { checkedSelectors: [...DkimCommonSelectors], discovered: true };
}

/**
 * Checks each selector and builds the result.
 *
 * @param {string} domain The normalized domain.
 * @param {string[]} selectors The selectors to check, in order.
 * @param {boolean} discovered True when the selectors came from discovery, so a missing one is not reported.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @returns {Promise<DkimResult>} The result.
 */
async function checkCore(domain, selectors, discovered, resolver) {
  const report = new DeliverabilityReport();
  const results = [];
  let foundCount = 0;

  for (const selector of selectors) {
    const result = await checkSelector(domain, selector, discovered, resolver, report);
    if (result.found) {
      foundCount++;
    }
    results.push(result);
  }

  if (foundCount === 0) {
    report.add(
      new DeliverabilityFinding(
        "dkim.none-found",
        DeliverabilitySeverity.Error,
        `No DKIM key was found for ${domain} under the selectors that were checked, so receivers cannot verify a signature.`,
        `selectors: ${selectors.join(", ")}`,
        KEY_RECORD_DOC_URL,
      ),
    );
  }

  return new DkimResult(domain, results, report.findings);
}

/**
 * Checks one selector: follows its CNAME chain, reads its key record and validates it.
 *
 * @param {string} domain The normalized domain.
 * @param {string} selector The selector to check.
 * @param {boolean} discovered True when the selector came from discovery.
 * @param {import("./dns.js").DnsResolver} resolver The resolver.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {Promise<DkimSelectorResult>} The selector result.
 */
async function checkSelector(domain, selector, discovered, resolver, report) {
  const start = `${selector}._domainkey.${domain}`;
  let current = start;
  const chain = [current];
  let tooLong = false;

  for (;;) {
    const alias = await resolver.queryCname(current);
    if (alias.status !== DnsStatus.ok) {
      break;
    }
    if (chain.length > MAX_CNAME_HOPS) {
      tooLong = true;
      break;
    }
    current = normalizeName(alias.records[0]);
    chain.push(current);
  }

  if (tooLong) {
    report.add(
      new DeliverabilityFinding(
        "dkim.cname-chain-too-long",
        DeliverabilitySeverity.Error,
        `The CNAME chain for ${selector} at ${domain} is longer than ${MAX_CNAME_HOPS} hops, so its key record was not read.`,
        chain.join(" -> "),
        KEY_RECORD_DOC_URL,
      ),
    );
    return new DkimSelectorResult(selector, false, null, null, false, false);
  }

  const answer = await resolver.queryTxt(current);
  if (answer.status === DnsStatus.timeout || answer.status === DnsStatus.servfail) {
    report.add(
      new DeliverabilityFinding(
        "dkim.dns-error",
        DeliverabilitySeverity.Warning,
        `The DNS TXT query for ${current} returned ${statusLabel(answer.status)}, so the selector was not checked.`,
        `TXT ${current} returned ${statusLabel(answer.status)}`,
        KEY_RECORD_DOC_URL,
      ),
    );
    return new DkimSelectorResult(selector, false, null, null, false, false);
  }
  if (answer.status !== DnsStatus.ok) {
    if (!discovered) {
      report.add(
        new DeliverabilityFinding(
          "dkim.selector-missing",
          DeliverabilitySeverity.Error,
          `The selector ${selector} has no key record at ${current}, so a signature made with it cannot be verified.`,
          `no TXT record at ${current}`,
          KEY_RECORD_DOC_URL,
        ),
      );
    }
    return new DkimSelectorResult(selector, false, null, null, false, false);
  }

  if (answer.records.length > 1) {
    report.add(
      new DeliverabilityFinding(
        "dkim.syntax",
        DeliverabilitySeverity.Error,
        `The selector ${selector} publishes ${answer.records.length} TXT records, and RFC 6376 allows one key record per selector.`,
        [...answer.records].sort().join(" | "),
        KEY_RECORD_DOC_URL,
      ),
    );
    return new DkimSelectorResult(selector, true, null, null, false, false);
  }

  return parseKeyRecord(selector, answer.records[0], report);
}

/**
 * Parses one DKIM key record and adds the findings it deserves.
 *
 * @param {string} selector The selector the record belongs to.
 * @param {string} record The TXT record.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {DkimSelectorResult} The selector result.
 */
function parseKeyRecord(selector, record, report) {
  const folded = foldWhitespace(record);
  if (folded.length === 0) {
    report.add(syntax(`The key record of ${selector} is empty.`, record));
    return new DkimSelectorResult(selector, true, null, null, false, false);
  }

  const tagList = parseTagList(selector, folded, record, report);
  if (tagList === null) {
    return new DkimSelectorResult(selector, true, null, null, false, false);
  }
  const { tags, order } = tagList;

  const versionFailure = validateVersionTag(selector, tags, order, record, report);
  if (versionFailure !== null) {
    return versionFailure;
  }

  const resolvedType = resolveKeyType(selector, tags, record, report);
  if (resolvedType.failure !== null) {
    return resolvedType.failure;
  }
  const keyType = resolvedType.keyType;

  if (!tags.has("p")) {
    report.add(syntax(`The key record of ${selector} has no p= tag.`, record));
    return new DkimSelectorResult(selector, true, keyType, null, false, false);
  }
  const publicKey = tags.get("p");

  const testMode = hasTestFlag(tags);
  reportTestMode(selector, testMode, record, report);
  reportSha1(selector, tags, record, report);

  if (publicKey.length === 0) {
    report.add(
      new DeliverabilityFinding(
        "dkim.key-revoked",
        DeliverabilitySeverity.Warning,
        `The selector ${selector} publishes an empty p=, which revokes the key.`,
        record,
        KEY_RECORD_DOC_URL,
      ),
    );
    return new DkimSelectorResult(selector, true, keyType, null, true, testMode);
  }

  const keyBytes = decodeBase64(publicKey);
  if (keyBytes === null) {
    report.add(syntax(`The p= of ${selector} is not valid base64.`, record));
    return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
  }

  return processPublicKey(selector, keyType, keyBytes, record, report, testMode);
}

/**
 * Parses the folded key record into tags and their order, reporting syntax errors.
 *
 * @param {string} selector The selector.
 * @param {string} folded The folded key record.
 * @param {string} record The DNS record text.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {{tags: Map<string,string>, order: string[]}|null} The tags and order, or null when the record is malformed.
 */
function parseTagList(selector, folded, record, report) {
  const tags = new Map();
  const order = [];
  for (const part of folded.split(";")) {
    if (part.length === 0) {
      continue;
    }
    const equals = part.indexOf("=");
    const name = equals < 1 ? "" : part.slice(0, equals);
    if (name.length === 0) {
      report.add(syntax(`The key record of ${selector} has a tag without name=value.`, record));
      return null;
    }
    if (tags.has(name)) {
      report.add(syntax(`The key record of ${selector} repeats the tag ${name}.`, record));
      return null;
    }
    tags.set(name, part.slice(equals + 1));
    order.push(name);
  }
  if (order.length === 0) {
    report.add(syntax(`The key record of ${selector} has no tags.`, record));
    return null;
  }
  return { tags, order };
}


/**
 * Validates the v= tag position and value.
 *
 * @param {string} selector The selector.
 * @param {Map<string,string>} tags The tags.
 * @param {string[]} order The tag order.
 * @param {string} record The DNS record text.
 * @param {DeliverabilityReport} report The report.
 * @returns {DkimSelectorResult|null} A failure result, or null on success.
 */
function validateVersionTag(selector, tags, order, record, report) {
  if (!tags.has("v")) {
    return null;
  }
  if (order[0] !== "v") {
    report.add(
      syntax(`The v= tag of ${selector} is not the first tag, which RFC 6376 section 3.6.1 requires.`, record),
    );
    return new DkimSelectorResult(selector, true, null, null, false, false);
  }
  if (tags.get("v") !== "DKIM1") {
    report.add(syntax(`The v= tag of ${selector} is not DKIM1.`, record));
    return new DkimSelectorResult(selector, true, null, null, false, false);
  }
  return null;
}

/**
 * Resolves the key type, defaulting to rsa.
 *
 * @param {string} selector The selector.
 * @param {Map<string,string>} tags The tags.
 * @param {DeliverabilityReport} report The report.
 * @returns {{keyType: string, failure: DkimSelectorResult|null}} The result.
 */
function resolveKeyType(selector, tags, record, report) {
  let keyType = "rsa";
  if (tags.has("k")) {
    keyType = tags.get("k");
  }
  if (keyType !== "rsa" && keyType !== "ed25519") {
    report.add(
      new DeliverabilityFinding(
        "dkim.key-type",
        DeliverabilitySeverity.Error,
        `The selector ${selector} states k=${keyType}, and RFC 6376 defines rsa and ed25519.`,
        record,
        KEY_RECORD_DOC_URL,
      ),
    );
    return { keyType, failure: new DkimSelectorResult(selector, true, keyType, null, false, false) };
  }
  return { keyType, failure: null };
}

/**
 * Reports the t=y test-mode warning when the testing flag is set.
 *
 * @param {string} selector The selector.
 * @param {boolean} testMode True when t= contains y.
 * @param {string} record The DNS record text.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {void}
 */
function reportTestMode(selector, testMode, record, report) {
  if (!testMode) {
    return;
  }
  report.add(
    new DeliverabilityFinding(
      "dkim.test-mode",
      DeliverabilitySeverity.Warning,
      `The selector ${selector} sets t=y, so receivers may treat the key as a test key and ignore its signatures.`,
      record,
      KEY_RECORD_DOC_URL,
    ),
  );
}

/**
 * Reports the warning when h= allows only the deprecated sha1 hash.
 *
 * @param {string} selector The selector.
 * @param {Map<string,string>} tags The record tags.
 * @param {string} record The DNS record text.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @returns {void}
 */
function reportSha1(selector, tags, record, report) {
  if (!(tags.has("h") && isSha1Only(tags.get("h")))) {
    return;
  }
  report.add(
    new DeliverabilityFinding(
      "dkim.sha1-only",
      DeliverabilitySeverity.Warning,
      `The selector ${selector} allows only the sha1 hash in h=, which RFC 8301 deprecates.`,
      record,
      SHA1_DOC_URL,
    ),
  );
}

/**
 * Validates a public key for its key type and length and reports the resulting modulus size.
 *
 * @param {string} selector The selector.
 * @param {string} keyType The key type, rsa or ed25519.
 * @param {Buffer} keyBytes The decoded base64 public key.
 * @param {string} record The DNS record text.
 * @param {DeliverabilityReport} report The report that collects findings.
 * @param {boolean} testMode True when t= contains y.
 * @returns {DkimSelectorResult} The selector result for the key.
 */
function processPublicKey(selector, keyType, keyBytes, record, report, testMode) {
  if (keyType === "ed25519") {
    if (keyBytes.length !== ED25519_KEY_BYTES) {
      report.add(
        syntax(
          `The ed25519 key of ${selector} is ${keyBytes.length} bytes, and RFC 8463 defines 32.`,
          record,
        ),
      );
      return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
    }
    return new DkimSelectorResult(selector, true, keyType, ED25519_KEY_BITS, false, testMode);
  }

  const keyBits = readRsaModulusBits(keyBytes);
  if (keyBits === null) {
    report.add(syntax(`The p= of ${selector} is not a readable DER RSA public key.`, record));
    return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
  }

  if (keyBits < 1024) {
    report.add(
      new DeliverabilityFinding(
        "dkim.key-too-short",
        DeliverabilitySeverity.Error,
        `The RSA key of ${selector} is ${keyBits} bits, under the 1024-bit minimum receivers accept.`,
        record,
        KEY_RECORD_DOC_URL,
      ),
    );
  } else if (keyBits < 2048) {
    report.add(
      new DeliverabilityFinding(
        "dkim.key-short",
        DeliverabilitySeverity.Info,
        `The RSA key of ${selector} is ${keyBits} bits, and 2048 is the recommended size.`,
        record,
        KEY_RECORD_DOC_URL,
      ),
    );
  }

  return new DkimSelectorResult(selector, true, keyType, keyBits, false, testMode);
}

/**
 * Reads the t= flags and reports whether the testing flag y is set.
 *
 * @param {Map<string, string>} tags The record tags.
 * @returns {boolean} True when t= contains y.
 */
function hasTestFlag(tags) {
  if (!tags.has("t")) {
    return false;
  }
  return tags
    .get("t")
    .split(":")
    .some((value) => value.toLowerCase() === "y");
}

/**
 * Checks whether the h= tag names only sha1, the deprecated hash.
 *
 * @param {string} algorithms The h= value, a colon separated list.
 * @returns {boolean} True when the list is not empty and every entry is sha1.
 */
function isSha1Only(algorithms) {
  let any = false;
  for (const value of algorithms.split(":")) {
    if (value.length === 0) {
      continue;
    }
    if (value.toLowerCase() !== "sha1") {
      return false;
    }
    any = true;
  }
  return any;
}

/**
 * Removes the folding white space RFC 6376 section 3.2 allows between tag characters.
 *
 * @param {string} value The record text.
 * @returns {string} The record without spaces, tabs, carriage returns or line feeds.
 */
function foldWhitespace(value) {
  return value.replace(/[ \t\r\n]/g, "");
}

/**
 * Decodes base64 strictly, the way `Convert.TryFromBase64String` does: the length is a multiple of four, the alphabet
 * is the standard one, and padding only appears at the end.
 *
 * @param {string} text The base64 text.
 * @returns {Buffer|null} The bytes, or null when the text is not valid base64.
 */
function decodeBase64(text) {
  if (text.length === 0 || text.length % 4 !== 0) {
    return null;
  }
  if (!/^[A-Za-z0-9+/]*={0,2}$/.test(text)) {
    return null;
  }
  const padding = text.endsWith("==") ? 2 : text.endsWith("=") ? 1 : 0;
  if (text.slice(0, text.length - padding).includes("=")) {
    return null;
  }
  return Buffer.from(text, "base64");
}

/**
 * Normalizes selector names: trimmed, lower case, no duplicates, in the caller's order.
 *
 * @param {string[]} selectors The selectors to normalize.
 * @returns {string[]} The normalized selectors.
 * @throws {TypeError} A selector is not a non-empty string.
 */
function normalizeSelectors(selectors) {
  const normalized = [];
  for (const selector of selectors) {
    if (typeof selector !== "string" || selector.trim() === "") {
      throw new TypeError("A selector must not be empty.");
    }
    const name = selector.trim().toLowerCase();
    if (!normalized.includes(name)) {
      normalized.push(name);
    }
  }
  return normalized;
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
 * Builds the finding for a key record that RFC 6376 section 3.6.1 does not allow.
 *
 * @param {string} message The explanation.
 * @param {string} evidence The record text.
 * @returns {DeliverabilityFinding} The error finding.
 */
function syntax(message, evidence) {
  return new DeliverabilityFinding("dkim.syntax", DeliverabilitySeverity.Error, message, evidence, KEY_RECORD_DOC_URL);
}

const RSA_ENCRYPTION_OID = Object.freeze([0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x01, 0x01]);

/**
 * Reads the bit length of the RSA modulus in a DER public key, by hand, so the package needs no crypto library. It
 * accepts the SubjectPublicKeyInfo of RFC 5280 (`SEQUENCE { SEQUENCE { OID rsaEncryption, NULL }, BIT STRING }`) and
 * the bare `RSAPublicKey` (`SEQUENCE { INTEGER n, INTEGER e }`) that some publishers put in `p=`. Any malformed input
 * returns null; it never throws on key bytes.
 *
 * @param {Buffer} der The DER bytes.
 * @returns {number|null} The modulus bit length, or null when the bytes are not a readable RSA public key.
 */
export function readRsaModulusBits(der) {
  const outer = readTlv(der, 0, der.length);
  if (outer === null || outer.tag !== 0x30 || outer.next !== der.length) {
    return null;
  }

  const first = readTlv(der, outer.start, outer.end);
  if (first === null) {
    return null;
  }
  if (first.tag === 0x02) {
    return modulusBits(der, first.start, first.end);
  }
  if (first.tag !== 0x30) {
    return null;
  }

  const algorithmEnd = validateAlgorithmOid(der, first);
  if (algorithmEnd === null) {
    return null;
  }
  if (first.end >= outer.end) {
    return null;
  }
  return readModulusFromBitString(der, outer, first);
}

/**
 * Validates the algorithm identifier inside a SubjectPublicKeyInfo sequence and returns where its next field starts.
 *
 * @param {Buffer} der The DER bytes.
 * @param {{start: number, end: number, next: number}} first The algorithm sequence's TLV range.
 * @returns {number|null} The offset of the field after the algorithm, or null when it is malformed.
 */
function validateAlgorithmOid(der, first) {
  const oid = readTlv(der, first.start, first.end);
  if (oid === null || oid.tag !== 0x06 || !matchesOid(der, oid.start, oid.end)) {
    return null;
  }
  let algorithm = oid.next;
  if (algorithm < first.end) {
    const nullTag = readTlv(der, algorithm, first.end);
    if (nullTag === null) {
      return null;
    }
    algorithm = nullTag.next;
    if (nullTag.tag !== 0x05 || nullTag.end !== nullTag.start || algorithm !== first.end) {
      return null;
    }
  } else if (algorithm !== first.end) {
    return null;
  }
  return algorithm;
}

/**
 * Reads the inner RSA sequence from the public key bit string and returns the modulus bit length.
 *
 * @param {Buffer} der The DER bytes.
 * @param {{start: number, end: number, next: number}} outer The top-level sequence TLV range.
 * @param {{start: number, end: number, next: number}} first The algorithm identifier TLV range.
 * @returns {number|null} The modulus bit length, or null when the key is malformed.
 */
function readModulusFromBitString(der, outer, first) {
  const bits = readBitString(der, first.end, outer.end);
  if (bits === null) {
    return null;
  }
  const sequence = readInnerSequence(der, bits);
  if (sequence === null) {
    return null;
  }
  const modulus = readModulusAndExponent(der, sequence);
  if (modulus === null) {
    return null;
  }
  return modulusBits(der, modulus.start, modulus.end);
}

/**
 * Reads a BIT STRING covering the given range and rejects it unless it is a full, non-empty RSA bit string.
 *
 * @param {Buffer} der The DER bytes.
 * @param {number} start The first offset to read from.
 * @param {number} end The byte after the last offset.
 * @returns {{start: number, end: number, next: number}|null} The bit string TLV range, or null when malformed.
 */
function readBitString(der, start, end) {
  const bits = readTlv(der, start, end);
  if (bits === null) {
    return null;
  }
  if (bits.tag !== 0x03 || bits.end - bits.start < 2 || bits.next !== end) {
    return null;
  }
  if (der[bits.start] !== 0) {
    return null;
  }
  return bits;
}

/**
 * Reads the RSA sequence that follows the unused-bits byte of a BIT STRING.
 *
 * @param {Buffer} der The DER bytes.
 * @param {{start: number, end: number, next: number}} bits The BIT STRING TLV range.
 * @returns {{start: number, end: number, next: number}|null} The sequence TLV range, or null when malformed.
 */
function readInnerSequence(der, bits) {
  const sequence = readTlv(der, bits.start + 1, bits.end);
  if (sequence === null) {
    return null;
  }
  if (sequence.tag !== 0x30 || sequence.next !== bits.end) {
    return null;
  }
  return sequence;
}

/**
 * Reads the modulus and exponent integers from an RSA sequence and returns the modulus TLV.
 *
 * @param {Buffer} der The DER bytes.
 * @param {{start: number, end: number, next: number}} sequence The RSA sequence TLV range.
 * @returns {{start: number, end: number, next: number}|null} The modulus TLV range, or null when malformed.
 */
function readModulusAndExponent(der, sequence) {
  const modulus = readTlv(der, sequence.start, sequence.end);
  if (modulus === null || modulus.tag !== 0x02) {
    return null;
  }
  const exponent = readTlv(der, modulus.next, sequence.end);
  if (exponent === null || exponent.tag !== 0x02 || exponent.end <= exponent.start || exponent.next !== sequence.end) {
    return null;
  }
  return modulus;
}

/**
 * Counts the bits of a DER INTEGER value, dropping the sign byte and leading zero bytes.
 *
 * @param {Buffer} data The DER bytes.
 * @param {number} start The first value byte.
 * @param {number} end The byte after the last value byte.
 * @returns {number|null} The bit length, or null for a zero modulus.
 */
function modulusBits(data, start, end) {
  while (start < end && data[start] === 0) {
    start++;
  }
  if (start === end) {
    return null;
  }

  let bits = (end - start) * 8;
  let first = data[start];
  while ((first & 0x80) === 0) {
    bits--;
    first = (first << 1) & 0xff;
  }
  return bits;
}

/**
 * Reads one DER tag, length and value window.
 *
 * @param {Buffer} data The DER bytes.
 * @param {number} offset The read position.
 * @param {number} end The byte after the last readable byte.
 * @returns {{tag: number, start: number, end: number, next: number}|null} The value window and the next position, or
 *   null when no complete, definite-length value was read.
 */
function readTlv(data, offset, end) {
  if (offset >= end) {
    return null;
  }

  const tag = data[offset];
  offset++;
  if (offset >= end) {
    return null;
  }

  const lengthByte = data[offset];
  offset++;
  let length;
  if ((lengthByte & 0x80) === 0) {
    length = lengthByte;
  } else {
    const count = lengthByte & 0x7f;
    if (count === 0 || count > 4 || offset + count > end) {
      return null;
    }
    length = 0;
    for (let i = 0; i < count; i++) {
      length = (length << 8) | data[offset];
      offset++;
    }
    if (length < 0x80) {
      return null;
    }
  }

  if (offset + length > end) {
    return null;
  }
  return { tag, start: offset, end: offset + length, next: offset + length };
}

/**
 * Compares a DER OBJECT IDENTIFIER value with the rsaEncryption OID body.
 *
 * @param {Buffer} data The DER bytes.
 * @param {number} start The first value byte.
 * @param {number} end The byte after the last value byte.
 * @returns {boolean} True when the OID is 1.2.840.113549.1.1.1.
 */
function matchesOid(data, start, end) {
  if (end - start !== RSA_ENCRYPTION_OID.length) {
    return false;
  }
  for (let i = 0; i < RSA_ENCRYPTION_OID.length; i++) {
    if (data[start + i] !== RSA_ENCRYPTION_OID[i]) {
      return false;
    }
  }
  return true;
}
