// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkUnsubscribe, DeliverabilitySeverity, MessageKind } from "../src/index.js";

// Covers #841: the List-Unsubscribe, List-Unsubscribe-Post and DKIM coverage checks per RFC 2369 and RFC 8058. Every
// test works on header text or a list, so no test touches the network. The cases are the .NET
// UnsubscribeHeaderCheckerTests, so both stacks answer the same message the same way.

// Proves a marketing message with an https URI, a mailto URI, the exact one-click token and a signature that covers
// both headers passes with no error, is one-click ready, and reports that the signature is not verified.
test("correct one-click message is ready with an info note", () => {
  const result = checkUnsubscribe(
    "From: sender@example.com\r\n"
      + "List-Unsubscribe: <https://example.com/unsubscribe?token=1>, <mailto:unsubscribe@example.com>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; a=rsa-sha256; d=example.com; s=sel; h=from:to:subject:list-unsubscribe:list-unsubscribe-post; bh=abc; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(result.oneClickReady, true);
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
  assert.equal(result.unsubscribeUris.length, 2);
  assert.equal(result.unsubscribeUris[0], "https://example.com/unsubscribe?token=1");
  assert.equal(result.unsubscribeUris[1], "mailto:unsubscribe@example.com");
  assert.equal(required(result, "unsub.signature-not-verified").severity, DeliverabilitySeverity.Info);
});

// Proves a marketing message without the post header is an error and is not one-click ready.
test("a marketing message without the post header is an error", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(result.oneClickReady, false);
  assert.equal(required(result, "unsub.no-post-header").severity, DeliverabilitySeverity.Error);
});

// Proves an http only URI is an error for the missing https entry and a warning for the insecure scheme, so the sender
// sees both problems.
test("an http only URI is a no-https error and an http warning", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <http://example.com/unsubscribe>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(required(result, "unsub.no-https").severity, DeliverabilitySeverity.Error);
  assert.equal(required(result, "unsub.http-uri").severity, DeliverabilitySeverity.Warning);
  assert.equal(result.oneClickReady, false);
});

// Proves the post token is case-sensitive, so a lower-case copy is an error.
test("a lower-case post token is a post-value error", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
      + "List-Unsubscribe-Post: list-unsubscribe=one-click\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  const finding = required(result, "unsub.post-value");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(finding.evidence, "list-unsubscribe=one-click");
  assert.equal(result.oneClickReady, false);
});

// Proves a signature whose h= tag omits both unsubscribe headers is an error for marketing mail, because a client
// cannot trust the unsubscribe link.
test("a signature without the unsubscribe headers is a not-signed error", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h=from:to:subject; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(required(result, "unsub.not-signed").severity, DeliverabilitySeverity.Error);
  assert.equal(result.oneClickReady, false);
});

// Proves an h= tag written with whitespace around the '=' (RFC 6376 section 3.2 allows it) still counts as coverage, so
// a correct message is not reported as unsigned.
test("a spaced h= tag still covers the unsubscribe headers", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h = from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(result.oneClickReady, true);
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
  assert.equal(required(result, "unsub.signature-not-verified").severity, DeliverabilitySeverity.Info);
});

// Proves a folded URI is joined before parsing, so a link split over two lines is read whole.
test("a folded header is unfolded before parsing", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe/a,\r\n b>, <mailto:unsubscribe@example.com>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(result.unsubscribeUris.length, 2);
  assert.equal(result.unsubscribeUris[0], "https://example.com/unsubscribe/a, b");
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
});

// Proves a second https URI is information, because a mail client uses the first.
test("two https URIs are an info note", () => {
  const result = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/a>, <https://example.com/b>, <mailto:unsubscribe@example.com>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(required(result, "unsub.multiple-https").severity, DeliverabilitySeverity.Info);
  assert.equal(result.oneClickReady, true);
});

