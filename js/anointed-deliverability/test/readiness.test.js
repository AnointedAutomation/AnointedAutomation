// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  DkimResult,
  DkimSelectorResult,
  DmarcRecordSource,
  DmarcResult,
  DeliverabilityFinding,
  DeliverabilitySeverity,
  MessageKind,
  PtrIpResult,
  PtrResult,
  ReadinessInput,
  ReadinessScorer,
  RequirementStatus,
  scoreReadiness,
  SenderProfile,
  SenderVolume,
  SpfResult,
  UnsubscribeResult,
} from "../src/index.js";
import { resetLogger, setLogger } from "../src/log.js";

// Covers #842: the Gmail and Yahoo bulk-sender readiness score, built from typed results and the requirement table the
// package ships, with no network read. The cases are the .NET ReadinessScorerTests, and the table is the same JSON
// file, so both stacks score the same input the same way.

const GOOGLE_SOURCE = "https://support.google.com/a/answer/81126";
const YAHOO_SOURCE = "https://senders.yahooinc.com/best-practices";

// Proves a fully compliant bulk marketing sender scores 100 and is ready for both providers.
test("a fully compliant sender scores 100 and is ready", () => {
  const report = ReadinessScorer.loadDefault().score(compliantInput(), profile(0.1));

  assert.equal(report.providers.length, 2);
  assert.equal(report.providers[0].provider, "gmail");
  assert.equal(report.providers[1].provider, "yahoo");
  assert.equal(report.providers[0].score, 100);
  assert.equal(report.providers[1].score, 100);
  assert.equal(report.providers[0].ready, true);
  assert.equal(report.providers[1].ready, true);
});

// Proves scoreReadiness answers with the table the package ships, builds that table once, and gives the same report on
// every call, so a loop over many profiles neither reads the file nor validates the table again.
test("scoreReadiness scores with the cached shipped table", () => {
  const first = scoreReadiness(compliantInput(), profile(0.1));
  const second = scoreReadiness(compliantInput(), profile(0.1));

  assert.equal(first.providers.length, 2);
  assert.equal(first.providers[0].score, 100);
  assert.equal(first.providers[0].ready, true);
  assert.equal(JSON.stringify(second), JSON.stringify(first));
  assert.deepEqual(
    JSON.parse(JSON.stringify(first)),
    JSON.parse(JSON.stringify(ReadinessScorer.loadDefault().score(compliantInput(), profile(0.1)))),
  );
});

// Proves a missing DMARC record fails a hard row, caps the score at 69 and leaves the sender not ready.
test("a missing DMARC record caps the score at 69 and is not ready", () => {
  const report = ReadinessScorer.loadDefault().score(
    new ReadinessInput(spf(false), dkim(2048), dmarc("missing", false), unsubscribe(true), ptr(true)),
    profile(0.1),
  );

  assert.equal(report.providers[0].score, 69);
  assert.equal(report.providers[0].ready, false);
  assert.ok(report.providers[0].failed.includes("dmarc"));
  assert.equal(statusOf(report.providers[0], "dmarc"), RequirementStatus.Failed);
  assert.ok(findingOf(report, "gmail:dmarc").message.includes("bulk senders"));
});

// Proves a failed hard row that is not bulk-only does not tell a non-bulk sender it is a bulk rule.
test("a non-bulk SPF failure does not mention bulk senders", () => {
  const input = new ReadinessInput(spf(true), dkim(2048), dmarc("reject", false), unsubscribe(true), ptr(true));
  const report = ReadinessScorer.loadDefault().score(
    input,
    new SenderProfile(SenderVolume.NonBulk, MessageKind.Marketing, 0.1),
  );

  const finding = findingOf(report, "gmail:spf");
  assert.equal(finding.code, "readiness.requirement-failed");
  assert.equal(finding.message.includes("bulk senders"), false);
  assert.ok(finding.message.includes("hard requirement"));
});

// Proves an SPF error fails the SPF row, caps the score and leaves the sender not ready.
test("an SPF error fails the SPF row", () => {
  const report = ReadinessScorer.loadDefault().score(
    new ReadinessInput(spf(true), dkim(2048), dmarc("reject", false), unsubscribe(true), ptr(true)),
    profile(0.1),
  );

  assert.equal(statusOf(report.providers[0], "spf"), RequirementStatus.Failed);
  assert.ok(report.providers[0].failed.includes("spf"));
  assert.equal(report.providers[0].score, 69);
  assert.equal(report.providers[0].ready, false);
});

