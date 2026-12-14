// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "../src/index.js";

const RFC_7208 = "https://www.rfc-editor.org/rfc/rfc7208#section-3.4";

function finding(code, severity, message = "A message.", evidence = "no TXT record at example.com", docUrl = RFC_7208) {
  return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
}

// Proves a finding keeps the code, severity, message, evidence and docUrl it was created with.
test("finding keeps its fields", () => {
  const value = new DeliverabilityFinding(
    "spf.record.missing",
    DeliverabilitySeverity.Error,
    "The domain has no SPF record.",
    "no TXT record at example.com",
    RFC_7208,
  );

  assert.equal(value.code, "spf.record.missing");
  assert.equal(value.severity, DeliverabilitySeverity.Error);
  assert.equal(value.message, "The domain has no SPF record.");
  assert.equal(value.evidence, "no TXT record at example.com");
  assert.equal(value.docUrl, RFC_7208);
});

// Proves an empty code is rejected, so a finding always carries a stable identifier.
test("finding with a blank code throws", () => {
  assert.throws(() => finding(" ", DeliverabilitySeverity.Error), {
    name: "TypeError",
    message: "A finding needs a code.",
  });
});

// Proves the undetermined severity is rejected, so a check never reports nothing.
test("finding with the none severity throws", () => {
  assert.throws(() => finding("spf.record.missing", DeliverabilitySeverity.None), {
    name: "TypeError",
    message: "A finding needs a severity other than none.",
  });
});

// Proves the evidence is required, so a finding always shows the record or header it is about.
test("finding with blank evidence throws", () => {
  assert.throws(() => finding("spf.record.missing", DeliverabilitySeverity.Error, "A message.", " "), {
    name: "TypeError",
    message: "A finding needs evidence.",
  });
});

// Proves the documentation URL is required, so every finding can be explained from a source.
test("finding with a blank docUrl throws", () => {
  assert.throws(() => finding("spf.record.missing", DeliverabilitySeverity.Error, "A message.", "evidence", ""), {
    name: "TypeError",
    message: "A finding needs a documentation URL.",
  });
});

// Proves a finding is frozen, so a report cannot be edited after a check produced it.
test("finding is frozen", () => {
  const value = finding("dmarc.record.missing", DeliverabilitySeverity.Warning);

  assert.equal(Object.isFrozen(value), true);
  assert.throws(() => {
    value.code = "dmarc.record.found";
  }, { name: "TypeError" });
});

// Proves findings come back sorted by severity descending, then code.
test("findings are sorted by severity then code", () => {
  const report = new DeliverabilityReport();
  report.add(finding("b.x", DeliverabilitySeverity.Info, "A message.", "info"));
  report.add(finding("a.y", DeliverabilitySeverity.Error, "A message.", "error"));
  report.add(finding("a.a", DeliverabilitySeverity.Error, "A message.", "error"));

  assert.deepEqual(report.findings.map((value) => value.code), ["a.a", "a.y", "b.x"]);
});

// Proves findings with the same severity and code are ordered by evidence, so output is stable.
test("findings are sorted by evidence within the same code", () => {
  const report = new DeliverabilityReport();
  report.add(finding("dns.multiple-txt", DeliverabilitySeverity.Warning, "A message.", "b record"));
  report.add(finding("dns.multiple-txt", DeliverabilitySeverity.Warning, "A message.", "a record"));

  assert.deepEqual(report.findings.map((value) => value.evidence), ["a record", "b record"]);
});

// Proves a report only passes while it holds no error, and counts each severity.
test("report fails when it holds any error", () => {
  const report = new DeliverabilityReport();
  assert.equal(report.passed, true);
  assert.equal(report.errorCount, 0);
  assert.equal(report.warningCount, 0);
  assert.equal(report.infoCount, 0);

  report.add(finding("dmarc.record.missing", DeliverabilitySeverity.Warning));
  assert.equal(report.passed, true);
  assert.equal(report.warningCount, 1);

  report.add(finding("spf.record.missing", DeliverabilitySeverity.Error));
  assert.equal(report.passed, false);
  assert.equal(report.errorCount, 1);

  report.add(finding("dmarc.rua.missing", DeliverabilitySeverity.Info));
  assert.equal(report.infoCount, 1);
});

// Proves addRange takes an iterable and rejects a value that is not one.
test("report adds a range and rejects a non iterable", () => {
  const report = new DeliverabilityReport();
  report.addRange([finding("a.a", DeliverabilitySeverity.Error), finding("b.b", DeliverabilitySeverity.Info)]);

  assert.equal(report.findings.length, 2);
  assert.throws(() => new DeliverabilityReport().addRange(null), {
    name: "TypeError",
    message: "addRange() takes an iterable of findings.",
  });
  assert.throws(() => new DeliverabilityReport().add({ code: "spf.record.missing" }), {
    name: "TypeError",
    message: "add() takes a DeliverabilityFinding.",
  });
});

// Proves the JSON is exactly the shape the .NET ToJson writes.
test("report JSON shape matches", () => {
  const report = new DeliverabilityReport();
  report.add(
    new DeliverabilityFinding(
      "spf.record.missing",
      DeliverabilitySeverity.Error,
      "The domain has no SPF record.",
      "no TXT record at example.com",
      RFC_7208,
    ),
  );

  assert.equal(
    JSON.stringify(report),
    `{"passed":false,"errorCount":1,"warningCount":0,"infoCount":0,"findings":[{"code":"spf.record.missing","severity":"error","message":"The domain has no SPF record.","evidence":"no TXT record at example.com","docUrl":"${RFC_7208}"}]}`,
  );
  assert.deepEqual(report.toJSON(), {
    passed: false,
    errorCount: 1,
    warningCount: 0,
    infoCount: 0,
    findings: [
      {
        code: "spf.record.missing",
        severity: "error",
        message: "The domain has no SPF record.",
        evidence: "no TXT record at example.com",
        docUrl: RFC_7208,
      },
    ],
  });
});

// Proves an empty report serialises with an empty findings array and passes.
test("empty report JSON shape", () => {
  assert.equal(
    JSON.stringify(new DeliverabilityReport()),
    '{"passed":true,"errorCount":0,"warningCount":0,"infoCount":0,"findings":[]}',
  );
});
