// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkDmarc, DeliverabilitySeverity, DmarcPolicy, DmarcRecordSource } from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Covers #840: the DMARC record at _dmarc.<domain>, the fall back to the organizational domain, the tag checks of
// RFC 7489 section 6.3, the external reporting authorization of section 7.1 and the effective policy the readiness
// score reads. Every test answers from the fake resolver, so none of them touches DNS.

// Proves a complete p=reject record with an internal rua is accepted with no finding at all and reports reject as the
// effective policy.
test("a valid reject record reports nothing", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Reject);
  assert.equal(result.source, DmarcRecordSource.Domain);
  assert.equal(result.findings.length, 0);
});

// Proves a domain with no DMARC record at all is a dmarc.missing error and an undetermined usable policy, not an
// exception.
test("a missing record is an error", async () => {
  const resolver = new FakeDnsResolver();

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Missing);
  assert.equal(result.source, DmarcRecordSource.None);
  assert.equal(single(result, "dmarc.missing").severity, DeliverabilitySeverity.Error);
});

// Proves two DMARC records at one name are a dmarc.multiple-records error, because RFC 7489 allows one.
test("two records are a multiple-records error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject", "v=DMARC1; p=none"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Missing);
  assert.equal(result.source, DmarcRecordSource.None);
  assert.equal(single(result, "dmarc.multiple-records").severity, DeliverabilitySeverity.Error);
});

// Proves p=none is reported as the monitoring policy with an info finding that names the Gmail and Yahoo minimum, not
// as an error.
test("p=none is the monitoring policy with an info finding", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=none; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.NoneMonitor);
  assert.equal(single(result, "dmarc.policy-none").severity, DeliverabilitySeverity.Info);
  assert.equal(count(result, DeliverabilitySeverity.Error), 0);
});

// Proves pct below 100 keeps the value on the result and raises the dmarc.pct-partial warning.
test("pct=50 keeps the value and warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=quarantine; pct=50; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Quarantine);
  assert.equal(result.pct, 50);
  assert.equal(single(result, "dmarc.pct-partial").severity, DeliverabilitySeverity.Warning);
});

// Proves a record whose version tag is not first raises the dmarc.syntax error of the issue, and that the discarded
// record still gives no policy: receivers ignore it, so the domain is also reported as missing one
// (RFC 7489 section 6.6.3).
test("a version tag that is not first is a syntax error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("p=reject; v=DMARC1"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Missing);
  assert.equal(single(result, "dmarc.syntax").severity, DeliverabilitySeverity.Error);
  assert.equal(single(result, "dmarc.missing").severity, DeliverabilitySeverity.Error);
});

// Proves a part that is not tag=value is a dmarc.syntax error, as the RFC 7489 section 6.3 grammar requires, while the
// tags around it are still read.
test("a part that is not tag=value is a syntax error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; not-a-tag; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Reject);
  const finding = single(result, "dmarc.syntax");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(finding.evidence, "not-a-tag");
});

// Proves a record that does begin with the version tag but puts p later is the dmarc.syntax error of the RFC 7489
// section 6.3 grammar, so a real DMARC record with a broken order is still reported as broken.
test("a p tag that is not second is a syntax error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; sp=none; p=reject"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Missing);
  assert.equal(single(result, "dmarc.syntax").severity, DeliverabilitySeverity.Error);
});

// Proves a subdomain whose name holds only a record that does not begin with v=DMARC1 still falls back to the
// organizational record, because the discarded record neither blocks the fallback nor counts as a record.
test("a bad version record at a subdomain falls back to the organizational record", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.mail.example.com", txt("p=reject; v=DMARC1"));
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@example.com"));

  const result = await checkDmarc("mail.example.com", "example.com", resolver);

  assert.equal(result.source, DmarcRecordSource.Organizational);
  assert.equal(result.effectivePolicy, DmarcPolicy.Quarantine);
  assert.equal(findingOf(result, "dmarc.multiple-records"), null);
  assert.equal(findingOf(result, "dmarc.missing"), null);
});

// Proves a stray record that carries the version tag outside the first position is not a second DMARC record, so it
// does not raise a false dmarc.multiple-records next to a valid record.
test("a stray version tag record is not a second record", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("p=reject; v=DMARC1", "v=DMARC1; p=reject; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.source, DmarcRecordSource.Domain);
  assert.equal(result.effectivePolicy, DmarcPolicy.Reject);
  assert.equal(findingOf(result, "dmarc.multiple-records"), null);
});

// Proves an adkim value that is neither r nor s is a dmarc.alignment-invalid error and leaves the reported alignment
// unset.
test("an adkim value that is not r or s is alignment-invalid", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; adkim=x; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.adkim, null);
  assert.equal(single(result, "dmarc.alignment-invalid").severity, DeliverabilitySeverity.Error);
});

// Proves an external mailto destination that publishes the authorization record at
// <domain>._report._dmarc.<target> raises no finding (RFC 7489 section 7.1).
test("an authorized external rua raises no finding", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; rua=mailto:d@reports.example.net"));
  resolver.set("TXT", "example.com._report._dmarc.reports.example.net", txt("v=DMARC1"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(findingOf(result, "dmarc.report-uri-unauthorized"), null);
  assert.equal(count(result, DeliverabilitySeverity.Error), 0);
});

// Proves an external mailto destination with no authorization record is the dmarc.report-uri-unauthorized warning, so a
// missing authorization is visible without being an error.
test("an unauthorized external rua warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; rua=mailto:d@reports.example.net"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(single(result, "dmarc.report-uri-unauthorized").severity, DeliverabilitySeverity.Warning);
});