// Proves marketing bulk mail without one-click unsubscribe fails that row for both providers.
test("marketing bulk mail without one-click fails both providers", () => {
  const report = ReadinessScorer.loadDefault().score(
    new ReadinessInput(spf(false), dkim(2048), dmarc("reject", false), unsubscribe(false), ptr(true)),
    profile(0.1),
  );

  assert.equal(statusOf(report.providers[0], "one-click-unsubscribe"), RequirementStatus.Failed);
  assert.ok(report.providers[1].failed.includes("one-click-unsubscribe"));
  assert.equal(report.providers[0].score, 69);
  assert.equal(report.providers[1].ready, false);
});

// Proves transactional mail marks the one-click row not applicable instead of failing it.
test("transactional mail marks one-click not applicable", () => {
  const report = ReadinessScorer.loadDefault().score(
    new ReadinessInput(spf(false), dkim(2048), dmarc("reject", false), null, ptr(true)),
    new SenderProfile(SenderVolume.Bulk, MessageKind.Transactional, 0.1),
  );

  assert.equal(statusOf(report.providers[0], "one-click-unsubscribe"), RequirementStatus.NotApplicable);
  assert.equal(report.providers[0].notAssessed.includes("one-click-unsubscribe"), false);
  assert.equal(report.providers[0].score, 100);
  assert.equal(report.providers[0].ready, true);
});

// Proves a spam rate of 0.4 percent fails the spam-rate row and caps the score at 69.
test("a spam rate of 0.4 percent fails the spam-rate row", () => {
  const report = ReadinessScorer.loadDefault().score(compliantInput(), profile(0.4));

  assert.equal(statusOf(report.providers[0], "spam-rate"), RequirementStatus.Failed);
  assert.ok(report.providers[1].failed.includes("spam-rate"));
  assert.equal(report.providers[0].score, 69);
  assert.equal(report.providers[0].ready, false);
});

// Proves a missing spam rate is not assessed, keeps the score at 100 and leaves the sender not ready.
test("a missing spam rate is not assessed and the sender is not ready", () => {
  const report = ReadinessScorer.loadDefault().score(compliantInput(), profile(null));

  assert.equal(statusOf(report.providers[0], "spam-rate"), RequirementStatus.NotAssessed);
  assert.ok(report.providers[0].notAssessed.includes("spam-rate"));
  assert.equal(report.providers[0].score, 100);
  assert.equal(report.providers[0].ready, false);
});

// Proves a heavier SPF weight in a loaded table changes the score with no code change.
test("a heavier SPF weight in a loaded table changes the score", () => {
  const input = new ReadinessInput(spf(true), dkim(2048), dmarc("reject", false), unsubscribe(true), ptr(true));

  const standard = ReadinessScorer.loadDefault().score(input, profile(0.1));
  const alternative = ReadinessScorer.load(ALTERNATIVE_TABLE).score(input, profile(0.1));

  assert.equal(standard.providers[0].score, 69);
  assert.equal(alternative.providers[0].score, 55);
  assert.notEqual(standard.providers[0].score, alternative.providers[0].score);
});

// Proves an unknown check name in a loaded table is rejected, so a typo never silently scores a row.
test("an unknown check name in a table is rejected", () => {
  const table = `[
    {"id":"spf","provider":"gmail","check":"spf-magic","hard":true,"bulkOnly":false,"marketingOnly":false,"weight":20,"source":"${GOOGLE_SOURCE}"},
    {"id":"spf","provider":"yahoo","check":"spf-valid","hard":true,"bulkOnly":false,"marketingOnly":false,"weight":20,"source":"${YAHOO_SOURCE}"}
  ]`;

  assert.throws(() => ReadinessScorer.load(table), /unknown check/);
});

// Proves a table that is not JSON logs at error before it throws, so no failure is handled silently.
test("a table that is not JSON is logged before it throws", () => {
  const logged = [];
  setLogger((level, id, message) => logged.push(`${level} ${id}: ${message}`));

  try {
    assert.throws(() => ReadinessScorer.load("not json"), /not valid JSON/);
  } finally {
    resetLogger();
  }

  assert.ok(logged.some((line) => line.includes("readiness.load")), logged.join("\n"));
});

// Proves an undetermined sender volume fails fast when the profile is built.
test("the undetermined sender volume is refused", () => {
  assert.throws(
    () => new SenderProfile(SenderVolume.None, MessageKind.Marketing, 0.1),
    /A sender profile needs a volume/,
  );
});

// Proves the same input twice writes the same JSON, so a run is reproducible.
test("the same input writes the same JSON twice", () => {
  const scorer = ReadinessScorer.loadDefault();
  const first = JSON.stringify(scorer.score(compliantInput(), profile(0.1)));
  const second = JSON.stringify(scorer.score(compliantInput(), profile(0.1)));

  assert.equal(first, second);
  assert.ok(first.includes('"providers"'));
  assert.ok(first.includes('"notAssessed"'));
});

