// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkDkim, DeliverabilitySeverity, DkimCommonSelectors } from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";
import { BadBase64, Ed25519, Rsa1024, Rsa2048, Rsa512 } from "./dkim-fixtures.js";

// Covers #839: the DKIM selector check per RFC 6376, answered by the fake resolver so no test touches the network.

// Proves a 2048-bit rsa key record is read as 2048 bits and reports nothing.
test("a 2048-bit rsa key reports nothing", async () => {
  const result = await checkDkim("example.com", ["q"], {}, resolverWith(Rsa2048));

  assert.equal(result.findings.length, 0);
  assert.equal(result.selectors.length, 1);
  assert.equal(result.selectors[0].found, true);
  assert.equal(result.selectors[0].keyType, "rsa");
  assert.equal(result.selectors[0].keyBits, 2048);
});

// Proves a 1024-bit rsa key is accepted with an info finding, because 2048 is the recommendation.
test("a 1024-bit rsa key is a key-short info", async () => {
  const result = await checkDkim("example.com", ["q"], {}, resolverWith(Rsa1024));

  const finding = required(result, "dkim.key-short");
  assert.equal(finding.severity, DeliverabilitySeverity.Info);
  assert.equal(result.selectors[0].keyBits, 1024);
  assert.equal(countOf(result, DeliverabilitySeverity.Error), 0);
});

// Proves a 512-bit rsa key is an error, because receivers reject keys under 1024 bits.
test("a 512-bit rsa key is a key-too-short error", async () => {
  const result = await checkDkim("example.com", ["q"], {}, resolverWith(Rsa512));

  assert.equal(required(result, "dkim.key-too-short").severity, DeliverabilitySeverity.Error);
  assert.equal(result.selectors[0].keyBits, 512);
});

// Proves an empty p= is read as a revoked key, and no key length is invented for it.
test("an empty p= is a revoked key", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt("v=DKIM1; k=rsa; p="));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  const finding = required(result, "dkim.key-revoked");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
  assert.equal(result.selectors[0].revoked, true);
  assert.equal(result.selectors[0].keyBits, null);
});

// Proves t=y is a test-mode warning and does not hide the valid key.
test("the t=y flag is a test-mode warning", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=rsa; t=y:s; p=${Rsa2048}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(required(result, "dkim.test-mode").severity, DeliverabilitySeverity.Warning);
  assert.equal(result.selectors[0].testMode, true);
  assert.equal(result.selectors[0].keyBits, 2048);
});

// Proves a 32-byte ed25519 key is read as a 256-bit key with no findings.
test("a 32-byte ed25519 key reports nothing", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=ed25519; p=${Ed25519}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(result.findings.length, 0);
  assert.equal(result.selectors[0].keyType, "ed25519");
  assert.equal(result.selectors[0].keyBits, 256);
});

// Proves a p= that is not base64 is a syntax error, not a guess at a key.
test("a p= that is not base64 is a syntax error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=rsa; p=${BadBase64}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(required(result, "dkim.syntax").severity, DeliverabilitySeverity.Error);
  assert.equal(result.selectors[0].keyBits, null);
});