// Proves a subdomain with no record of its own uses the organizational record, reports its source as organizational and
// applies sp rather than p to the subdomain (RFC 7489 section 6.6.3).
test("a subdomain uses the organizational record and its sp", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@example.com"));

  const result = await checkDmarc("mail.example.com", "example.com", resolver);

  assert.equal(result.source, DmarcRecordSource.Organizational);
  assert.equal(result.effectivePolicy, DmarcPolicy.Quarantine);
  assert.ok(result.record.includes("p=reject"));
});

// Proves an organizational domain that is not the domain or one of its dot-suffixes is rejected as an argument error
// before any DNS read happens.
test("an organizational domain that is not a suffix throws", async () => {
  const resolver = new FakeDnsResolver();

  await assert.rejects(() => checkDmarc("mail.example.com", "example.net", resolver), TypeError);
  assert.equal(resolver.queryCount("TXT", "_dmarc.mail.example.com"), 0);
});

// Proves an external mailto destination inherited from the organizational record is authorized at the publishing
// domain, not at the subdomain, so an inherited record is not falsely reported as unauthorized (RFC 7489 section 7.1).
test("an inherited external rua is authorized at the publishing domain", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; sp=quarantine; rua=mailto:d@reports.example.net"));
  resolver.set("TXT", "example.com._report._dmarc.reports.example.net", txt("v=DMARC1"));

  const result = await checkDmarc("mail.example.com", "example.com", resolver);

  assert.equal(findingOf(result, "dmarc.report-uri-unauthorized"), null);
  assert.equal(resolver.queryCount("TXT", "example.com._report._dmarc.reports.example.net"), 1);
  assert.equal(resolver.queryCount("TXT", "mail.example.com._report._dmarc.reports.example.net"), 0);
});

// Proves an unusable record reports no dmarc.subdomain-weaker comparison, because a record that names no usable policy
// has no strength to compare.
test("an unusable record reports no subdomain-weaker", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; sp=none; p=reject"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(findingOf(result, "dmarc.subdomain-weaker"), null);
});

// Proves the findings of two runs over the same answers are identical in code, severity and evidence, so the output of
// an audit is stable.
test("the same input gives identical findings twice", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set(
    "TXT",
    "_dmarc.example.com",
    txt("v=DMARC1; p=none; pct=50; adkim=x; rua=mailto:d@reports.example.net"),
  );

  const first = await checkDmarc("example.com", "example.com", resolver);
  const second = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(first.findings.length, second.findings.length);
  for (let i = 0; i < first.findings.length; i++) {
    assert.equal(first.findings[i].code, second.findings[i].code);
    assert.equal(first.findings[i].severity, second.findings[i].severity);
    assert.equal(first.findings[i].evidence, second.findings[i].evidence);
  }
});

// Proves a DNS timeout is the dmarc.dns-error warning with an undetermined policy, never an exception.
test("a DNS timeout is a dns-error warning with no policy", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", new DnsResult(DnsStatus.timeout, []));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.None);
  assert.equal(single(result, "dmarc.dns-error").severity, DeliverabilitySeverity.Warning);
});

// Proves a report URI whose scheme is neither mailto nor https is a dmarc.report-uri-scheme error.
test("a report URI with another scheme is an error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; rua=ftp://reports.example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(single(result, "dmarc.report-uri-scheme").severity, DeliverabilitySeverity.Error);
});

// Proves a pct value outside 0 to 100 is a dmarc.syntax error and leaves the percentage unset.
test("a pct above 100 is a syntax error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; pct=101; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.pct, null);
  assert.equal(single(result, "dmarc.syntax").severity, DeliverabilitySeverity.Error);
});

// Proves a record with no p tag is a dmarc.policy-invalid error, because the policy tag is required.
test("a record with no p tag is policy-invalid", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(result.effectivePolicy, DmarcPolicy.Missing);
  assert.equal(single(result, "dmarc.policy-invalid").severity, DeliverabilitySeverity.Error);
});

// Proves a record with no rua tag is the dmarc.no-rua warning, because the domain owner then receives no aggregate
// reports.
test("a record with no rua warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(single(result, "dmarc.no-rua").severity, DeliverabilitySeverity.Warning);
});

// Proves an sp weaker than p is the dmarc.subdomain-weaker info finding, so a weaker subdomain policy is visible to the
// report reader.
test("a weaker subdomain policy is information", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "_dmarc.example.com", txt("v=DMARC1; p=reject; sp=none; rua=mailto:d@example.com"));

  const result = await checkDmarc("example.com", "example.com", resolver);

  assert.equal(single(result, "dmarc.subdomain-weaker").severity, DeliverabilitySeverity.Info);
  assert.equal(count(result, DeliverabilitySeverity.Error), 0);
});

function txt(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

function findingOf(result, code) {
  return result.findings.find((candidate) => candidate.code === code) ?? null;
}

function single(result, code) {
  const finding = findingOf(result, code);
  assert.ok(finding, `no finding has the code ${code}`);
  return finding;
}

function count(result, severity) {
  return result.findings.filter((finding) => finding.severity === severity).length;
}
