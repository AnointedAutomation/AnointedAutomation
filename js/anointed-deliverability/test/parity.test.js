// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import {
  checkDkim,
  checkDmarc,
  checkSpf,
  DeliverabilityReport,
} from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";
import { FakeDnsResolver } from "./fake-resolver.js";

// Covers #845: the npm port returns the same findings as the .NET package for every shared fixture. The expected files
// in fixtures/parity/expected were written by the .NET package itself, so a change to a code, severity, message,
// evidence or docUrl on either side fails here. The comparison is on the parsed JSON, because the .NET serializer
// escapes characters such as '+' and '\'' that JSON.stringify leaves alone; the documents are equal either way.

const cases = JSON.parse(readFileSync(new URL("./fixtures/parity/cases.json", import.meta.url), "utf8"));

for (const entry of cases) {
  // Proves the npm port writes the same JSON as the .NET package for this shared fixture.
  test(`the ${entry.name} output matches the .NET package`, async () => {
    const actual = await run(entry);
    const expected = JSON.parse(
      readFileSync(new URL(`./fixtures/parity/expected/${entry.name}.json`, import.meta.url), "utf8"),
    );

    assert.deepEqual(actual, expected);
  });
}

/**
 * Runs one shared fixture and returns the report as the plain object the .NET package writes.
 *
 * @param {object} entry The fixture.
 * @returns {Promise<object>} The parsed report.
 */
async function run(entry) {
  const resolver = resolverFor(entry);

  if (entry.check === "spf") {
    return JSON.parse(JSON.stringify(reportOf((await checkSpf(entry.domain, resolver)).findings)));
  }
  if (entry.check === "dkim") {
    const options = { discoverCommonSelectors: entry.discover === true };
    return JSON.parse(JSON.stringify(reportOf((await checkDkim(entry.domain, entry.selectors, options, resolver)).findings)));
  }
  if (entry.check === "dmarc") {
    return JSON.parse(
      JSON.stringify(reportOf((await checkDmarc(entry.domain, entry.organizationalDomain, resolver)).findings)),
    );
  }
  throw new Error(`Unknown check ${entry.check}.`);
}

function reportOf(findings) {
  const report = new DeliverabilityReport();
  report.addRange(findings);
  return report;
}

function resolverFor(entry) {
  const resolver = new FakeDnsResolver();
  for (const answer of entry.dns ?? []) {
    resolver.set(answer.type, answer.name, new DnsResult(DnsStatus.ok, answer.records));
  }
  return resolver;
}
