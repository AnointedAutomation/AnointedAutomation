// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkPtr, DeliverabilitySeverity } from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Covers #842: the forward-confirmed reverse DNS check, answered by the fake resolver so no test touches the network.
// The cases are the .NET PtrCheckerTests.

// Proves an address whose PTR name resolves back to it passes with no finding.
test("a forward-confirmed address reports nothing", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", ok("mail.example.com."));
  resolver.set("A", "mail.example.com", ok("192.0.2.10"));

  const result = await checkPtr(["192.0.2.10"], resolver);

  assert.equal(result.findings.length, 0);
  assert.equal(result.ips.length, 1);
  assert.equal(result.ips[0].ptrName, "mail.example.com");
  assert.equal(result.ips[0].forwardConfirmed, true);
});

// Proves an address with no PTR record is a ptr.missing error and names no PTR name.
test("an address with no PTR record is a ptr.missing error", async () => {
  const result = await checkPtr(["192.0.2.10"], new FakeDnsResolver());

  const finding = result.findings[0];
  assert.equal(result.findings.length, 1);
  assert.equal(finding.code, "ptr.missing");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(result.ips[0].ptrName, null);
  assert.equal(result.ips[0].forwardConfirmed, false);
});

// Proves a PTR name that resolves to another address is a ptr.not-forward-confirmed error.
test("a PTR name that resolves elsewhere is not forward-confirmed", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", ok("mail.example.com."));
  resolver.set("A", "mail.example.com", ok("192.0.2.99"));

  const result = await checkPtr(["192.0.2.10"], resolver);

  const finding = result.findings[0];
  assert.equal(result.findings.length, 1);
  assert.equal(finding.code, "ptr.not-forward-confirmed");
  assert.equal(finding.severity, DeliverabilitySeverity.Error);
  assert.equal(result.ips[0].ptrName, "mail.example.com");
  assert.equal(result.ips[0].forwardConfirmed, false);
});

// Proves every PTR name is forward-checked: the second name confirms when the first does not.
test("the second PTR name can confirm the address", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", ok("old.example.com.", "mail.example.com."));
  resolver.set("A", "old.example.com", ok("192.0.2.99"));
  resolver.set("A", "mail.example.com", ok("192.0.2.10"));

  const result = await checkPtr(["192.0.2.10"], resolver);

  assert.equal(result.findings.length, 0);
  assert.equal(result.ips[0].ptrName, "old.example.com");
  assert.equal(result.ips[0].forwardConfirmed, true);
});

// Proves the finding names every PTR name when none of them resolves back to the address.
test("the finding names every PTR name when none confirms", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", ok("one.example.com.", "two.example.com."));
  resolver.set("A", "one.example.com", ok("192.0.2.98"));
  resolver.set("A", "two.example.com", ok("192.0.2.99"));

  const result = await checkPtr(["192.0.2.10"], resolver);

  const finding = result.findings[0];
  assert.equal(result.findings.length, 1);
  assert.equal(finding.code, "ptr.not-forward-confirmed");
  assert.ok(finding.message.includes("one.example.com"));
  assert.ok(finding.message.includes("two.example.com"));
  assert.equal(result.ips[0].forwardConfirmed, false);
});

// Proves an empty address list fails fast, because an unchecked list is not a pass.
test("an empty address list is refused", async () => {
  await assert.rejects(() => checkPtr([], new FakeDnsResolver()), /Pass at least one sending IP address/);
});

function ok(...records) {
  return new DnsResult(DnsStatus.ok, records);
}
