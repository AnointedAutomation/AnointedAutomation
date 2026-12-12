// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";

// Covers #923: the npm kit reads the same data tables the .NET package embeds, copied into `data/`, so one source of
// rules and weights serves both stacks. This test reads both files as raw bytes and compares them, so an edit on
// either side that is not copied to the other fails here.

const COPIES = [
  ["readiness-weights.json", "../../../dotnet/AnointedAutomation.Deliverability/Readiness/requirements.json"],
  ["tendlc-rules.json", "../../../dotnet/AnointedAutomation.Deliverability/TenDlc/tendlc-rules.json"],
];

// Proves each shipped table is byte-identical to its .NET original, so the readiness score and the 10DLC rules cannot
// drift between the two kits.
test("dataCopies_matchDotnetOriginals", () => {
  for (const [copy, original] of COPIES) {
    const copyBytes = readFileSync(new URL(`../data/${copy}`, import.meta.url));
    const originalBytes = readFileSync(new URL(original, import.meta.url));

    assert.ok(
      copyBytes.equals(originalBytes),
      `The copy data/${copy} differs from the .NET original ${original}. Copy the .NET file again.`,
    );
  }
});
