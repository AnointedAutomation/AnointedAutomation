// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkSpf, DeliverabilityReport, DeliverabilitySeverity } from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Covers #838: the SPF check per RFC 7208, answered by the fake resolver so no test touches the network.

// Proves a valid record with one include and a hard fail reports no error, counts the include as one lookup and
// flattens the include to the range it authorizes.
test("a valid include and hard fail report no error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:_spf.example.net -all"));
  resolver.set("TXT", "_spf.example.net", txt("v=spf1 ip4:192.0.2.0/24 -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
  assert.equal(result.lookupCount, 1);
  assert.deepEqual([...result.authorizedRanges], ["192.0.2.0/24"]);
});

// Proves two SPF records at one name are a permanent error, not a guess at which one wins.
test("two records are a multiple-records error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 -all", "v=spf1 include:_spf.example.net -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.record, null);
  assert.equal(required(result, "spf.multiple-records").severity, DeliverabilitySeverity.Error);
});

// Proves a domain with no SPF record is reported as missing, with no record to show.
test("a domain with no SPF record is missing", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("hello world"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.record, null);
  assert.equal(required(result, "spf.missing").severity, DeliverabilitySeverity.Error);
});

// Proves eleven nested includes reach the real total of eleven lookups and trip the limit, instead of the walk
// stopping at the tenth.
test("eleven nested includes count eleven lookups", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:i1.example.net -all"));
  for (let i = 1; i <= 10; i++) {
    resolver.set("TXT", `i${i}.example.net`, txt(`v=spf1 include:i${i + 1}.example.net -all`));
  }
  resolver.set("TXT", "i11.example.net", txt("v=spf1 -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.lookupCount, 11);
  assert.equal(required(result, "spf.too-many-lookups").severity, DeliverabilitySeverity.Error);
});

// Proves an include that leads back to a domain already on the path is reported as a loop.
test("an include loop is reported", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:b.example.net -all"));
  resolver.set("TXT", "b.example.net", txt("v=spf1 include:example.com -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.include-loop").severity, DeliverabilitySeverity.Error);
  assert.equal(result.lookupCount, 2);
});

// Proves three addresses that do not exist are three void lookups, over the limit of two.
test("three void lookups are reported", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set(
    "TXT",
    "example.com",
    txt("v=spf1 a:nx1.example.com a:nx2.example.com a:nx3.example.com -all"),
  );

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.voidLookupCount, 3);
  assert.equal(required(result, "spf.too-many-void-lookups").severity, DeliverabilitySeverity.Error);
});

// Proves a bare or plus all is an error, because it authorizes every sender.
test("a plus all is an all-pass error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 +all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.all-pass").severity, DeliverabilitySeverity.Error);
});

// Proves a neutral all is a warning, because it gives receivers no verdict.
test("a question all is a warning", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 ?all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.all-neutral").severity, DeliverabilitySeverity.Warning);
});

// Proves a soft fail is information, not a problem.
test("a tilde all is information", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 ~all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.all-softfail").severity, DeliverabilitySeverity.Info);
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
});

// Proves a record with no all and no redirect warns, because receivers get no default verdict.
test("no all and no redirect warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 ip4:192.0.2.1"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.no-all").severity, DeliverabilitySeverity.Warning);
});

// Proves ptr warns and still counts as one lookup, without a PTR query the check cannot make.
test("ptr warns and counts one lookup", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 ptr -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.ptr-used").severity, DeliverabilitySeverity.Warning);
  assert.equal(result.lookupCount, 1);
});

// Proves an unknown mechanism is a syntax error whose evidence is the token itself.
test("a bad token is a syntax error with the token as evidence", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 foo:bar -all"));

  const result = await checkSpf("example.com", resolver);

  const finding = required(result, "spf.syntax");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(finding.evidence, "foo:bar");
});

// Proves the terms RFC 7208 exempt from the limit, ip4, ip6, all and exp, add nothing to the count.
test("ip4, ip6, all and exp do not count as lookups", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 ip4:192.0.2.0/24 ip6:2001:db8::/32 all exp=explain.example.net"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.lookupCount, 0);
});

// Proves a redirect next to an all term is reported as ignored and never followed.
test("a redirect next to all is ignored", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 -all redirect=_spf.example.net"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.redirect-ignored").severity, DeliverabilitySeverity.Info);
  assert.equal(result.lookupCount, 0);
  assert.equal(resolver.queryCount("TXT", "_spf.example.net"), 0);
});

// Proves the policy verdict comes from the redirect target, because a redirect replaces the root's record
// (RFC 7208 section 6.1): a target ending in +all is an error even though the root has no all term.
test("a redirect to a plus all is an all-pass error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 redirect=_spf.example.net"));
  resolver.set("TXT", "_spf.example.net", txt("v=spf1 +all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.all-pass").severity, DeliverabilitySeverity.Error);
  assert.equal(result.lookupCount, 1);
});