// Proves a two-hop CNAME chain is followed to the provider's name before the TXT read.
test("a CNAME chain is followed", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("CNAME", "q._domainkey.example.com", dns("a.example.net"));
  resolver.set("CNAME", "a.example.net", dns("b.example.net"));
  resolver.set("TXT", "b.example.net", txt(`v=DKIM1; k=rsa; p=${Rsa2048}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(result.selectors[0].found, true);
  assert.equal(result.selectors[0].keyBits, 2048);
  assert.equal(resolver.queryCount("TXT", "q._domainkey.example.com"), 0);
  assert.equal(resolver.queryCount("TXT", "b.example.net"), 1);
});

// Proves a chain of nine CNAME hops is an error and the ninth name is never queried for TXT.
test("a nine-hop CNAME chain is too long", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("CNAME", "q._domainkey.example.com", dns("h1.example.net"));
  for (let i = 1; i <= 8; i++) {
    resolver.set("CNAME", `h${i}.example.net`, dns(`h${i + 1}.example.net`));
  }
  resolver.set("TXT", "h9.example.net", txt(`v=DKIM1; k=rsa; p=${Rsa2048}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(required(result, "dkim.cname-chain-too-long").severity, DeliverabilitySeverity.Error);
  assert.equal(result.selectors[0].found, false);
  assert.equal(resolver.queryCount("TXT", "h9.example.net"), 0);
});

// Proves a selector the caller asked for but that has no record is an error and that no key found is an error too.
test("a requested selector with no record is an error", async () => {
  const resolver = new FakeDnsResolver();

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(required(result, "dkim.selector-missing").severity, DeliverabilitySeverity.Error);
  assert.equal(required(result, "dkim.none-found").severity, DeliverabilitySeverity.Error);
  assert.equal(result.selectors[0].found, false);
});

// Proves an empty selector list fails fast when discovery is off, before any DNS read.
test("no selectors and no discovery throws", async () => {
  const resolver = new FakeDnsResolver();

  await assert.rejects(() => checkDkim("example.com", [], {}, resolver), /Pass at least one selector/);
  assert.equal(resolver.queryCount("TXT", "selector1._domainkey.example.com"), 0);
});

// Proves discovery probes the common names, reports the one it finds and does not report the missing ones.
test("discovery finds selector1 and ignores the missing names", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "selector1._domainkey.example.com", txt(`v=DKIM1; k=rsa; p=${Rsa2048}`));

  const result = await checkDkim("example.com", [], { discoverCommonSelectors: true }, resolver);

  assert.equal(result.findings.length, 0);
  assert.equal(result.selectors.length, DkimCommonSelectors.length);
  const selector1 = selectorOf(result, "selector1");
  assert.equal(selector1.found, true);
  assert.equal(selector1.keyBits, 2048);
  assert.equal(selectorOf(result, "default").found, false);
});

// Proves an h= list of only sha1 is a warning under RFC 8301, even when the key itself is valid.
test("an h= list of only sha1 warns", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=rsa; h=sha1; p=${Rsa2048}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  const finding = required(result, "dkim.sha1-only");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
  assert.equal(finding.docUrl, "https://www.rfc-editor.org/rfc/rfc8301#section-3.1");
});

// Proves an unknown k= value is an error and no key length is guessed.
test("an unknown k= value is a key-type error", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=ecdsa; p=${Rsa2048}`));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  assert.equal(required(result, "dkim.key-type").severity, DeliverabilitySeverity.Error);
  assert.equal(result.selectors[0].keyType, "ecdsa");
  assert.equal(result.selectors[0].keyBits, null);
});

// Proves a TIMEOUT answer is a warning naming the name and status, not an exception.
test("a DNS timeout is a warning", async () => {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", new DnsResult(DnsStatus.timeout, []));

  const result = await checkDkim("example.com", ["q"], {}, resolver);

  const finding = required(result, "dkim.dns-error");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
  assert.ok(finding.message.includes("Timeout"));
});

function resolverWith(publicKey) {
  const resolver = new FakeDnsResolver();
  resolver.set("TXT", "q._domainkey.example.com", txt(`v=DKIM1; k=rsa; p=${publicKey}`));
  return resolver;
}

function txt(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

function dns(...records) {
  return new DnsResult(DnsStatus.ok, records);
}

function selectorOf(result, name) {
  const selector = result.selectors.find((candidate) => candidate.selector === name);
  assert.ok(selector, `no selector result for ${name}`);
  return selector;
}

function required(result, code) {
  const finding = result.findings.find((candidate) => candidate.code === code);
  assert.ok(finding, `no finding has the code ${code}`);
  return finding;
}

function countOf(result, severity) {
  return result.findings.filter((finding) => finding.severity === severity).length;
}
