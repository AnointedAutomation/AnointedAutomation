// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DnsResult, DnsStatus } from "../src/index.js";

// Proves an ok answer keeps its records, copied so a caller cannot change it.
test("an ok result keeps and copies its records", () => {
  const records = ["v=spf1 -all"];
  const result = new DnsResult(DnsStatus.ok, records);
  records.push("v=spf1 include:_spf.example.com ~all");

  assert.equal(result.status, DnsStatus.ok);
  assert.deepEqual(result.records, ["v=spf1 -all"]);
  assert.equal(Object.isFrozen(result), true);
});

// Proves an ok answer with no record is rejected instead of reading as a failed lookup.
test("an ok result with no records throws", () => {
  assert.throws(() => new DnsResult(DnsStatus.ok, []), {
    name: "TypeError",
    message: "An ok DNS result needs at least one record.",
  });
});

// Proves a non-ok answer cannot carry records, so a failure is never reported as an answer.
test("an nxdomain result with records throws", () => {
  assert.throws(() => new DnsResult(DnsStatus.nxdomain, ["mail.example.com"]), {
    name: "TypeError",
    message: "Only an ok DNS result carries records.",
  });
});

// Proves the status must be one of the five outcomes a resolver reports.
test("an unknown status throws", () => {
  assert.throws(() => new DnsResult("none", []), {
    name: "TypeError",
    message: "A DNS result needs a DnsStatus.",
  });
});

// Proves a servfail answer keeps the resolver's error code, so the caller can report what the server said.
test("a servfail result keeps its error code", () => {
  const result = new DnsResult(DnsStatus.servfail, [], "ESERVFAIL");

  assert.equal(result.error, "ESERVFAIL");
});

// Proves only a servfail answer carries an error code, so a normal outcome cannot look like a failure.
test("an nxdomain result with an error code throws", () => {
  assert.throws(() => new DnsResult(DnsStatus.nxdomain, [], "ENOTFOUND"), {
    name: "TypeError",
    message: "Only a servfail DNS result carries an error code.",
  });
});

// Proves a record must be text, because the report reads it as a string.
test("a non string record throws", () => {
  assert.throws(() => new DnsResult(DnsStatus.ok, [10]), {
    name: "TypeError",
    message: "A DNS record must be a string.",
  });
});