const ALTERNATIVE_TABLE = `[
  { "id": "spf", "provider": "gmail", "check": "spf-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 50, "source": "${GOOGLE_SOURCE}" },
  { "id": "dkim", "provider": "gmail", "check": "dkim-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 20, "source": "${GOOGLE_SOURCE}" },
  { "id": "dmarc", "provider": "gmail", "check": "dmarc-published", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 20, "source": "${GOOGLE_SOURCE}" },
  { "id": "ptr", "provider": "gmail", "check": "ptr-forward-confirmed", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 10, "source": "${GOOGLE_SOURCE}" },
  { "id": "spam-rate", "provider": "gmail", "check": "spam-rate-below-0.30", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 10, "source": "${GOOGLE_SOURCE}" },
  { "id": "spf", "provider": "yahoo", "check": "spf-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 50, "source": "${YAHOO_SOURCE}" },
  { "id": "dkim", "provider": "yahoo", "check": "dkim-valid", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 20, "source": "${YAHOO_SOURCE}" },
  { "id": "dmarc", "provider": "yahoo", "check": "dmarc-published", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 20, "source": "${YAHOO_SOURCE}" },
  { "id": "ptr", "provider": "yahoo", "check": "ptr-forward-confirmed", "hard": true, "bulkOnly": false, "marketingOnly": false, "weight": 10, "source": "${YAHOO_SOURCE}" },
  { "id": "spam-rate", "provider": "yahoo", "check": "spam-rate-below-0.30", "hard": true, "bulkOnly": true, "marketingOnly": false, "weight": 10, "source": "${YAHOO_SOURCE}" }
]`;

function profile(spamRatePercent) {
  return new SenderProfile(SenderVolume.Bulk, MessageKind.Marketing, spamRatePercent);
}

function compliantInput() {
  return new ReadinessInput(spf(false), dkim(2048), dmarc("reject", false), unsubscribe(true), ptr(true));
}

function spf(broken) {
  const findings = broken
    ? [
        new DeliverabilityFinding(
          "spf.too-many-lookups",
          DeliverabilitySeverity.Error,
          "The tree needs more than 10 lookups.",
          "11 lookups",
          "https://www.rfc-editor.org/rfc/rfc7208#section-4.6.4",
        ),
      ]
    : [];

  return new SpfResult("example.com", "v=spf1 -all", 1, 0, ["include:_spf.example.net"], [], findings);
}

function dkim(bits) {
  return new DkimResult("example.com", [new DkimSelectorResult("selector1", true, "rsa", bits, false, false)], []);
}

function dmarc(policy, error) {
  const findings = error
    ? [
        new DeliverabilityFinding(
          "dmarc.syntax",
          DeliverabilitySeverity.Error,
          "The record is not valid.",
          "v=DMARC1; p=",
          "https://www.rfc-editor.org/rfc/rfc7489#section-6.3",
        ),
      ]
    : [];

  return new DmarcResult(
    "example.com",
    "v=DMARC1; p=reject",
    DmarcRecordSource.Domain,
    policy,
    100,
    "r",
    "r",
    [],
    [],
    findings,
  );
}

function unsubscribe(oneClick) {
  const findings = oneClick
    ? []
    : [
        new DeliverabilityFinding(
          "unsub.no-post-header",
          DeliverabilitySeverity.Error,
          "Marketing mail has no List-Unsubscribe-Post header.",
          "no List-Unsubscribe-Post header",
          "https://www.rfc-editor.org/rfc/rfc8058#section-3.1",
        ),
      ];

  return new UnsubscribeResult(["https://example.com/unsubscribe"], oneClick, findings);
}

function ptr(confirmed) {
  const findings = confirmed
    ? []
    : [
        new DeliverabilityFinding(
          "ptr.not-forward-confirmed",
          DeliverabilitySeverity.Error,
          "The reverse lookup is not forward-confirmed.",
          "PTR 192.0.2.10 -> mail.example.com",
          GOOGLE_SOURCE,
        ),
      ];

  return new PtrResult([new PtrIpResult("192.0.2.10", "mail.example.com", confirmed)], findings);
}

function findingOf(report, evidence) {
  const finding = report.findings.find((candidate) => candidate.evidence === evidence);
  assert.ok(finding, `no finding with the evidence ${evidence}`);
  return finding;
}

function statusOf(provider, id) {
  const requirement = provider.requirements.find((candidate) => candidate.id === id);
  assert.ok(requirement, `no requirement with the id ${id}`);
  return requirement.status;
}
