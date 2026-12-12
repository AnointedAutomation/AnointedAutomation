// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { StatementBuilder } from "../src/index.js";
import { caseNames, renderCase } from "./fixture.js";
import { donor, gift, organization, statementOptions } from "./sample.js";

/**
 * Proves building the same case twice produces the same bytes, so no timestamp, random value or hash order can reach
 * the document.
 */
test("the same case built twice is the same bytes", () => {
  for (const caseName of caseNames()) {
    const first = renderCase(caseName).outputs;
    const second = renderCase(caseName).outputs;

    assert.deepEqual([...first.keys()], [...second.keys()], `${caseName} produced a different file list.`);
    for (const [fileName, text] of first) {
      assert.equal(text, second.get(fileName), `${caseName}/${fileName} changed between two builds.`);
    }
  }
});

/**
 * Proves the order the donors and gifts arrive in cannot change a statement, so a caller's query order is invisible in
 * the document.
 */
test("input order does not change the statement", () => {
  const donors = [
    donor({ id: "donor-b", householdId: "house-7", displayName: "Example Donor B" }),
    donor({ id: "donor-a", householdId: "house-7", displayName: "Example Donor A" }),
  ];
  const gifts = [
    gift({ id: "g0002", donorId: "donor-b", date: "2026-05-01", amountMinor: 10000 }),
    gift({ id: "g0001", donorId: "donor-a", date: "2026-04-01", amountMinor: 25000 }),
    gift({ id: "g0003", donorId: "donor-a", date: "2026-06-01", amountMinor: 5000 }),
  ];

  const forward = StatementBuilder.build(organization(), donors, gifts, 2026, statementOptions());
  const backward = StatementBuilder.build(
    organization(),
    [...donors].reverse(),
    [...gifts].reverse(),
    2026,
    statementOptions(),
  );

  assert.equal(forward[0].toJson(), backward[0].toJson());
});

/**
 * Proves the source never reads the machine clock or a random value, so the issue date and the receipt number are the
 * caller's alone.
 */
test("the source reads no clock and no random value", () => {
  const sourceRoot = new URL("../src/", import.meta.url);
  for (const name of readdirSync(sourceRoot)) {
    if (!name.endsWith(".js")) {
      continue;
    }
    const text = readFileSync(new URL(name, sourceRoot), "utf8");
    for (const forbidden of ["Date.now", "Math.random", "new Date()", "toLocale"]) {
      assert.equal(
        text.includes(forbidden),
        false,
        `${fileURLToPath(new URL(name, sourceRoot))} uses ${forbidden}.`,
      );
    }
  }
});

/**
 * Proves the package ships no runtime dependency, so it installs into a Node service without a tree of packages.
 */
test("the package has no dependencies", () => {
  const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8"));

  assert.equal(manifest.dependencies, undefined);
  assert.equal(manifest.type, "module");
  assert.equal(manifest.engines.node, ">=20");
});
