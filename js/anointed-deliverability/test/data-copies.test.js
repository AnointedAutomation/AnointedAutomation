// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";

const DOTNET_ROOT = new URL("../../../dotnet/AnointedAutomation.Deliverability/", import.meta.url);
const DATA_ROOT = new URL("../data/", import.meta.url);

// Proves the two data tables in this package are byte-identical to the files the .NET package embeds, so a rule,
// weight, shortener or keyword can never drift between the stacks.
test("dataCopies_matchDotnetOriginals", () => {
  const pairs = [
    ["tendlc-rules.json", new URL("TenDlc/tendlc-rules.json", DOTNET_ROOT)],
    ["readiness-weights.json", new URL("Readiness/requirements.json", DOTNET_ROOT)],
  ];

  for (const [copyName, originalUrl] of pairs) {
    const copy = readFileSync(new URL(copyName, DATA_ROOT));
    const original = readFileSync(originalUrl);
    assert.ok(copy.equals(original), `data/${copyName} is not byte-identical to ${originalUrl.pathname}.`);
  }
});
