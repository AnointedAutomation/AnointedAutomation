// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  A11yFinding,
  A11yImpact,
  A11yLevel,
  A11yRule,
  A11ySource,
  A11yStatus,
  compareFindings,
  ruleRegistry,
} from "../src/index.js";

const HELP_URL = "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content";

test("a rule with a bad criterion throws", () => {
  assert.throws(
    () => new A11yRule("img-alt", ["1.1"], A11yLevel.A, A11yImpact.Serious, "Give the image a short alt text.", HELP_URL),
    TypeError,
  );
});

test("a long snippet is escaped and cut to 200 characters", () => {
  const finding = new A11yFinding(
    "img-alt",
    A11yStatus.Failed,
    A11yImpact.Serious,
    "https://example.com/",
    "html > body > img:nth-of-type(1)",
    `<b>${"x".repeat(497)}`,
    "Give the image a short alt text.",
    1,
    1,
    A11ySource.Native,
  );

  assert.equal(finding.snippet.length, 200);
  assert.equal(finding.snippet.includes("<"), false);
});

// Proves the public positional constructor and the fromOptions factory produce the same finding.
test("fromOptions builds the same finding as the positional constructor", () => {
  const positional = new A11yFinding(
    "img-alt",
    A11yStatus.Failed,
    A11yImpact.Serious,
    "https://example.com/",
    "html > body > img:nth-of-type(1)",
    "<img src=\"x\">",
    "Give the image a short alt text.",
    1,
    1,
    A11ySource.Native,
    "Logo",
    "Header",
  );
  const fromOptions = A11yFinding.fromOptions({
    ruleId: "img-alt",
    status: A11yStatus.Failed,
    impact: A11yImpact.Serious,
    pageUrl: "https://example.com/",
    path: "html > body > img:nth-of-type(1)",
    snippet: "<img src=\"x\">",
    message: "Give the image a short alt text.",
    line: 1,
    column: 1,
    source: A11ySource.Native,
    elementText: "Logo",
    headingText: "Header",
  });
  assert.deepEqual(fromOptions, positional);
});

test("a finding without an impact throws", () => {
  assert.throws(
    () => new A11yFinding(
      "img-alt",
      A11yStatus.Failed,
      A11yImpact.None,
      "https://example.com/",
      "html > body > img:nth-of-type(1)",
      "<img src=\"x\">",
      "Give the image a short alt text.",
      1,
      1,
      A11ySource.Native,
    ),
    TypeError,
  );
});

test("every registered rule has a criterion, level, impact, help and URL", () => {
  for (const rule of ruleRegistry.allRules()) {
    assert.ok(rule.id.trim().length > 0, "A rule has no id.");
    assert.ok(rule.criteria.length > 0, `The rule '${rule.id}' has no WCAG criterion.`);
    for (const criterion of rule.criteria) {
      assert.match(criterion, /^\d\.\d{1,2}\.\d{1,2}$/, `The rule '${rule.id}' has the criterion '${criterion}'.`);
    }
    assert.notEqual(rule.level, A11yLevel.None, `The rule '${rule.id}' has no level.`);
    assert.notEqual(rule.impact, A11yImpact.None, `The rule '${rule.id}' has no impact.`);
    assert.ok(rule.help.trim().length > 0, `The rule '${rule.id}' has no help text.`);
    assert.ok(rule.helpUrl.startsWith("https://www.w3.org/WAI/WCAG22/Understanding/"), `The rule '${rule.id}' has the help URL '${rule.helpUrl}'.`);
  }
});

test("an unknown rule id throws", () => {
  assert.throws(() => ruleRegistry.find("no-such-rule"), /No accessibility rule has the id 'no-such-rule'/);
});

test("enum values equal the .NET values", () => {
  assert.equal(A11yLevel.A, 1);
  assert.equal(A11yLevel.AA, 2);
  assert.equal(A11yImpact.Critical, 4);
  assert.equal(A11yStatus.NeedsReview, 2);
  assert.equal(A11ySource.Both, 3);
});

// Proves the finding order is line, then column, then rule id ordinal, so a page result never depends on rule order.
test("A11yPageResult_UnsortedFindings_SortedByLineThenColumnThenRuleId", () => {
  function finding(ruleId, line, column) {
    return A11yFinding.fromOptions({
      ruleId,
      status: A11yStatus.Failed,
      impact: A11yImpact.Serious,
      pageUrl: "https://example.com/",
      path: "html > body > img:nth-of-type(1)",
      snippet: "<img src=\"x\">",
      message: "Give the image a short alt text.",
      line,
      column,
      source: A11ySource.Native,
    });
  }

  const late = finding("img-alt", 5, 1);
  const sameLineLaterId = finding("label-for", 2, 4);
  const sameLineEarlierId = finding("color-contrast", 2, 4);
  const firstColumn = finding("color-contrast", 2, 1);

  const sorted = [late, sameLineLaterId, firstColumn, sameLineEarlierId].sort(compareFindings);

  assert.equal(sorted.length, 4);
  assert.equal(sorted[0].ruleId, "color-contrast");
  assert.equal(sorted[0].column, 1);
  assert.equal(sorted[1].ruleId, "color-contrast");
  assert.equal(sorted[1].column, 4);
  assert.equal(sorted[2].ruleId, "label-for");
  assert.equal(sorted[3].ruleId, "img-alt");
});
