// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  DeliverabilityFinding,
  DeliverabilityReport,
  DeliverabilitySeverity,
  DnsResult,
  DnsStatus,
  checkBulk,
  checkCampaign,
  checkDkim,
  checkDmarc,
  checkSpf,
  checkUnsubscribe,
} from "../src/index.js";
import { FakeDnsResolver } from "./fake-resolver.js";

const KEY_2048 = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAumq6sKr5LrhoDehuewpB8k0YZDZvGQPYXEIuv/3U1Kyi/c26R1Ut9WEbIr733mhDFHWjY7m+qbHzzcWS4ncQ6CjPHNC/geKWpo16kLd6VbwqL5J36N6CbF8IsLSK1gt70MbJGSSr+oDsQATwqiCE4WQMVo0f+56X+HQyIhyJ/QBkwUgxFtyTIM+5/0bMnAKFAU2c3+PHNPiqPwO9YEYErFXhc59gvuKzdQp7BoLxHleYG2pBd3yyLtmPFIRQwchMSSzpLBaKC+jkzJKMyk6PP3lGxaYBl4cs+nV1gDJZv73K3S2giqr70fcWu96icXirQLrUA7H4/H8sLJcf+mQ4bQIDAQAB";
const KEY_1024 = "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQCpCuJTcbV3PBKmcESL2LN4+ntbT7LGYDrFxqx3ir3aaT7EziqCWA7FNqXBJToX9QWrZfzJ1RZSxdYX82X4toa5d97ULxkDj/hqzBzT2FkiBfPNmtp6HVNUvY1Hzh7X/hwlWxX8ZGrGdt2Ih2VN0Np2QKdoBeL+pr1bP/X69u7IxQIDAQAB";
const KEY_768 = "MHwwDQYJKoZIhvcNAQEBBQADawAwaAJhAMt0OYwX2I1w28cGF53BJkSPj58/zD9dG/7HHwDe+S99k3J2nw8OJPKR5NGcoOuvcB3gZE6riLhw1A5cfUTqnz/Tv9ZDFsv7tP6y1a7Rr5TPXfOUeEQIO1s21oP/LO/4kwIDAQAB";

function ok(records) {
  return new DnsResult(DnsStatus.ok, records);
}

function errorReport() {
  const report = new DeliverabilityReport();
  report.add(new DeliverabilityFinding(
    "test.error",
    DeliverabilitySeverity.Error,
    "An error.",
    "evidence",
    "https://www.rfc-editor.org/rfc/rfc7208",
  ));
  return report;
}

/**
 * Proves a domain with no SPF record fails with the stable missing code.
 */
test("spf missing record reports missing", async () => {
  const report = await checkSpf("example.com", new FakeDnsResolver());

  assert.equal(report.findings.length, 1);
  assert.equal(report.findings[0].code, "spf.record.missing");
  assert.equal(report.passed, false);
});

/**
 * Proves a valid record with an include is accepted and reports the info finding.
 */
test("spf valid record with include is valid", async () => {
  const resolver = new FakeDnsResolver()
    .set("TXT", "example.com", ok(["v=spf1 include:_spf.example.net -all"]))
    .set("TXT", "_spf.example.net", ok(["v=spf1 ip4:192.0.2.10 -all"]));

  const report = await checkSpf("example.com", resolver);

  assert.equal(report.passed, true);
  assert.ok(report.findings.some((finding) => finding.code === "spf.valid"));
});

/**
 * Proves two SPF records are rejected, because RFC 7208 gives a permerror for more than one.
 */
test("spf two records reports multiple", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 -all", "v=spf1 ~all"]));

  const report = await checkSpf("example.com", resolver);

  assert.equal(report.findings[0].code, "spf.record.multiple");
  assert.equal(report.findings[0].evidence, "2 records");
});

/**
 * Proves a record without all or redirect is reported as a warning.
 */
test("spf no all reports warning", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 ip4:192.0.2.10"]));

  const report = await checkSpf("example.com", resolver);

  assert.equal(report.passed, true);
  const finding = report.findings.find((item) => item.code === "spf.all.missing");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
});

/**
 * Proves an include with no SPF record is reported where it is named.
 */
test("spf missing include names the target", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 include:missing.example.net -all"]));

  const report = await checkSpf("example.com", resolver);

  const finding = report.findings.find((item) => item.code === "spf.include.missing");
  assert.equal(finding.evidence, "missing.example.net");
});

