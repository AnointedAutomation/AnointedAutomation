// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkUnsubscribeHeaders, MessageKind, parseHeaderBlock } from "../src/unsubscribe.js";

const COMPLETE = [
  ["From", "news@example.com"],
  ["List-Unsubscribe", "<https://example.com/unsubscribe>"],
  ["List-Unsubscribe-Post", "List-Unsubscribe=One-Click"],
  ["DKIM-Signature", "v=1; a=rsa-sha256; d=example.com; h=from:list-unsubscribe:list-unsubscribe-post; b=abc"],
];

const codes = (result) => result.findings.map((finding) => finding.code);

// Proves a marketing message with both headers, one https URI and a covering signature is one-click ready.
test("Correct_OneClickReady", () => {
  const result = checkUnsubscribeHeaders(COMPLETE, MessageKind.Marketing);

  assert.equal(result.oneClickReady, true);
  assert.deepEqual(result.unsubscribeUris, ["https://example.com/unsubscribe"]);
  assert.deepEqual(codes(result), ["unsub.signature-not-verified"]);
});

// Proves a marketing message without List-Unsubscribe-Post reports the missing post header.
test("MissingPost_Error", () => {
  const headers = COMPLETE.filter((pair) => pair[0] !== "List-Unsubscribe-Post");

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.equal(result.oneClickReady, false);
  assert.ok(codes(result).includes("unsub.no-post-header"));
});

// Proves an http-only URI is one https error and one http warning, and the message is not ready.
test("HttpOnly_NoHttpsErrorAndHttpWarning", () => {
  const headers = [
    ["List-Unsubscribe", "<http://example.com/unsubscribe>"],
    ["List-Unsubscribe-Post", "List-Unsubscribe=One-Click"],
    ["DKIM-Signature", COMPLETE[3][1]],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.deepEqual(codes(result).sort(), ["unsub.http-uri", "unsub.no-https", "unsub.signature-not-verified"]);
  assert.equal(result.oneClickReady, false);
});

// Proves the post token is case-sensitive, so a lower-case spelling is an error.
test("WrongPostValueCase_PostValueError", () => {
  const headers = COMPLETE.filter((pair) => pair[0] !== "List-Unsubscribe-Post").concat([
    ["List-Unsubscribe-Post", "list-unsubscribe=one-click"],
  ]);

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.ok(codes(result).includes("unsub.post-value"));
});

// Proves a signature whose h= tag lists only List-Unsubscribe does not cover both headers.
test("NotInH_NotSignedError", () => {
  const headers = [
    COMPLETE[1],
    COMPLETE[2],
    ["DKIM-Signature", "v=1; h=from:list-unsubscribe; b=abc"],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.ok(codes(result).includes("unsub.not-signed"));
  assert.equal(result.oneClickReady, false);
});

// Proves folding whitespace around the '=' in the h= tag still names the tag, as RFC 6376 section 3.2 allows.
test("SpacedTagEquals_Covered", () => {
  const headers = [
    COMPLETE[1],
    COMPLETE[2],
    ["DKIM-Signature", "v=1; h = list-unsubscribe : list-unsubscribe-post ; b=abc"],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.deepEqual(codes(result), ["unsub.signature-not-verified"]);
  assert.equal(result.oneClickReady, true);
});

// Proves a folded header line is unfolded before the value is read, so the second line belongs to the first.
test("FoldedHeader_Unfolded", () => {
  const raw = `From: news@example.com
List-Unsubscribe: <https://example.com/unsubscribe>,
 <https://example.com/second>
List-Unsubscribe-Post: List-Unsubscribe=One-Click
DKIM-Signature: v=1; h=list-unsubscribe:list-unsubscribe-post; b=abc
`;

  const parsed = parseHeaderBlock(raw);
  const result = checkUnsubscribeHeaders(raw, MessageKind.Marketing);

  assert.equal(parsed[1][1], "<https://example.com/unsubscribe>, <https://example.com/second>");
  assert.deepEqual(result.unsubscribeUris, ["https://example.com/unsubscribe", "https://example.com/second"]);
});

// Proves two https URIs are an info note, not an error, so the message stays ready.
test("TwoHttps_Info", () => {
  const headers = [
    ["List-Unsubscribe", "<https://example.com/a>, <https://example.com/b>"],
    COMPLETE[2],
    COMPLETE[3],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.ok(codes(result).includes("unsub.multiple-https"));
  assert.equal(result.findings.find((finding) => finding.code === "unsub.multiple-https").severity, "info");
  assert.equal(result.oneClickReady, true);
});

// Proves header names are matched without regard to case.
test("MixedCaseNames_Matched", () => {
  const headers = [
    ["list-UNSUBSCRIBE", "<https://example.com/unsubscribe>"],
    ["LIST-unsubscribe-POST", "List-Unsubscribe=One-Click"],
    ["dkim-SIGNATURE", COMPLETE[3][1]],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.deepEqual(result.unsubscribeUris, ["https://example.com/unsubscribe"]);
  assert.equal(result.oneClickReady, true);
});

// Proves a transactional message with no unsubscribe headers has no findings, because it does not need them.
test("Transactional_NoHeaders_NoFindings", () => {
  const result = checkUnsubscribeHeaders([["From", "billing@example.com"]], MessageKind.Transactional);

  assert.deepEqual(codes(result), []);
  assert.equal(result.oneClickReady, false);
});

// Proves the undetermined message kind is rejected rather than read as transactional.
test("KindNone_Throws", () => {
  assert.throws(() => checkUnsubscribeHeaders(COMPLETE, MessageKind.None), /A message kind of marketing or transactional is required/u);
});

// Proves text outside the angle brackets is a syntax error and the URIs stop there.
test("GarbageOutsideBrackets_SyntaxError", () => {
  const headers = [["List-Unsubscribe", "https://example.com/unsubscribe"]];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.ok(codes(result).includes("unsub.syntax"));
  assert.deepEqual(result.unsubscribeUris, []);
});

// Proves a marketing message with no unsubscribe headers reports all three errors: missing, no post and no signature.
test("MarketingNoHeaders_ThreeErrors", () => {
  const result = checkUnsubscribeHeaders("From: news@example.com\n", MessageKind.Marketing);

  assert.deepEqual(codes(result), ["unsub.missing", "unsub.no-dkim-signature", "unsub.no-post-header"]);
  assert.equal(result.findings.filter((finding) => finding.severity === "error").length, 3);
});

// Proves two List-Unsubscribe headers are one duplicate error, and both URIs are read.
test("DuplicateHeaders_DuplicateError", () => {
  const headers = [
    ["List-Unsubscribe", "<https://example.com/a>"],
    ["List-Unsubscribe", "<https://example.com/b>"],
    COMPLETE[2],
    COMPLETE[3],
  ];

  const result = checkUnsubscribeHeaders(headers, MessageKind.Marketing);

  assert.ok(codes(result).includes("unsub.duplicate-header"));
  assert.deepEqual(result.unsubscribeUris, ["https://example.com/a", "https://example.com/b"]);
});

// Proves the list input and the raw header block give the same verdict, so a parser cannot change the answer.
test("ListInput_SameVerdictAsRaw", () => {
  const raw = COMPLETE.map(([name, value]) => `${name}: ${value}`).join("\n") + "\n";

  const fromRaw = checkUnsubscribeHeaders(raw, MessageKind.Marketing);
  const fromList = checkUnsubscribeHeaders(COMPLETE, MessageKind.Marketing);

  assert.deepEqual(fromRaw, fromList);
});