// Proves header names are matched whatever their case, while the post value keeps its exact case, so a message with
// mixed-case names still passes.
test("mixed-case header names are matched", () => {
  const result = checkUnsubscribe(
    "LIST-UNSUBSCRIBE: <https://example.com/unsubscribe>\r\n"
      + "list-unsubscribe-POST: List-Unsubscribe=One-Click\r\n"
      + "DKIM-SIGNATURE: v=1; h=From:LIST-UNSUBSCRIBE:List-Unsubscribe-Post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(result.oneClickReady, true);
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
});

// Proves a transactional message with neither header produces no finding, because one-click unsubscribe is not
// required for it.
test("a transactional message with no headers has no findings", () => {
  const result = checkUnsubscribe("From: sender@example.com\r\nSubject: Your receipt\r\n\r\nBody text.\r\n", MessageKind.Transactional);

  assert.equal(result.findings.length, 0);
  assert.equal(result.oneClickReady, false);
});

// Proves the undetermined kind is refused, so a caller must say what kind of mail it is.
test("the undetermined kind is refused", () => {
  assert.throws(() => checkUnsubscribe("List-Unsubscribe: <https://example.com/unsubscribe>\r\n", MessageKind.None), /A message kind is required/);
});

// Proves a bare URI with no angle brackets is a syntax error, because RFC 2369 requires <URI> entries.
test("a bare URI is a syntax error", () => {
  const result = checkUnsubscribe("List-Unsubscribe: https://example.com/unsubscribe\r\n", MessageKind.Marketing);

  assert.equal(required(result, "unsub.syntax").severity, DeliverabilitySeverity.Error);
  assert.equal(result.unsubscribeUris.length, 0);
});

// Proves a marketing message with no unsubscribe headers at all reports the missing header, the missing post header and
// the missing signature, so the sender sees every gap at once.
test("a marketing message with no headers reports three errors", () => {
  const result = checkUnsubscribe("From: sender@example.com\r\n\r\nBody text.\r\n", MessageKind.Marketing);

  assert.equal(countOf(result, DeliverabilitySeverity.Error), 3);
  assert.equal(result.oneClickReady, false);
  required(result, "unsub.missing");
  required(result, "unsub.no-post-header");
  required(result, "unsub.no-dkim-signature");
});

// Proves two List-Unsubscribe headers are an error, because RFC 2369 allows one, and the URIs of both are still
// reported in order.
test("duplicate headers are an error and both URIs are reported", () => {
  const headers = [
    { name: "List-Unsubscribe", value: "<https://example.com/a>" },
    { name: "List-Unsubscribe", value: "<https://example.com/b>" },
    { name: "List-Unsubscribe-Post", value: "List-Unsubscribe=One-Click" },
    { name: "DKIM-Signature", value: "v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def" },
  ];

  const result = checkUnsubscribe(headers, MessageKind.Marketing);

  assert.equal(required(result, "unsub.duplicate-header").severity, DeliverabilitySeverity.Error);
  assert.equal(result.unsubscribeUris.length, 2);
  assert.equal(result.unsubscribeUris[0], "https://example.com/a");
  assert.equal(result.unsubscribeUris[1], "https://example.com/b");
  assert.equal(result.oneClickReady, false);
});

// Proves the name and value list gives the same verdict as the raw text for the same headers, so a caller that already
// parsed its message gets the same answer.
test("a header list gives the same verdict as raw text", () => {
  const headers = [
    ["List-Unsubscribe", "<https://example.com/unsubscribe>, <mailto:u@example.com>"],
    ["List-Unsubscribe-Post", "List-Unsubscribe=One-Click"],
    ["DKIM-Signature", "v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def"],
  ];

  const fromList = checkUnsubscribe(headers, MessageKind.Marketing);
  const fromRaw = checkUnsubscribe(
    "List-Unsubscribe: <https://example.com/unsubscribe>, <mailto:u@example.com>\r\n"
      + "List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n"
      + "DKIM-Signature: v=1; h=from:list-unsubscribe:list-unsubscribe-post; b=def\r\n",
    MessageKind.Marketing,
  );

  assert.equal(fromList.oneClickReady, true);
  assert.equal(fromList.oneClickReady, fromRaw.oneClickReady);
  assert.deepEqual(fromList.unsubscribeUris, fromRaw.unsubscribeUris);
  assert.equal(fromList.findings.length, fromRaw.findings.length);
});

function required(result, code) {
  const finding = result.findings.find((candidate) => candidate.code === code);
  assert.ok(finding, `no finding has the code ${code}`);
  return finding;
}

function countOf(result, severity) {
  return result.findings.filter((finding) => finding.severity === severity).length;
}