// Proves the no-all warning follows a redirect too, so a target that names no default verdict is reported.
test("a redirect without all warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 redirect=_spf.example.net"));
  resolver.set("TXT", "_spf.example.net", txt("v=spf1 ip4:192.0.2.1"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.no-all").severity, DeliverabilitySeverity.Warning);
});

// Proves the policy flag stops at an include: a redirect inside an include target must not be read as the root's
// verdict (RFC 7208 section 5.2), so its missing all term is not a warning and a +all there is not an error.
test("an include then a redirect raises no policy finding", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:_spf.vendor.net -all"));
  resolver.set("TXT", "_spf.vendor.net", txt("v=spf1 redirect=_spf2.vendor.net"));
  resolver.set("TXT", "_spf2.vendor.net", txt("v=spf1 ip4:192.0.2.1"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(
    result.findings.some((finding) => finding.code === "spf.no-all"),
    false,
  );
  assert.equal(
    result.findings.some((finding) => finding.code === "spf.all-pass"),
    false,
  );
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
  assert.equal(result.lookupCount, 2);
});

// Proves a macro is counted as a lookup but never expanded and never queried.
test("a macro is not evaluated", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:%{d}._spf.example.net -all"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.macros-not-evaluated").severity, DeliverabilitySeverity.Info);
  assert.equal(result.lookupCount, 1);
  assert.equal(resolver.queryCount("TXT", "%{d}._spf.example.net"), 0);
});

// Proves an include whose TXT record is not SPF is a permanent error for the domain.
test("an include target with no record is include-missing", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 include:_spf.example.net -all"));
  resolver.set("TXT", "_spf.example.net", txt("hello"));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.include-missing").severity, DeliverabilitySeverity.Error);
});

// Proves a TIMEOUT answer is a warning naming the name and the status, not an exception.
test("a DNS timeout is a warning", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", new DnsResult(DnsStatus.timeout, []));

  const result = await checkSpf("example.com", resolver);

  assert.equal(result.record, null);
  const finding = required(result, "spf.dns-error");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
  assert.ok(finding.message.includes("Timeout"));
});

// Proves an mx term with more than ten hosts is an error, the RFC 7208 per-mechanism limit.
test("an mx term over ten hosts is too-many-mx-hosts", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt("v=spf1 mx -all"));
  const hosts = [];
  for (let i = 1; i <= 11; i++) {
    hosts.push(`10 mail${i}.example.net`);
  }
  resolver.set("MX", "example.com", new DnsResult(DnsStatus.ok, hosts));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.too-many-mx-hosts").severity, DeliverabilitySeverity.Error);
  assert.equal(result.lookupCount, 1);
});

// Proves a record over 450 bytes is reported as information about the UDP answer size.
test("a record over 450 bytes is information", async () => {
  let record = "v=spf1";
  for (let i = 1; i <= 30; i++) {
    record += ` ip4:192.0.2.${i}`;
  }
  record += " -all";

  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", txt(record));

  const result = await checkSpf("example.com", resolver);

  assert.equal(required(result, "spf.record-large").severity, DeliverabilitySeverity.Info);
});

// Proves two runs over the same answers produce the same findings, the same counts and the same JSON, so a report can
// be diffed between runs.
test("the same input writes the same JSON twice", async () => {
  const first = await checkSpf("example.com", sampleResolver());
  const second = await checkSpf("example.com", sampleResolver());

  assert.equal(jsonOf(first), jsonOf(second));
  assert.deepEqual([...first.lookupPath], [...second.lookupPath]);
  assert.equal(first.lookupCount, second.lookupCount);
  assert.deepEqual([...first.authorizedRanges], [...second.authorizedRanges]);
});

// Proves a blank domain is refused before any DNS read, so a typo never becomes a lookup.
test("a blank domain throws", async () => {
  const resolver = new FakeDnsResolver();

  await assert.rejects(() => checkSpf(" ", resolver), TypeError);
});

function sampleResolver() {
  const resolver = new FakeDnsResolver();
  resolver.set(
    "TXT",
    "example.com",
    txt("v=spf1 include:_spf.example.net a:mail.example.com mx exists:check.example.com ip4:192.0.2.0/24 ~all"),
  );
  resolver.set("TXT", "_spf.example.net", txt("v=spf1 ip6:2001:db8::/32 -all"));
  resolver.set("A", "mail.example.com", dns("192.0.2.10"));
  resolver.set("AAAA", "mail.example.com", dns("2001:db8::10"));
  resolver.set("MX", "example.com", dns("10 mail.example.com"));
  resolver.set("A", "check.example.com", dns("192.0.2.11"));
  return resolver;
}

function txt(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

function dns(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

function required(result, code) {
  const finding = result.findings.find((candidate) => candidate.code === code);
  assert.ok(finding, `no finding has the code ${code}`);
  return finding;
}

function countOf(result, severity) {
  return result.findings.filter((finding) => finding.severity === severity).length;
}

function jsonOf(result) {
  const report = new DeliverabilityReport();
  report.addRange(result.findings);
  return JSON.stringify(report);
}
