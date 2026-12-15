// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { createNodeDnsResolver, DnsStatus } from "../src/index.js";

// The no-op logger keeps the failed-lookup warnings out of the test output; the logger tests below supply their own.
const OPTIONS = Object.freeze({ servers: "system", timeoutMs: 5000, tries: 1, logger: () => {} });

/**
 * Builds a stub client over `node:dns/promises`. Each call is counted, and a method answers from `answers` or rejects
 * with the given code, so a test never touches DNS.
 */
function stubClient(answers = {}, codes = {}) {
  const calls = { resolveTxt: 0, resolve4: 0, resolve6: 0, resolveMx: 0, resolveCname: 0, reverse: 0 };
  const reply = (method, name) => {
    calls[method]++;
    if (typeof codes[method] !== "undefined") {
      const error = new Error(codes[method]);
      error.code = codes[method];
      return Promise.reject(error);
    }
    return Promise.resolve(answers[method] ?? []);
  };

  return {
    calls,
    resolveTxt: (name) => reply("resolveTxt", name),
    resolve4: (name) => reply("resolve4", name),
    resolve6: (name) => reply("resolve6", name),
    resolveMx: (name) => reply("resolveMx", name),
    resolveCname: (name) => reply("resolveCname", name),
    reverse: (name) => reply("reverse", name),
  };
}

