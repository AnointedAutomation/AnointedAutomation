// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFile, readdir } from "node:fs/promises";
import test from "node:test";
import {
  A11yImpact,
  A11ySource,
  A11yStatus,
  evaluatePage,
  evaluateSite,
  ruleRegistry,
} from "../src/index.js";

const FIXTURE_ROOT = new URL("../../../fixtures/a11y-audit/", import.meta.url);
const README = new URL("../README.md", import.meta.url);
const DOTNET_README = new URL("../../../dotnet/AnointedAutomation.A11yAudit/README.md", import.meta.url);
const PAGE_BASE = "https://example.org/";
const COVERAGE_START = "<!-- coverage:start -->";
const COVERAGE_END = "<!-- coverage:end -->";
const PAGE_COUNT = 10;

/** The rules the .NET kit ships before the npm port (#857), so this kit skips their folders and coverage rows. */
const NATIVE_ONLY = new Set(
  JSON.parse(await readText(new URL("native-only-rules.json", FIXTURE_ROOT))).rules,
);

/** The first page of the small site a site rule is evaluated on; it offers a help link. */
const SITE_MATE_PAGE = `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Home</title>
</head>
<body>
<main>
<h1>Home</h1>
<a href="/help">Help</a>
</main>
</body>
</html>
`;

const IMPACT_NAMES = {
  [A11yImpact.Minor]: "minor",
  [A11yImpact.Moderate]: "moderate",
  [A11yImpact.Serious]: "serious",
  [A11yImpact.Critical]: "critical",
};

const SOURCE_NAMES = {
  [A11ySource.Native]: "native",
  [A11ySource.Axe]: "axe",
  [A11ySource.Both]: "both",
};

async function readText(url) {
  return readFile(url, "utf8");
}

async function listPages() {
  const names = await readdir(new URL("pages/", FIXTURE_ROOT));
  return names
    .filter((name) => name.endsWith(".html"))
    .map((name) => name.slice(0, -".html".length))
    .sort();
}

/** Runs one async check over every fixture page, reading its html, after asserting the page count. */
async function eachPage(check) {
  const pages = await listPages();
  assert.equal(pages.length, PAGE_COUNT);
  for (const name of pages) {
    const html = await readText(new URL(`pages/${name}.html`, FIXTURE_ROOT));
    await check(name, html);
  }
}

async function listRuleFolders() {
  const entries = await readdir(new URL("rules/", FIXTURE_ROOT), { withFileTypes: true });
  return entries
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name)
    .sort();
}

/** Tells whether a rule id belongs to the site rules, which need more than one page. */
function isSiteRule(ruleId) {
  return ruleRegistry.siteRules.some((entry) => entry.rule.id === ruleId);
}

/** Runs the fixture of one rule: a page rule on its own page, a site rule on the page plus the help page. */
function findingsFor(ruleId, html, url) {
  if (!isSiteRule(ruleId)) {
    return evaluatePage(html, { pageUrl: url, truncated: false });
  }
  return evaluateSite([
    { context: { pageUrl: `${PAGE_BASE}site-mate`, truncated: false }, html: SITE_MATE_PAGE },
    { context: { pageUrl: url, truncated: false }, html },
  ]);
}

/** Writes the shared page result: the URL, its transport fields and its findings. */
function serializePage(url, html, findings) {
  const page = {
    url,
    finalUrl: null,
    statusCode: null,
    contentType: null,
    bytesRead: Buffer.byteLength(html, "utf8"),
    truncated: false,
    failure: null,
    findings: findings.map((finding) => ({
      ruleId: finding.ruleId,
      status: finding.status === A11yStatus.NeedsReview ? "needsReview" : "failed",
      impact: IMPACT_NAMES[finding.impact],
      pageUrl: finding.pageUrl,
      path: finding.path,
      snippet: finding.snippet,
      message: finding.message,
      line: finding.line,
      column: finding.column,
      source: SOURCE_NAMES[finding.source],
    })),
  };
  return JSON.stringify(page, null, 2) + "\n";
}

/** Builds the page result of one whole-page fixture. */
function pageResult(name, html) {
  const url = PAGE_BASE + name;
  return serializePage(url, html, evaluatePage(html, { pageUrl: url, truncated: false }));
}

/** Reads the shared coverage table. */
async function readCoverage() {
  const rows = JSON.parse(await readText(new URL("coverage.json", FIXTURE_ROOT)));
  assert.ok(Array.isArray(rows), "coverage.json is an array.");
  return rows;
}

/** Writes the Markdown coverage table both READMEs carry. */
function renderCoverage(rows) {
  const lines = ["| Criterion | Level | Status | Rules | Reason |", "| --- | --- | --- | --- | --- |"];
  for (const row of rows) {
    lines.push(`| ${row.criterion} | ${row.level} | ${row.status} | ${row.rules.join(", ")} | ${row.reason} |`);
  }
  return lines.join("\n");
}

