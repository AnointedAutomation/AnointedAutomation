// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DnsResult, DnsStatus } from "../src/index.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Proves a name with no answer set reads as nxdomain, not as an empty successful answer.
test("an unset name resolves to nxdomain", async () => {
  const resolver = new FakeDnsResolver();

  const result = await resolver.queryTxt("missing.example.com");

  assert.equal(result.status, DnsStatus.nxdomain);
  assert.deepEqual(result.records, []);
});

// Proves a name written with or without its trailing dot is the same name.
test("a trailing dot matches the same name", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", new DnsResult(DnsStatus.ok, ["v=spf1 -all"]));

  const result = await resolver.queryTxt("Example.COM.");

  assert.equal(result.status, DnsStatus.ok);
  assert.deepEqual(result.records, ["v=spf1 -all"]);
});

// Proves every query method answers from the table set for its own record type.
test("every query method answers from its own table", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("A", "example.com", new DnsResult(DnsStatus.ok, ["192.0.2.10"]));
  resolver.set("AAAA", "example.com", new DnsResult(DnsStatus.ok, ["2001:db8::10"]));
  resolver.set("MX", "example.com", new DnsResult(DnsStatus.ok, ["10 mail.example.com"]));
  resolver.set("PTR", "192.0.2.10", new DnsResult(DnsStatus.ok, ["mail.example.com"]));
  resolver.set("CNAME", "selector1._domainkey.example.com", new DnsResult(DnsStatus.ok, ["selector1.example.com"]));

  assert.deepEqual((await resolver.queryA("example.com")).records, ["192.0.2.10"]);
  assert.deepEqual((await resolver.queryAaaa("example.com")).records, ["2001:db8::10"]);
  assert.deepEqual((await resolver.queryMx("example.com")).records, ["10 mail.example.com"]);
  assert.deepEqual((await resolver.queryPtr("192.0.2.10")).records, ["mail.example.com"]);
  assert.deepEqual((await resolver.queryCname("selector1._domainkey.example.com")).records, ["selector1.example.com"]);
});

// Proves the resolver counts each query, so a test can prove a lookup was not repeated.
test("queryCount counts queries", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "example.com", new DnsResult(DnsStatus.ok, ["v=spf1 -all"]));

  await resolver.queryTxt("example.com");
  await resolver.queryTxt("example.com.");
  await resolver.queryMx("example.com");

  assert.equal(resolver.queryCount("TXT", "example.com"), 2);
  assert.equal(resolver.queryCount("MX", "example.com"), 1);
  assert.equal(resolver.queryCount("CNAME", "example.com"), 0);
});

// Proves set() only takes a DnsResult and an unknown record type is rejected.
test("set and query types are validated", () => {
  const resolver = new FakeDnsResolver();

  assert.throws(() => resolver.set("TXT", "example.com", { status: "ok", records: [] }), {
    name: "TypeError",
    message: "set() takes a DnsResult.",
  });
  assert.throws(() => resolver.queryCount("SPF", "example.com"), {
    name: "TypeError",
    message: "A DNS query type must be one of TXT, A, AAAA, MX, PTR, CNAME.",
  });
});