// Proves ENOTFOUND becomes nxdomain, so a missing name is a status a check reads.
test("ENOTFOUND maps to nxdomain", async () => {
  const client = stubClient({}, { resolveTxt: "ENOTFOUND" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryTxt("example.com");

  assert.equal(result.status, DnsStatus.nxdomain);
  assert.deepEqual(result.records, []);
  assert.equal(result.error, null);
});

// Proves a failure that is not a DNS error, here a TypeError from a broken client, is rethrown instead of being hidden
// behind a servfail status.
test("a client error without a code is rethrown", async () => {
  const client = { resolveTxt: () => Promise.reject(new TypeError("client is broken")) };
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  await assert.rejects(() => resolver.queryTxt("example.com"), {
    name: "TypeError",
    message: "client is broken",
  });
});

// Proves ENODATA becomes nodata, which is a different finding from a missing name.
test("ENODATA maps to nodata", async () => {
  const client = stubClient({}, { resolveTxt: "ENODATA" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryTxt("example.com");

  assert.equal(result.status, DnsStatus.nodata);
});

// Proves ETIMEOUT becomes timeout and is returned rather than thrown, so a slow resolver cannot crash a check.
test("ETIMEOUT maps to timeout", async () => {
  const client = stubClient({}, { resolve4: "ETIMEOUT" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryA("example.com");

  assert.equal(result.status, DnsStatus.timeout);
});

// Proves ESERVFAIL becomes servfail, keeps its code on error, and is never thrown.
test("ESERVFAIL maps to servfail and keeps its code", async () => {
  const client = stubClient({}, { resolveMx: "ESERVFAIL" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryMx("example.com");

  assert.equal(result.status, DnsStatus.servfail);
  assert.equal(result.error, "ESERVFAIL");
});

// Proves any other code, here EREFUSED, is servfail too, so an unknown failure still has a typed outcome.
test("EREFUSED maps to servfail and keeps its code", async () => {
  const client = stubClient({}, { resolve6: "EREFUSED" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryAaaa("example.com");

  assert.equal(result.status, DnsStatus.servfail);
  assert.equal(result.error, "EREFUSED");
});

// Proves the character-strings of one TXT record are joined with no separator (RFC 7208 section 3.3).
test("TXT chunks of one record are joined", async () => {
  const client = stubClient({ resolveTxt: [["v=spf1 ", "include:_spf.example.com -all"]] });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryTxt("example.com");

  assert.equal(result.status, DnsStatus.ok);
  assert.deepEqual(result.records, ["v=spf1 include:_spf.example.com -all"]);
});

// Proves MX records are formatted "<preference> <host>" and ordered by preference, the shape the checks read.
test("MX records are formatted and sorted", async () => {
  const client = stubClient({
    resolveMx: [
      { priority: 20, exchange: "mail2.example.com" },
      { priority: 10, exchange: "mail.example.com" },
    ],
  });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryMx("example.com");

  assert.deepEqual(result.records, ["10 mail.example.com", "20 mail2.example.com"]);
});

// Proves an empty answer list is nodata, not an ok answer with no records, which the DnsResult contract forbids.
test("an empty answer list is nodata", async () => {
  const client = stubClient({ resolve4: [] });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const result = await resolver.queryA("example.com");

  assert.equal(result.status, DnsStatus.nodata);
});

// Proves the resolver asks once per name and type: two concurrent lookups, one with a trailing dot and different case,
// reach the client exactly once.
test("a repeated lookup asks the client once", async () => {
  const client = stubClient({ resolveTxt: [["v=spf1 -all"]] });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client });

  const first = resolver.queryTxt("example.com");
  const second = resolver.queryTxt("EXAMPLE.com.");
  const [one, two] = await Promise.all([first, second]);

  assert.equal(one.status, DnsStatus.ok);
  assert.equal(two.status, DnsStatus.ok);
  assert.equal(client.calls.resolveTxt, 1);
});

// Proves a missing timeoutMs is an argument error, so the resolver never guesses a timeout.
test("missing timeoutMs throws", () => {
  assert.throws(() => createNodeDnsResolver({ servers: "system", tries: 1 }), {
    name: "TypeError",
    message: "timeoutMs must be an integer from 100 to 60000.",
  });
});

// Proves an out-of-range tries value is refused instead of clamped.
test("tries above four throws", () => {
  assert.throws(() => createNodeDnsResolver({ servers: "system", timeoutMs: 5000, tries: 5 }), {
    name: "TypeError",
    message: "tries must be an integer from 1 to 4.",
  });
});

// Proves servers is required: there is no baked-in public resolver to fall back to.
test("missing servers throws", () => {
  assert.throws(() => createNodeDnsResolver({ timeoutMs: 5000, tries: 1 }), {
    name: "TypeError",
    message: 'servers must be an array of name servers or the string "system".',
  });
});

// Proves a failed lookup is logged with the query and the client code before it becomes a status, so a caller that only
// reads statuses can still tell what the server said.
test("a failed lookup is logged before it is mapped", async () => {
  const logged = [];
  const client = stubClient({}, { resolveTxt: "ESERVFAIL" });
  const resolver = createNodeDnsResolver({ ...OPTIONS, client, logger: (message) => logged.push(message) });

  const result = await resolver.queryTxt("example.com");

  assert.equal(result.status, DnsStatus.servfail);
  assert.equal(logged.length, 1);
  assert.ok(logged[0].includes("TXT"));
  assert.ok(logged[0].includes("example.com"));
  assert.ok(logged[0].includes("ESERVFAIL"));
});

// Proves the rethrow of a failure without a code is logged first too, so a broken client is never silent.
test("a failure without a code is logged before it is rethrown", async () => {
  const logged = [];
  const client = { resolveTxt: () => Promise.reject(new TypeError("client is broken")) };
  const resolver = createNodeDnsResolver({ ...OPTIONS, client, logger: (message) => logged.push(message) });

  await assert.rejects(() => resolver.queryTxt("example.com"), TypeError);

  assert.equal(logged.length, 1);
  assert.ok(logged[0].includes("TXT"));
  assert.ok(logged[0].includes("no error code"));
});

// Proves the default logger reports through process.emitWarning under the stable code DELIVERABILITY_DNS, so a caller
// that supplies no logger still sees a failure and a consumer filtering on that code keeps working.
test("the default logger reports through process.emitWarning", async () => {
  const warnings = [];
  const original = process.emitWarning;
  process.emitWarning = (message, options) => warnings.push({ message, code: options.code });
  try {
    const client = stubClient({}, { resolveTxt: "ENOTFOUND" });
    const resolver = createNodeDnsResolver({ servers: "system", timeoutMs: 5000, tries: 1, client });

    await resolver.queryTxt("example.com");
  } finally {
    process.emitWarning = original;
  }

  assert.equal(warnings.length, 1);
  assert.ok(warnings[0].message.includes("example.com"));
  assert.ok(warnings[0].message.includes("ENOTFOUND"));
  assert.equal(warnings[0].code, "DELIVERABILITY_DNS");
});

// Proves a logger that is not a function is refused, so a misspelled option never falls back on the default.
test("a logger that is not a function throws", () => {
  assert.throws(() => createNodeDnsResolver({ ...OPTIONS, logger: "console" }), {
    name: "TypeError",
    message: "logger must be a function.",
  });
});
