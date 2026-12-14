// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  CRAWLER_IDS,
  FixEase,
  UNKNOWN_HOW_TO_FIX,
  UNKNOWN_WHY_IT_MATTERS,
  allPlainText,
  hasPlainText,
  plainText,
  ruleRegistry,
} from "../src/index.js";

// Proves every rule of the kit and every crawler id has a plain-language row, so no native finding faces a person raw.
test("EveryRegistryAndCrawlerId_HasRow", () => {
  const missing = [];
  for (const rule of ruleRegistry.allRules()) {
    if (!hasPlainText(rule.id)) {
      missing.push(rule.id);
    }
  }
  for (const id of CRAWLER_IDS) {
    if (!hasPlainText(id)) {
      missing.push(id);
    }
  }

  assert.deepEqual(missing, []);
});

// Proves every row says what is wrong, who it hurts, how to fix it in a CMS and how hard the fix is.
test("EveryRow_IsCompleteAndEasyToActOn", () => {
  for (const entry of allPlainText()) {
    assert.ok(entry.ruleId.length > 0);
    assert.ok(entry.whatIsWrong.endsWith("."), `${entry.ruleId} what is wrong`);
    assert.ok(entry.whyItMatters.endsWith("."), `${entry.ruleId} why it matters`);
    assert.ok(entry.howToFix.endsWith("."), `${entry.ruleId} how to fix`);
    assert.ok(entry.howToFix.length <= 140, `${entry.ruleId} fix is one step`);
    assert.ok([FixEase.Easy, FixEase.Medium, FixEase.Hard].includes(entry.ease), `${entry.ruleId} ease`);
  }
});

// Proves an imported rule with no row keeps the finding message and asks for a developer, and never blocks the report.
test("UnknownRule_KeepsMessageAndAsksForADeveloper", () => {
  const entry = plainText("axe/color-contrast", "The axe rule reported a problem on this element.");

  assert.equal(entry.ruleId, "axe/color-contrast");
  assert.equal(entry.whatIsWrong, "The axe rule reported a problem on this element.");
  assert.equal(entry.whyItMatters, UNKNOWN_WHY_IT_MATTERS);
  assert.equal(entry.howToFix, UNKNOWN_HOW_TO_FIX);
  assert.equal(entry.ease, FixEase.Medium);
  assert.throws(() => plainText("axe/x", " "), /fallback/);
});
