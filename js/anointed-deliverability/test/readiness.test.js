// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { scoreReadiness, scoreReadinessWithTable } from "../src/readiness.js";

const ERROR = Object.freeze({ severity: "error" });

const healthySpf = () => ({ findings: [] });
const healthyDkim = () => ({ selectors: [{ found: true, revoked: false, testMode: false, keyType: "rsa", keyBits: 2048 }] });
const healthyDmarc = () => ({ effectivePolicy: "reject", findings: [] });
const healthyUnsubscribe = () => ({ oneClickReady: true, findings: [] });
const healthyPtr = () => ({ ips: ["192.0.2.1"], findings: [] });

const BULK_MARKETING = Object.freeze({ volume: "bulk", kind: "marketing", spamRatePercent: "0.1" });

const GMAIL_TABLE = JSON.stringify([
  { id: "spf", provider: "gmail", check: "spf-valid", hard: true, bulkOnly: false, marketingOnly: false, weight: 50, source: "s" },
  { id: "dkim", provider: "gmail", check: "dkim-valid", hard: true, bulkOnly: false, marketingOnly: false, weight: 50, source: "s" },
  { id: "spf", provider: "yahoo", check: "spf-valid", hard: true, bulkOnly: false, marketingOnly: false, weight: 50, source: "s" },
  { id: "dkim", provider: "yahoo", check: "dkim-valid", hard: true, bulkOnly: false, marketingOnly: false, weight: 50, source: "s" },
]);

const gmail = (report) => report.providers.find((provider) => provider.provider === "gmail");

// Proves a sender that meets every requirement scores 100 on both providers and is ready.
test("FullyCompliant_Score100Ready", () => {
  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    BULK_MARKETING,
  );

  for (const provider of report.providers) {
    assert.equal(provider.score, 100);
    assert.equal(provider.ready, true);
  }
  assert.equal(report.findings.filter((finding) => finding.severity === "error").length, 0);
});

// Proves a missing DMARC policy caps the score at 69 instead of reading the other passes as fully ready.
test("MissingDmarc_CappedAt69NotReady", () => {
  const dmarc = { effectivePolicy: "missing", findings: [ERROR] };

  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc, unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    BULK_MARKETING,
  );

  const provider = gmail(report);
  assert.equal(provider.score, 69);
  assert.equal(provider.ready, false);
  assert.ok(provider.failed.includes("dmarc"));
});

// Proves a SPF failure for a non-bulk sender names the requirement without the bulk-sender wording.
test("NonBulkSpfFailure_MessageDoesNotSayBulkSenders", () => {
  const spf = { findings: [ERROR] };

  const report = scoreReadiness(
    { spf, dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    { volume: "nonBulk", kind: "marketing", spamRatePercent: "0.1" },
  );

  const finding = report.findings.find((item) => item.code === "readiness.requirement-failed" && item.evidence === "gmail:spf");
  assert.equal(finding.message, "The Gmail requirement spf is not met and it is a hard requirement.");
});

// Proves an SPF result with an error fails its row on both providers.
test("SpfOverLimit_FailsSpfRow", () => {
  const spf = { findings: [ERROR] };

  const report = scoreReadiness(
    { spf, dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    BULK_MARKETING,
  );

  for (const provider of report.providers) {
    assert.equal(provider.requirements.find((row) => row.id === "spf").status, "failed");
    assert.equal(provider.ready, false);
  }
});

// Proves a marketing bulk sender whose unsubscribe headers are not one-click ready fails that row.
test("NoOneClick_MarketingBulk_Fails", () => {
  const unsubscribe = { oneClickReady: false, findings: [ERROR] };

  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe, ptr: healthyPtr() },
    BULK_MARKETING,
  );

  for (const provider of report.providers) {
    assert.equal(provider.requirements.find((row) => row.id === "one-click-unsubscribe").status, "failed");
    assert.equal(provider.ready, false);
  }
});

// Proves the one-click requirement does not apply to transactional mail, so it is neither passed nor failed.
test("TransactionalOnly_UnsubscribeNotApplicable", () => {
  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: { oneClickReady: false, findings: [ERROR] }, ptr: healthyPtr() },
    { volume: "bulk", kind: "transactional", spamRatePercent: "0.1" },
  );

  for (const provider of report.providers) {
    assert.equal(provider.requirements.find((row) => row.id === "one-click-unsubscribe").status, "notApplicable");
  }
});

// Proves the spam rate threshold is strict: 0.4 percent is over 0.30 and fails the row.
test("SpamRate0_4_Fails", () => {
  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    { volume: "bulk", kind: "marketing", spamRatePercent: "0.4" },
  );

  for (const provider of report.providers) {
    assert.equal(provider.requirements.find((row) => row.id === "spam-rate").status, "failed");
  }
});

// Proves an unknown spam rate is not read as zero: the row is not assessed, so the sender is not ready.
test("NoSpamRate_NotAssessed_NotReady", () => {
  const report = scoreReadiness(
    { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    { volume: "bulk", kind: "marketing", spamRatePercent: null },
  );

  for (const provider of report.providers) {
    assert.equal(provider.requirements.find((row) => row.id === "spam-rate").status, "notAssessed");
    assert.equal(provider.ready, false);
  }
});

// Proves the table decides the weights, so a row the caller reweights changes the score without a code change.
test("AlternativeTable_WeightChange_ChangesScore", () => {
  const spf = { findings: [ERROR] };

  const report = scoreReadinessWithTable(
    { spf, dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() },
    BULK_MARKETING,
    GMAIL_TABLE,
  );

  assert.equal(gmail(report).score, 50);
  assert.deepEqual(gmail(report).failed, ["spf"]);
});

// Proves a table row that names a check this package does not know is rejected when the table loads.
test("UnknownCheckName_Throws", () => {
  const table = JSON.stringify([
    { id: "spf", provider: "gmail", check: "spf-almost", hard: true, bulkOnly: false, marketingOnly: false, weight: 10, source: "s" },
    { id: "dkim", provider: "yahoo", check: "dkim-valid", hard: true, bulkOnly: false, marketingOnly: false, weight: 10, source: "s" },
  ]);

  assert.throws(
    () => scoreReadinessWithTable({ spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc() }, BULK_MARKETING, table),
    /names the unknown check spf-almost/u,
  );
});

// Proves the undetermined volume is rejected rather than read as non-bulk.
test("ProfileVolumeNone_Throws", () => {
  assert.throws(
    () => scoreReadiness({ spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc() }, { volume: "none", kind: "marketing" }),
    /A sender profile needs a volume/u,
  );
});

// Proves two runs over the same answers print the same JSON, so a report is reproducible.
test("SameInput_IdenticalJsonTwice", () => {
  const input = { spf: healthySpf(), dkim: healthyDkim(), dmarc: healthyDmarc(), unsubscribe: healthyUnsubscribe(), ptr: healthyPtr() };

  assert.equal(JSON.stringify(scoreReadiness(input, BULK_MARKETING)), JSON.stringify(scoreReadiness(input, BULK_MARKETING)));
});