/**
 * Proves more than 10 DNS lookups is an error, the limit RFC 7208 section 4.6.4 sets.
 */
test("spf eleven lookups reports limit", async () => {
  const includes = Array.from({ length: 11 }, (_, index) => `include:${String.fromCharCode(97 + index)}.example.net`);
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok([`v=spf1 ${includes.join(" ")} -all`]));
  for (let index = 0; index < 11; index++) {
    resolver.set("TXT", `${String.fromCharCode(97 + index)}.example.net`, ok(["v=spf1 ip4:192.0.2.10 -all"]));
  }

  const report = await checkSpf("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "spf.lookup.limit"));
});

/**
 * Proves an unknown mechanism is an error and names the token that is wrong.
 */
test("spf unknown mechanism reports token", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 nope:example.net -all"]));

  const report = await checkSpf("example.com", resolver);

  assert.equal(report.findings[0].code, "spf.mechanism.invalid");
  assert.equal(report.findings[0].evidence, "nope:example.net");
});

/**
 * Proves a valid 2048-bit selector is accepted and reports the info finding.
 */
test("dkim valid selector is valid", async () => {
  const resolver = new FakeDnsResolver().set(
    "TXT",
    "selector1._domainkey.example.com",
    ok([`v=DKIM1; k=rsa; p=${KEY_2048}`]),
  );

  const report = await checkDkim("example.com", ["selector1"], resolver);

  assert.equal(report.passed, true);
  assert.ok(report.findings.some((finding) => finding.code === "dkim.valid"));
});

/**
 * Proves a missing selector record is an error that names the name that was queried.
 */
test("dkim missing selector reports missing", async () => {
  const report = await checkDkim("example.com", ["selector1"], new FakeDnsResolver());

  assert.equal(report.findings[0].code, "dkim.record.missing");
  assert.equal(report.findings[0].evidence, "selector1._domainkey.example.com");
});

/**
 * Proves an empty p tag is reported as a revoked key, per RFC 6376 section 3.6.1.
 */
test("dkim empty key reports revoked", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "selector1._domainkey.example.com", ok(["v=DKIM1; k=rsa; p="]));

  const report = await checkDkim("example.com", ["selector1"], resolver);

  assert.equal(report.findings[0].code, "dkim.key.revoked");
});

/**
 * Proves a 768-bit RSA key is an error with the length in bits, the Yahoo floor.
 */
test("dkim short key reports too short", async () => {
  const resolver = new FakeDnsResolver().set(
    "TXT",
    "selector1._domainkey.example.com",
    ok([`v=DKIM1; k=rsa; p=${KEY_768}`]),
  );

  const report = await checkDkim("example.com", ["selector1"], resolver);

  const finding = report.findings.find((item) => item.code === "dkim.key.too-short");
  assert.equal(finding.evidence, "768 bits");
});

/**
 * Proves a 1024-bit key gets the length warning but no error, which the sender guidelines allow.
 */
test("dkim 1024 bit key warns but passes", async () => {
  const resolver = new FakeDnsResolver().set(
    "TXT",
    "selector1._domainkey.example.com",
    ok([`v=DKIM1; k=rsa; p=${KEY_1024}`]),
  );

  const report = await checkDkim("example.com", ["selector1"], resolver);

  assert.equal(report.passed, true);
  assert.ok(report.findings.some((finding) => finding.code === "dkim.key.short"));
});

/**
 * Proves a key marked t=y is reported, because a testing key is not trusted by receivers.
 */