/** Reads the coverage table of one README, between its markers. */
function readReadmeTable(text, path) {
  const start = text.indexOf(COVERAGE_START);
  assert.notEqual(start, -1, `The README '${path}' has no coverage:start marker.`);
  const end = text.indexOf(COVERAGE_END, start);
  assert.notEqual(end, -1, `The README '${path}' has no coverage:end marker.`);
  return text
    .slice(start + COVERAGE_START.length, end)
    .replaceAll("\r\n", "\n")
    .trim();
}

/** Shuffles with a fixed seed, so the determinism test is the same on every run. */
function shuffle(values, seed) {
  const result = [...values];
  let state = seed >>> 0;
  for (let i = result.length - 1; i > 0; i--) {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    const j = state % (i + 1);
    const swap = result[i];
    result[i] = result[j];
    result[j] = swap;
  }
  return result;
}

/** Evaluates the pages in the given order and joins their page results, sorted by URL. */
async function output(names) {
  const results = [];
  for (const name of names) {
    const html = await readText(new URL(`pages/${name}.html`, FIXTURE_ROOT));
    results.push({ url: PAGE_BASE + name, json: pageResult(name, html) });
  }
  results.sort((left, right) => (left.url < right.url ? -1 : left.url > right.url ? 1 : 0));
  return results.map((entry) => entry.json).join("");
}

/**
 * Proves the registry and the fixture folders name the same rules, and that every rule folder has its pass page,
 * fail page and golden result, so a rule cannot land without the pages that prove it.
 */
test("EveryRegisteredRule_HasPassAndFailFixtures", async () => {
  const ids = ruleRegistry.allRules().map((rule) => rule.id).sort();
  const allFolders = await listRuleFolders();
  const folders = allFolders.filter((folder) => !NATIVE_ONLY.has(folder));

  assert.deepEqual(ids, folders);
  for (const id of NATIVE_ONLY) {
    assert.ok(allFolders.includes(id), `The .NET only rule '${id}' has no fixture folder.`);
    assert.equal(ids.includes(id), false, `The .NET only rule '${id}' is also in the JavaScript registry.`);
  }
  for (const folder of folders) {
    for (const file of ["pass.html", "fail.html", "fail.expected.json"]) {
      const text = await readText(new URL(`rules/${folder}/${file}`, FIXTURE_ROOT));
      assert.ok(text.length > 0, `The rule '${folder}' has an empty ${file}.`);
    }
  }
});

/**
 * Proves a rule's pass page produces no finding for that rule, so the pass half of every rule fixture is real.
 */
test("RulePass_ProducesNoFindingForThatRule", async () => {
  const rules = ruleRegistry.allRules();

  for (const rule of rules) {
    const url = `${PAGE_BASE}rules/${rule.id}/pass`;
    const html = await readText(new URL(`rules/${rule.id}/pass.html`, FIXTURE_ROOT));
    const findings = findingsFor(rule.id, html, url);
    assert.deepEqual(findings.filter((finding) => finding.ruleId === rule.id), []);
  }
});

/**
 * Proves a rule's fail page produces exactly the golden page result, so the fail half of every rule fixture and its
 * review against WCAG stay in step with the engine.
 */
test("RuleFail_MatchesExpected", async () => {
  const rules = ruleRegistry.allRules();

  for (const rule of rules) {
    const url = `${PAGE_BASE}rules/${rule.id}/fail`;
    const html = await readText(new URL(`rules/${rule.id}/fail.html`, FIXTURE_ROOT));
    const actual = serializePage(url, html, findingsFor(rule.id, html, url));
    const expected = (await readText(new URL(`rules/${rule.id}/fail.expected.json`, FIXTURE_ROOT))).replaceAll("\r\n", "\n");
    assert.equal(actual, expected, `The golden of '${rule.id}' is out of date.`);
  }
});

/**
 * Proves each of the ten whole pages produces exactly its golden page result, so a change to a rule, the parser or
 * the JSON shape shows up as a named fixture difference instead of a silent report change.
 */
test("Page_MatchesGolden", async () => {
  await eachPage(async (name, html) => {
    const actual = pageResult(name, html);
    const expected = (await readText(new URL(`pages/${name}.expected.json`, FIXTURE_ROOT))).replaceAll("\r\n", "\n");
    assert.equal(actual, expected, `The golden of '${name}' is out of date.`);
  });
});

/**
 * Proves the page results are the same bytes when the pages arrive in a different order: in crawl order, reversed and
 * shuffled with the seed 20261210. The output is sorted by URL, so a finding cannot depend on what ran before it.
 */
