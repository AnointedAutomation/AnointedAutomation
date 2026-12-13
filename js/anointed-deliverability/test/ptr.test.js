// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { checkPtr } from "../src/ptr.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Proves a PTR name that its A record confirms is forward-confirmed reverse DNS, so the address adds no finding.
test("ptr_nameConfirmedByA_hasNoFinding", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", new DnsResult(DnsStatus.ok, ["mail.example.org."]));
  resolver.set("A", "mail.example.org", new DnsResult(DnsStatus.ok, ["192.0.2.10"]));

  const result = await checkPtr(["192.0.2.10"], resolver);

  assert.deepEqual(result.findings, []);
  assert.equal(result.ips[0].ptrName, "mail.example.org");
  assert.equal(result.ips[0].forwardConfirmed, true);
});

// Proves an address with no PTR record is an error that names the address and the status the lookup returned, so a
// sender knows which address to fix.
test("ptr_missing_throwsFindingNamingTheAddress", async () => {
  const result = await checkPtr(["192.0.2.10"], new FakeDnsResolver());

  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "ptr.missing");
  assert.equal(result.findings[0].severity, "error");
  assert.match(result.findings[0].message, /192\.0\.2\.10/);
  assert.equal(result.findings[0].evidence, "PTR 192.0.2.10 returned NxDomain");
});

// Proves a PTR name that does not resolve back to the address is the forward-confirmed error, with the name in the
// evidence, so a host that dropped the A record is told what is wrong.
test("ptr_nameNotForwardConfirmed_isAnError", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "192.0.2.10", new DnsResult(DnsStatus.ok, ["mail.example.org"]));
  resolver.set("A", "mail.example.org", new DnsResult(DnsStatus.ok, ["192.0.2.11"]));
  resolver.set("AAAA", "mail.example.org", new DnsResult(DnsStatus.nodata, []));

  const result = await checkPtr(["192.0.2.10"], resolver);

  assert.equal(result.findings.length, 1);
  assert.equal(result.findings[0].code, "ptr.not-forward-confirmed");
  assert.equal(result.findings[0].evidence, "PTR 192.0.2.10 -> mail.example.org");
  assert.equal(result.ips[0].forwardConfirmed, false);
});

// Proves an IPv6 answer confirms the address when it is the same address written in full, so the comparison is the
// address and not the text.
test("ptr_ipv6WrittenAnotherWay_stillConfirms", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("PTR", "2001:db8::1", new DnsResult(DnsStatus.ok, ["mail.example.org"]));
  resolver.set("A", "mail.example.org", new DnsResult(DnsStatus.nodata, []));
  resolver.set("AAAA", "mail.example.org", new DnsResult(DnsStatus.ok, ["2001:0DB8:0:0:0:0:0:1"]));

  const result = await checkPtr(["2001:db8::1"], resolver);

  assert.deepEqual(result.findings, []);
  assert.equal(result.ips[0].forwardConfirmed, true);
});