test("dkim testing key reports testing", async () => {
  const resolver = new FakeDnsResolver().set(
    "TXT",
    "selector1._domainkey.example.com",
    ok([`v=DKIM1; t=y; k=rsa; p=${KEY_2048}`]),
  );

  const report = await checkDkim("example.com", ["selector1"], resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dkim.key.testing"));
});

/**
 * Proves the check refuses to run without a selector, instead of guessing a default name.
 */
test("dkim no selectors throws", async () => {
  await assert.rejects(() => checkDkim("example.com", [], new FakeDnsResolver()), TypeError);
});

/**
 * Proves a missing DMARC record fails with a code that names the name that was queried.
 */
test("dmarc missing record reports missing", async () => {
  const report = await checkDmarc("example.com", new FakeDnsResolver());

  assert.equal(report.findings[0].code, "dmarc.record.missing");
  assert.equal(report.findings[0].evidence, "_dmarc.example.com");
});

/**
 * Proves p=none is a warning with the exact JSON both stacks must write, the cross-stack fixture for #846.
 */
test("dmarc none policy writes shared json", async () => {
  const resolver = new FakeDnsResolver().set(
    "TXT",
    "_dmarc.example.com",
    ok(["v=DMARC1; p=none; rua=mailto:dmarc@example.com"]),
  );

  const report = await checkDmarc("example.com", resolver);

  assert.equal(
    JSON.stringify(report),
    "{\"passed\":true,\"errorCount\":0,\"warningCount\":1,\"infoCount\":1,\"findings\":["
      + "{\"code\":\"dmarc.policy.none\",\"severity\":\"warning\",\"message\":\"The DMARC policy is none, so failing mail is only reported.\",\"evidence\":\"p=none\",\"docUrl\":\"https://support.google.com/a/answer/81126\"},"
      + "{\"code\":\"dmarc.valid\",\"severity\":\"info\",\"message\":\"The DMARC record is valid.\",\"evidence\":\"v=DMARC1; p=none; rua=mailto:dmarc@example.com\",\"docUrl\":\"https://www.rfc-editor.org/rfc/rfc7489\"}"
      + "]}",
  );
});

/**
 * Proves a policy with an unknown value is an error rather than being read as a pass.
 */
test("dmarc unknown policy reports invalid", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=drop; rua=mailto:dmarc@example.com"]));

  const report = await checkDmarc("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dmarc.policy.invalid"));
});

/**
 * Proves a partial percentage is reported, because most receivers then only apply the policy to some mail.
 */
test("dmarc partial percent reports warning", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject; pct=50; rua=mailto:dmarc@example.com"]));

  const report = await checkDmarc("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dmarc.pct.partial"));
});

/**
 * Proves a record without rua is reported, because no aggregate report then reaches the domain.
 */
test("dmarc no rua reports warning", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject"]));

  const report = await checkDmarc("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dmarc.rua.missing"));
});

/**
 * Proves an rua value that is not a mailto URI is an error and names the bad value.
 */
test("dmarc bad rua reports invalid", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject; rua=https://example.com/dmarc"]));

  const report = await checkDmarc("example.com", resolver);

  const finding = report.findings.find((item) => item.code === "dmarc.rua.invalid");
  assert.equal(finding.evidence, "https://example.com/dmarc");
});

/**
 * Proves an alignment tag other than r or s is an error.
 */
test("dmarc bad alignment reports invalid", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject; adkim=x; rua=mailto:dmarc@example.com"]));

  const report = await checkDmarc("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dmarc.alignment.invalid"));
});

/**
 * Proves a subdomain policy with an unknown value is an error.
 */
test("dmarc bad subdomain policy reports invalid", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject; sp=drop; rua=mailto:dmarc@example.com"]));

  const report = await checkDmarc("example.com", resolver);

  assert.ok(report.findings.some((finding) => finding.code === "dmarc.subdomain.policy.invalid"));
});

function headers(listUnsubscribe, post, signature) {
  const result = {};
  if (listUnsubscribe !== null) result["List-Unsubscribe"] = listUnsubscribe;
  if (post !== null) result["List-Unsubscribe-Post"] = post;
  if (signature !== null) result["DKIM-Signature"] = signature;
  return result;
}

/**
 * Proves a complete, signed set of headers is accepted and reports the info finding.
 */
test("unsubscribe valid headers is valid", () => {
  const report = checkUnsubscribe(headers(
    "<https://example.com/unsubscribe?id=1>",
    "List-Unsubscribe=One-Click",
    "v=1; a=rsa-sha256; d=example.com; s=selector1; h=from:to:list-unsubscribe:list-unsubscribe-post;",
  ));

  assert.equal(report.passed, true);
  assert.ok(report.findings.some((finding) => finding.code === "unsub.valid"));
});

/**
 * Proves a message without List-Unsubscribe fails with the stable missing code.
 */
test("unsubscribe no header reports missing", () => {
  const report = checkUnsubscribe(headers(null, null, null));

  assert.equal(report.findings[0].code, "unsub.header.missing");
});

/**
 * Proves a mailto-only header is reported, because RFC 8058 one-click needs an https URI.
 */
test("unsubscribe mailto only reports https missing", () => {
  const report = checkUnsubscribe(headers(
    "<mailto:unsubscribe@example.com>",
    "List-Unsubscribe=One-Click",
    "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;",
  ));

  assert.equal(report.findings[0].code, "unsub.https.missing");
});