test("ShuffledInput_ByteIdenticalOutput", async () => {
  const pages = await listPages();
  assert.equal(pages.length, PAGE_COUNT);

  const inOrder = await output(pages);
  assert.equal(await output([...pages].reverse()), inOrder);
  assert.equal(await output(shuffle(pages, 20261210)), inOrder);
});

/**
 * Proves the coverage table agrees with the registry: every listed rule id exists, every row has a valid status and
 * level, a manual row names no rule, a checked or partly row names one, and every criterion of a registered rule
 * appears, so the README cannot claim a rule the kit does not have.
 */
test("Coverage_RegistryAndTableAgree", async () => {
  const rows = await readCoverage();
  const rules = ruleRegistry.allRules();
  const byId = new Map(rules.map((rule) => [rule.id, rule]));
  const criteria = new Set();

  for (const row of rows) {
    assert.equal(criteria.has(row.criterion), false, `The coverage table lists '${row.criterion}' twice.`);
    criteria.add(row.criterion);
    assert.ok(row.level === "A" || row.level === "AA", `The criterion '${row.criterion}' has the level '${row.level}'.`);
    assert.ok(
      row.status === "checked" || row.status === "partly" || row.status === "manual",
      `The criterion '${row.criterion}' has the status '${row.status}'.`,
    );

    if (row.status === "manual") {
      assert.deepEqual(row.rules, [], `The manual row '${row.criterion}' names a rule.`);
    } else {
      assert.ok(row.rules.length > 0, `The '${row.status}' row '${row.criterion}' names no rule.`);
    }

    for (const id of row.rules) {
      if (NATIVE_ONLY.has(id)) {
        continue;
      }
      assert.ok(byId.has(id), `The criterion '${row.criterion}' names the unknown rule '${id}'.`);
      assert.ok(byId.get(id).criteria.includes(row.criterion), `The rule '${id}' does not test '${row.criterion}'.`);
    }
  }

  for (const rule of rules) {
    for (const criterion of rule.criteria) {
      assert.ok(criteria.has(criterion), `The rule '${rule.id}' tests '${criterion}', which the table does not list.`);
    }
  }
});

/**
 * Proves both package READMEs carry the coverage table the JSON describes, block for block, so the table a reader sees
 * is the table the tests check and not a hand copy that drifted.
 */
test("Coverage_ReadmeTableMatchesJson", async () => {
  const rendered = renderCoverage(await readCoverage());

  assert.equal(readReadmeTable(await readText(README), "README.md"), rendered);
  assert.equal(readReadmeTable(await readText(DOTNET_README), "dotnet README"), rendered);
});

/**
 * Proves the coverage table lists every WCAG 2.2 A and AA success criterion, in order and with no duplicate: the list
 * below is the W3C quick reference with 4.1.1 left out because WCAG 2.2 removed it.
 */
test("Coverage_ListsEveryWcag22AandAACriterion", async () => {
  const expected = [
    "1.1.1", "1.2.1", "1.2.2", "1.2.3", "1.2.4", "1.2.5", "1.3.1", "1.3.2", "1.3.3", "1.3.4", "1.3.5",
    "1.4.1", "1.4.2", "1.4.3", "1.4.4", "1.4.5", "1.4.10", "1.4.11", "1.4.12", "1.4.13",
    "2.1.1", "2.1.2", "2.1.4", "2.2.1", "2.2.2", "2.3.1", "2.4.1", "2.4.2", "2.4.3", "2.4.4",
    "2.4.5", "2.4.6", "2.4.7", "2.4.11", "2.5.1", "2.5.2", "2.5.3", "2.5.4", "2.5.7", "2.5.8",
    "3.1.1", "3.1.2", "3.2.1", "3.2.2", "3.2.3", "3.2.4", "3.2.6", "3.3.1", "3.3.2", "3.3.3", "3.3.4",
    "3.3.7", "3.3.8", "4.1.2", "4.1.3",
  ];

  const rows = await readCoverage();
  assert.equal(expected.length, 55);
  assert.deepEqual(rows.map((row) => row.criterion), expected);
});

/**
 * Proves the two stacks agree: the Node page result for every fixture equals the shared golden file, which the .NET
 * test `Page_MatchesGolden` checks byte for byte. One file, two readers, one answer.
 */
test("parity: page outputs equal .NET goldens", async () => {
  await eachPage(async (name, html) => {
    const expected = (await readText(new URL(`pages/${name}.expected.json`, FIXTURE_ROOT))).replaceAll("\r\n", "\n");
    assert.equal(pageResult(name, html), expected, `The stacks disagree on '${name}'.`);
  });
});
