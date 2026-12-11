// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DnsResult, DnsStatus, audit, createCachingResolver, createNodeResolver } from "../src/index.js";
import { FakeDnsResolver } from "./fake-resolver.js";

function ok(records) {
  return new DnsResult(DnsStatus.ok, records);
}

/**
 * Proves two identical TXT questions reach the resolver once.
 */
test("caching resolver queries txt once", async () => {
  const inner = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 -all"]));
  const cache = createCachingResolver(inner);

  await cache.queryTxt("example.com");
  await cache.queryTxt("example.com");

  assert.equal(inner.queryCount("TXT", "example.com"), 1);
});

/**
 * Proves the case and trailing-dot spellings of one name share the answer.
 */
test("caching resolver folds name variants", async () => {
  const inner = new FakeDnsResolver().set("TXT", "example.com", ok(["v=spf1 -all"]));
  const cache = createCachingResolver(inner);

  await cache.queryTxt("EXAMPLE.com");
  await cache.queryTxt("example.com.");

  assert.equal(inner.queryCount("TXT", "example.com"), 1);
});

/**
 * Proves a duplicated SPF include is looked up once for the whole audit.
 */
test("audit queries a duplicate include once", async () => {
  const resolver = new FakeDnsResolver()
    .set("TXT", "example.com", ok(["v=spf1 include:_spf.example.net include:_spf.example.net -all"]))
    .set("TXT", "_spf.example.net", ok(["v=spf1 ip4:192.0.2.10 -all"]));

  await audit("example.com", { selectors: ["selector1"] }, resolver);

  assert.equal(resolver.queryCount("TXT", "_spf.example.net"), 1);
});

/**
 * Proves the caching resolver refuses to run without a resolver instead of dereferencing nothing.
 */
test("caching resolver requires a resolver", () => {
  assert.throws(() => createCachingResolver(null), TypeError);
});

/**
 * Proves a caught DNS failure is logged at warning level with the name, the type and the error code, then mapped to a
 * status instead of being thrown.
 */
test("node resolver logs a failed query with its name, type and code", async () => {
  const messages = [];
  const resolver = createNodeResolver({
    logger: { warn: (message) => messages.push(message) },
    resolver: {
      resolveTxt: async () => {
        const error = new Error("not found");
        error.code = "ENOTFOUND";
        throw error;
      },
    },
  });

  const result = await resolver.queryTxt("example.com");

  assert.equal(result.status, DnsStatus.nxdomain);
  assert.equal(messages.length, 1);
  assert.match(messages[0], /TXT/);
  assert.match(messages[0], /example\.com/);
  assert.match(messages[0], /ENOTFOUND/);
});

/**
 * Proves the node resolver rejects a logger with no warn method instead of throwing at the first failure.
 */
test("node resolver requires a logger with warn", () => {
  assert.throws(() => createNodeResolver({ logger: {} }), TypeError);
});
