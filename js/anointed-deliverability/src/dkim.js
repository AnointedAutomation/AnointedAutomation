// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";
import { normalizeName } from "./spf.js";
import { parseTags } from "./records.js";

/**
 * Checks DKIM selector records against RFC 6376: each selector has a record at
 * `<selector>._domainkey.<domain>`, the record names a key that is not revoked or only for testing, and an RSA key is
 * long enough for the bulk senders.
 *
 * @param {string} domain The signing domain.
 * @param {string[]} selectors The selectors to read; at least one is required.
 * @param {import("./dns.js").DnsResolver} resolver The resolver every TXT lookup goes through.
 * @returns {Promise<DeliverabilityReport>} The findings.
 * @throws {TypeError} The domain, selectors or resolver is missing.
 */
export async function checkDkim(domain, selectors, resolver) {
  if (typeof domain !== "string" || domain.trim() === "") {
    throw new TypeError("A domain is required.");
  }
  if (!Array.isArray(selectors)) {
    throw new TypeError("Selectors must be an array.");
  }
  if (selectors.length === 0) {
    throw new TypeError("At least one selector is required.");
  }
  if (typeof resolver !== "object" || resolver === null) {
    throw new TypeError("A resolver is required.");
  }

  const name = normalizeName(domain);
  const report = new DeliverabilityReport();

  for (const raw of selectors) {
    if (typeof raw !== "string" || raw.trim() === "") {
      throw new TypeError("A selector is required.");
    }
    await checkSelector(name, raw.trim().toLowerCase(), resolver, report);
  }

  return report;
}

async function checkSelector(domain, selector, resolver, report) {
  const queryName = `${selector}._domainkey.${domain}`;
  const answer = await resolver.queryTxt(queryName);
  const records = answer.records.map((record) => record.trim());

  if (records.length === 0) {
    report.add(new DeliverabilityFinding("dkim.record.missing", DeliverabilitySeverity.Error, "The DKIM selector record does not exist.", queryName, Docs.dkim));
    return;
  }

  const record = selectKeyRecord(records);
  if (record.toLowerCase().startsWith("v=") && !record.toLowerCase().startsWith("v=dkim1")) {
    report.add(new DeliverabilityFinding("dkim.version.invalid", DeliverabilitySeverity.Error, "The DKIM key record must start with v=DKIM1.", record, Docs.dkim));
    return;
  }

  const tags = parseTags(record);
  if (!tags.has("p")) {
    report.add(new DeliverabilityFinding("dkim.key.missing", DeliverabilitySeverity.Error, "The DKIM key record has no p tag.", record, Docs.dkim));
    return;
  }
  const key = tags.get("p");
  if (key === "") {
    report.add(new DeliverabilityFinding("dkim.key.revoked", DeliverabilitySeverity.Error, "The DKIM key is revoked because p is empty.", record, Docs.dkim));
    return;
  }

  const keyType = tags.get("k");
  const isRsa = keyType === undefined || keyType.toLowerCase() === "rsa";
  if (!isRsa) {
    report.add(new DeliverabilityFinding("dkim.key.type", DeliverabilitySeverity.Warning, "The DKIM key type is not rsa, so this check cannot measure it.", `k=${keyType}`, Docs.dkim));
  }

  const flags = tags.get("t");
  if (flags !== undefined && flags.toLowerCase().includes("y")) {
    report.add(new DeliverabilityFinding("dkim.key.testing", DeliverabilitySeverity.Warning, "The DKIM key is marked for testing with t=y.", record, Docs.dkim));
  }

  if (isRsa) {
    const bits = rsaKeyBits(key);
    if (bits === 0) {
      report.add(new DeliverabilityFinding("dkim.key.malformed", DeliverabilitySeverity.Error, "The DKIM public key is not a valid RSA key.", record, Docs.dkim));
      return;
    }
    if (bits < 1024) {
      report.add(new DeliverabilityFinding("dkim.key.too-short", DeliverabilitySeverity.Error, "The DKIM RSA key is shorter than 1024 bits.", `${bits} bits`, Docs.yahoo));
    } else if (bits < 2048) {
      report.add(new DeliverabilityFinding("dkim.key.short", DeliverabilitySeverity.Warning, "The DKIM RSA key is shorter than 2048 bits.", `${bits} bits`, Docs.dkim));
    }
  }

  if (report.errorCount === 0) {
    report.add(new DeliverabilityFinding("dkim.valid", DeliverabilitySeverity.Info, "The DKIM selector record is valid.", record, Docs.dkim));
  }
}

function selectKeyRecord(records) {
  for (const record of records) {
    if (record.toLowerCase().startsWith("v=dkim1")) {
      return record;
    }
  }
  for (const record of records) {
    if (record.toLowerCase().includes("p=")) {
      return record;
    }
  }
  return records[0];
}

/**
 * Decodes the SubjectPublicKeyInfo in `p=` and returns the RSA modulus length in bits.
 *
 * @param {string} base64 The base64 key text.
 * @returns {number} The modulus length in bits, or 0 when the value is not a valid RSA public key.
 */
export function rsaKeyBits(base64) {
  const der = Buffer.from(base64.replace(/[\s]/g, ""), "base64");
  if (der.length === 0) {
    return 0;
  }

  const outer = readTag(der, 0, 0x30);
  if (outer === null) {
    return 0;
  }
  let offset = outer.content;
  const outerEnd = outer.content + outer.length;
  if (outerEnd > der.length) {
    return 0;
  }

  const algorithm = readTag(der, offset, 0x30);
  if (algorithm === null) {
    return 0;
  }
  offset = algorithm.content + algorithm.length;
  if (offset >= outerEnd) {
    return 0;
  }

  const bitString = readTag(der, offset, 0x03);
  if (bitString === null || bitString.length < 2) {
    return 0;
  }
  offset = bitString.content + 1;

  const sequence = readTag(der, offset, 0x30);
  if (sequence === null || sequence.length <= 0) {
    return 0;
  }
  offset = sequence.content;

  const modulus = readTag(der, offset, 0x02);
  if (modulus === null || modulus.length <= 0) {
    return 0;
  }
  if (modulus.content + modulus.length > der.length) {
    return 0;
  }

  let start = modulus.content;
  let length = modulus.length;
  while (length > 1 && der[start] === 0) {
    start++;
    length--;
  }

  const bits = length * 8;
  const leading = der[start];
  let shift = 0;
  while (shift < 8 && (leading & (0x80 >> shift)) === 0) {
    shift++;
  }
  return bits - shift;
}

function readTag(buffer, offset, expected) {
  if (offset >= buffer.length || buffer[offset] !== expected) {
    return null;
  }
  let position = offset + 1;
  if (position >= buffer.length) {
    return null;
  }
  const first = buffer[position];
  position++;
  if (first < 0x80) {
    return { length: first, content: position };
  }

  const count = first & 0x7f;
  if (count === 0 || count > 4 || position + count > buffer.length) {
    return null;
  }
  let length = 0;
  for (let i = 0; i < count; i++) {
    length = (length << 8) | buffer[position];
    position++;
  }
  return { length, content: position };
}
