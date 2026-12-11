// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import test from "node:test";
import { fileURLToPath } from "node:url";
import {
  DeliverabilityFinding,
  DeliverabilityReport,
  DeliverabilitySeverity,
  FINDING_CODES,
  audit,
} from "../src/index.js";
import { resolverFromFixture } from "./fixture-resolver.js";

const folder = new URL("../../../fixtures/deliverability/", import.meta.url);
const names = readdirSync(folder)
  .filter((name) => name.endsWith(".json") && name !== "codes.json")
  .sort();

function fixture(name) {
  return JSON.parse(readFileSync(new URL(name, folder), "utf8"));
}

function optionsOf(entry) {
  return {
    selectors: entry.selectors,
    headers: entry.headers,
    profile: entry.profile,
    campaign: entry.campaign,
  };
}

/**
 * Proves the npm audit writes exactly the JSON recorded in the shared fixture, so the .NET test can assert the same
 * text and the two stacks cannot drift.
 */
for (const file of names) {
  test(`fixture ${file} writes the shared expected json`, async () => {
    const entry = fixture(file);

    const result = await audit(entry.domain, optionsOf(entry), resolverFromFixture(entry));

    assert.equal(JSON.stringify(result), entry.expected.json);
    assert.equal(result.score, entry.expected.score);
    assert.deepEqual(
      result.report.findings.map((finding) => `${finding.code}:${finding.severity}`),
      entry.expected.codes,
    );
  });
}

/**
 * Proves the order of the answer table does not change a single byte, so the findings are deterministic.
 */
for (const file of ["clean.json", "campaign.json"]) {
  test(`fixture ${file} is stable when the records are reversed`, async () => {
    const entry = fixture(file);

    const result = await audit(entry.domain, optionsOf(entry), resolverFromFixture(entry, true));

    assert.equal(JSON.stringify(result), entry.expected.json);
  });
}

/**
 * Proves the shared catalogue lists exactly the codes this package can report, with the same severities.
 */
test("catalogue matches every export code and severity", () => {
  const catalogue = JSON.parse(readFileSync(new URL("codes.json", folder), "utf8")).codes;

  assert.deepEqual(Object.keys(catalogue).sort(), Object.keys(FINDING_CODES).sort());
  for (const [code, severity] of Object.entries(catalogue)) {
    assert.equal(FINDING_CODES[code], severity);
  }
});

/**
 * Proves every catalogued code can carry its severity into a report, so no code is left unchecked.
 */
test("every catalogued code round trips at its severity", () => {
  for (const [code, severity] of Object.entries(FINDING_CODES)) {
    const report = new DeliverabilityReport();
    report.add(new DeliverabilityFinding(
      code,
      DeliverabilitySeverity[severity.charAt(0).toUpperCase() + severity.slice(1)],
      "A message.",
      "evidence",
      "https://www.rfc-editor.org/rfc/rfc7208",
    ));

    assert.equal(report.findings[0].code, code);
    assert.equal(report.findings[0].severity, severity);
  }
});

/**
 * Proves the two rules tables are the same file content, so a threshold changes in both stacks at once.
 */
test("campaign rules are identical in both stacks", () => {
  const dotnet = readFileSync(
    fileURLToPath(new URL("../../../dotnet/AnointedAutomation.Deliverability/rules/campaign-rules.json", import.meta.url)),
    "utf8",
  );
  const js = readFileSync(fileURLToPath(new URL("../src/rules/campaign-rules.json", import.meta.url)), "utf8");

  assert.equal(dotnet, js);
});
