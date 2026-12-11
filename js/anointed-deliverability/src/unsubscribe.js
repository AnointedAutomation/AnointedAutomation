// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";
import { parseTags } from "./records.js";

/**
 * Checks the unsubscribe headers of one message against RFC 2369 and RFC 8058.
 *
 * @param {Record<string, string>} headers The message headers; names are matched case-insensitively.
 * @returns {DeliverabilityReport} The findings.
 * @throws {TypeError} The headers are missing.
 */
export function checkUnsubscribe(headers) {
  if (typeof headers !== "object" || headers === null || Array.isArray(headers)) {
    throw new TypeError("Headers must be an object.");
  }

  const report = new DeliverabilityReport();
  const listUnsubscribe = readHeader(headers, "list-unsubscribe");
  if (listUnsubscribe === null) {
    report.add(new DeliverabilityFinding("unsub.header.missing", DeliverabilitySeverity.Error, "The message has no List-Unsubscribe header.", "List-Unsubscribe", Docs.listUnsubscribe));
    return report;
  }

  if (!hasHttpsUri(listUnsubscribe)) {
    report.add(new DeliverabilityFinding("unsub.https.missing", DeliverabilitySeverity.Error, "List-Unsubscribe has no https URI.", listUnsubscribe, Docs.oneClick));
  }

  const post = readHeader(headers, "list-unsubscribe-post");
  if (post === null) {
    report.add(new DeliverabilityFinding("unsub.one-click.missing", DeliverabilitySeverity.Error, "The message has no List-Unsubscribe-Post header.", "List-Unsubscribe-Post", Docs.oneClick));
  } else if (post.trim().toLowerCase() !== "list-unsubscribe=one-click") {
    report.add(new DeliverabilityFinding("unsub.one-click.invalid", DeliverabilitySeverity.Error, "List-Unsubscribe-Post must be List-Unsubscribe=One-Click.", post.trim(), Docs.oneClick));
  }

  const signature = readHeader(headers, "dkim-signature");
  if (signature === null || !coversBothHeaders(signature)) {
    report.add(new DeliverabilityFinding("unsub.dkim.missing", DeliverabilitySeverity.Error, "No DKIM-Signature covers List-Unsubscribe and List-Unsubscribe-Post.", "DKIM-Signature", Docs.oneClick));
  }

  if (report.errorCount === 0) {
    report.add(new DeliverabilityFinding("unsub.valid", DeliverabilitySeverity.Info, "The unsubscribe headers are valid.", listUnsubscribe, Docs.oneClick));
  }

  return report;
}

function readHeader(headers, name) {
  for (const [key, value] of Object.entries(headers)) {
    if (key.trim().toLowerCase() === name && typeof value === "string" && value.trim() !== "") {
      return value;
    }
  }
  return null;
}

function hasHttpsUri(value) {
  let start = 0;
  while (start < value.length) {
    const open = value.indexOf("<", start);
    if (open < 0) {
      return false;
    }
    const close = value.indexOf(">", open + 1);
    if (close < 0) {
      return false;
    }
    const uri = value.slice(open + 1, close).trim();
    if (uri.toLowerCase().startsWith("https://")) {
      return true;
    }
    start = close + 1;
  }
  return false;
}

function coversBothHeaders(signature) {
  for (const line of signature.split("\n")) {
    const tags = parseTags(line);
    if (!tags.has("h")) {
      continue;
    }
    const names = tags.get("h").split(":").map((name) => name.trim().toLowerCase());
    if (names.includes("list-unsubscribe") && names.includes("list-unsubscribe-post")) {
      return true;
    }
  }
  return false;
}
