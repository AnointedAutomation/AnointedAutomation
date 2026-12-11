// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { DnsResult, DnsStatus, audit, checkSpf } from "../src/index.js";
import { FakeDnsResolver } from "./fake-resolver.js";

const KEY_2048 = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAumq6sKr5LrhoDehuewpB8k0YZDZvGQPYXEIuv/3U1Kyi/c26R1Ut9WEbIr733mhDFHWjY7m+qbHzzcWS4ncQ6CjPHNC/geKWpo16kLd6VbwqL5J36N6CbF8IsLSK1gt70MbJGSSr+oDsQATwqiCE4WQMVo0f+56X+HQyIhyJ/QBkwUgxFtyTIM+5/0bMnAKFAU2c3+PHNPiqPwO9YEYErFXhc59gvuKzdQp7BoLxHleYG2pBd3yyLtmPFIRQwchMSSzpLBaKC+jkzJKMyk6PP3lGxaYBl4cs+nV1gDJZv73K3S2giqr70fcWu96icXirQLrUA7H4/H8sLJcf+mQ4bQIDAQAB";

function ok(records) {
  return new DnsResult(DnsStatus.ok, records);
}

function headers() {
  return {
    "List-Unsubscribe": "<https://example.com/unsubscribe?id=1>",
    "List-Unsubscribe-Post": "List-Unsubscribe=One-Click",
    "DKIM-Signature": "v=1; a=rsa-sha256; d=example.com; s=selector1; h=from:to:list-unsubscribe:list-unsubscribe-post;",
  };
}

function completeResolver() {
  return new FakeDnsResolver()
    .set("TXT", "example.com", ok(["v=spf1 include:_spf.example.net -all"]))
    .set("TXT", "_spf.example.net", ok(["v=spf1 ip4:192.0.2.10 -all"]))
    .set("TXT", "selector1._domainkey.example.com", ok([`v=DKIM1; k=rsa; p=${KEY_2048}`]))
    .set("TXT", "_dmarc.example.com", ok(["v=DMARC1; p=reject; rua=mailto:dmarc@example.com"]));
}

function campaign() {
  return {
    brand: "Grace Chapel",
    useCase: "Marketing",
    description: "Weekly prayer reminders and event notices for our congregation.",
    sampleMessages: [
      "Grace Chapel: service at 10am. Reply HELP, STOP to opt out.",
      "Grace Chapel: event tonight. Reply HELP, STOP to opt out.",
    ],
    optInDescription: "Members text JOIN to 55555 and agree to receive weekly reminders.",
    privacyPolicyUrl: "https://example.com/privacy",
    frequency: "Up to 4 messages per month.",
    dataSharingStatement: "We do not share mobile information with third parties.",
  };
}

/**
 * Proves a domain with every record and header ready passes with a score of 100.
 */
test("audit complete fixture passes", async () => {
  const result = await audit(
    "example.com",
    {
      selectors: ["selector1"],
      headers: headers(),
      profile: { spamRatePercent: 0.02, tlsEnabled: true, reverseDnsValid: true },
      campaign: campaign(),
    },
    completeResolver(),
  );

  assert.equal(result.passed, true, result.toText());
  assert.equal(result.score, 100);
  for (const code of ["spf.valid", "dkim.valid", "dmarc.valid", "unsub.valid", "campaign.valid"]) {
    assert.ok(result.report.findings.some((finding) => finding.code === code), code);
  }
});

/**
 * Proves a domain with no records reports the three missing codes and fails.
 */
test("audit no records reports every missing area", async () => {
  const result = await audit(
    "missing.example.com",
    {
      selectors: ["selector1"],
      headers: headers(),
      profile: { spamRatePercent: 0.02, tlsEnabled: true, reverseDnsValid: true },
      campaign: null,
    },
    new FakeDnsResolver(),
  );

  assert.equal(result.passed, false);
  for (const code of ["spf.record.missing", "dkim.record.missing", "dmarc.record.missing"]) {
    assert.ok(result.report.findings.some((finding) => finding.code === code), code);
  }
  assert.equal(result.score, 40);
});

/**
 * Proves an audit without message headers reads no unsubscribe header and reports no unsubscribe finding.
 */
test("audit no headers skips unsubscribe", async () => {
  const result = await audit(
    "example.com",
    {
      selectors: ["selector1"],
      headers: null,
      profile: { spamRatePercent: 0.02, tlsEnabled: true, reverseDnsValid: true },
      campaign: null,
    },
    completeResolver(),
  );

  assert.ok(result.report.findings.every((finding) => !finding.code.startsWith("unsub.")));
});

/**
 * Proves the audit refuses to run without a selector, because DKIM needs one explicitly.
 */
test("audit no selectors throws", async () => {
  await assert.rejects(
    () => audit("example.com", { selectors: [], headers: null, profile: null, campaign: null }, completeResolver()),
    TypeError,
  );
});

/**
 * Proves the report is deterministic: two runs over the same answers write the same JSON.
 */
test("audit two runs writes identical json", async () => {
  const options = {
    selectors: ["selector1"],
    headers: headers(),
    profile: { spamRatePercent: 0.02, tlsEnabled: true, reverseDnsValid: true },
    campaign: null,
  };

  const first = await audit("example.com", options, completeResolver());
  const second = await audit("example.com", options, completeResolver());

  assert.equal(JSON.stringify(first), JSON.stringify(second));
});

/**
 * Proves every lookup goes through the supplied resolver: the audit asks for exactly the records it needs.
 */
test("audit asks the resolver for each record once", async () => {
  const resolver = completeResolver();

  await audit(
    "example.com",
    { selectors: ["selector1"], headers: null, profile: null, campaign: null },
    resolver,
  );

  assert.equal(resolver.queryCount("TXT", "example.com"), 1);
  assert.equal(resolver.queryCount("TXT", "selector1._domainkey.example.com"), 1);
  assert.equal(resolver.queryCount("TXT", "_dmarc.example.com"), 1);
});

/**
 * Proves the SPF check names the record it read, so a report is actionable without a second lookup.
 */
test("spf report keeps the record as evidence", async () => {
  const resolver = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 -all"]));

  const report = await checkSpf("example.com", resolver);

  assert.equal(report.findings[0].evidence, "v=spf1 -all");
});