/**
 * Proves a missing List-Unsubscribe-Post header is an error, the RFC 8058 one-click signal.
 */
test("unsubscribe no post header reports one click missing", () => {
  const report = checkUnsubscribe(headers(
    "<https://example.com/unsubscribe>",
    null,
    "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;",
  ));

  assert.equal(report.findings[0].code, "unsub.one-click.missing");
});

/**
 * Proves a Post header with the wrong value is an error that names the value.
 */
test("unsubscribe wrong post value reports invalid", () => {
  const report = checkUnsubscribe(headers(
    "<https://example.com/unsubscribe>",
    "List-Unsubscribe=Two-Click",
    "v=1; h=from:to:list-unsubscribe:list-unsubscribe-post;",
  ));

  assert.equal(report.findings[0].code, "unsub.one-click.invalid");
  assert.equal(report.findings[0].evidence, "List-Unsubscribe=Two-Click");
});

/**
 * Proves a DKIM signature that does not cover both headers is reported, as RFC 8058 requires.
 */
test("unsubscribe signature without both headers reports dkim", () => {
  const report = checkUnsubscribe(headers(
    "<https://example.com/unsubscribe>",
    "List-Unsubscribe=One-Click",
    "v=1; h=from:to:subject;",
  ));

  assert.equal(report.findings[0].code, "unsub.dkim.missing");
});

/**
 * Proves a clean set of checks with a good profile scores 100.
 */
test("bulk all pass scores 100", () => {
  const empty = new DeliverabilityReport();

  const result = checkBulk(empty, empty, empty, empty, { spamRatePercent: 0.05, tlsEnabled: true, reverseDnsValid: true });

  assert.equal(result.score, 100);
  assert.equal(result.report.passed, true);
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.score"));
});

/**
 * Proves each failing authentication check costs 20 points and names its own code.
 */
test("bulk three failing areas scores 40", () => {
  const empty = new DeliverabilityReport();
  const failed = errorReport();

  const result = checkBulk(failed, failed, failed, empty, { spamRatePercent: 0.05, tlsEnabled: true, reverseDnsValid: true });

  assert.equal(result.score, 40);
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.spf.failed"));
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.dkim.failed"));
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.dmarc.failed"));
});

/**
 * Proves a spam rate at 0.30 percent is an error, the Gmail and Yahoo threshold.
 */
test("bulk spam rate at threshold is error", () => {
  const empty = new DeliverabilityReport();

  const result = checkBulk(empty, empty, empty, empty, { spamRatePercent: 0.3, tlsEnabled: true, reverseDnsValid: true });

  const finding = result.report.findings.find((item) => item.code === "readiness.spam-rate.high");
  assert.equal(finding.evidence, "0.30 percent");
  assert.equal(result.score, 80);
});

/**
 * Proves a spam rate from 0.10 to 0.29 percent is a warning, not an error.
 */
test("bulk spam rate elevated is warning", () => {
  const empty = new DeliverabilityReport();

  const result = checkBulk(empty, empty, empty, empty, { spamRatePercent: 0.12, tlsEnabled: true, reverseDnsValid: true });

  assert.equal(result.report.passed, true);
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.spam-rate.elevated"));
});

/**
 * Proves a missing reverse DNS and TLS each cost 5 points and warn.
 */
test("bulk no reverse dns or tls scores 90", () => {
  const empty = new DeliverabilityReport();

  const result = checkBulk(empty, empty, empty, empty, { spamRatePercent: 0.05, tlsEnabled: false, reverseDnsValid: false });

  assert.equal(result.score, 90);
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.reverse-dns.missing"));
  assert.ok(result.report.findings.some((finding) => finding.code === "readiness.tls.missing"));
});

/**
 * Proves an audit without a profile skips those checks with an info finding, never assuming a value.
 */
test("bulk no profile skips with info", () => {
  const empty = new DeliverabilityReport();

  const result = checkBulk(empty, empty, empty, empty, null);

  assert.equal(result.score, 100);
  const finding = result.report.findings.find((item) => item.code === "readiness.profile.skipped");
  assert.equal(finding.severity, DeliverabilitySeverity.Info);
});

/**
 * Proves a spam rate outside 0-100 is rejected instead of being clamped.
 */
test("bulk spam rate above 100 throws", () => {
  const empty = new DeliverabilityReport();

  assert.throws(() => checkBulk(empty, empty, empty, empty, { spamRatePercent: 101, tlsEnabled: true, reverseDnsValid: true }), TypeError);
});

