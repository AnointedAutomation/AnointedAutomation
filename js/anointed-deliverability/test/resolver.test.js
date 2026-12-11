// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { assertDnsResolver } from "../src/index.js";

// Proves a hand-written resolver satisfies the contract, so tests can answer from a table and never touch DNS.
test("a complete resolver is accepted", () => {
  const resolver = {
    resolveTxt: async () => [{ segments: ["v=spf1 -all"], text: "v=spf1 -all" }],
    resolveAddresses: async () => ["192.0.2.10"],
    resolveMx: async () => [{ preference: 10, exchange: "mail.example.com" }],
    resolvePtr: async () => ["mail.example.com"],
  };

  assert.equal(assertDnsResolver(resolver), resolver);
});

// Proves a missing resolver fails with a clear message instead of an empty audit.
test("a missing resolver throws", () => {
  assert.throws(() => assertDnsResolver(null), {
    name: "TypeError",
    message: "A DNS resolver is required.",
  });
});

// Proves a misspelled method is reported by name, so the fix is obvious.
test("a resolver missing a method names the method", () => {
  assert.throws(() => assertDnsResolver({ resolveTxt: async () => [] }), {
    name: "TypeError",
    message: "A DNS resolver needs resolveAddresses().",
  });
});
