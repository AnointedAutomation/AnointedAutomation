// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { caseNames, expected, inputOf, renderCase, storedFiles } from "./fixture.js";

/**
 * Proves every shared case and every expected file it produces match byte for byte, as one named subtest per case and
 * file: `receipt.json`, `receipt.html`, `receipt.txt`, `statements.json` and each household's `statement-<id>.html`
 * and `.txt`. One changed byte in either stack fails the named case.
 */
test("every case and file matches the stored bytes", async (t) => {
  for (const caseName of caseNames()) {
    const { outputs } = renderCase(caseName);
    for (const [fileName, text] of outputs) {
      await t.test(`case ${caseName} ${fileName} matches`, () => {
        assert.equal(text, expected(caseName, fileName), `${caseName}/${fileName} differs from the stored file.`);
      });
    }
  }
});

/**
 * Proves every receipt case writes exactly the stored `receipt.json`, byte for byte, as one named subtest per case, so
 * a receipt field, a code, a severity or a message that drifts on either stack fails its own case.
 */
test("every receipt case matches its receipt json", async (t) => {
  const receiptCases = caseNames().filter((caseName) => inputOf(caseName).kind === "receipt");

  assert.notEqual(receiptCases.length, 0, "The fixtures hold no receipt case to compare.");
  for (const caseName of receiptCases) {
    await t.test(`receipt case ${caseName} matches`, () => {
      const { outputs } = renderCase(caseName);

      assert.equal(
        outputs.get("receipt.json"),
        expected(caseName, "receipt.json"),
        `${caseName}/receipt.json differs from the stored file.`,
      );
    });
  }
});

/**
 * Proves no stored expected file is skipped: the files this stack produces for a case are exactly the stored files of
 * that case, `input.json` aside, so a newly stored file cannot pass unread.
 */
test("every stored file is compared", async (t) => {
  for (const caseName of caseNames()) {
    const produced = [...renderCase(caseName).outputs.keys()].sort();
    const stored = storedFiles(caseName).filter((fileName) => fileName !== "input.json");

    await t.test(`case ${caseName} covers every stored file`, () => {
      assert.deepEqual(produced, stored);
    });
  }
});

/**
 * Proves the matrix reaches the three output shapes the issue names: a receipt as HTML, a receipt as plain text, the
 * statement list, and a household statement as both HTML and plain text.
 */
test("the matrix covers html, text and statement files", () => {
  const files = new Set();
  for (const caseName of caseNames()) {
    for (const fileName of renderCase(caseName).outputs.keys()) {
      files.add(fileName);
    }
  }

  assert.ok(files.has("receipt.html"), "The matrix must compare a receipt HTML file.");
  assert.ok(files.has("receipt.txt"), "The matrix must compare a receipt text file.");
  assert.ok(files.has("statements.json"), "The matrix must compare a statement list.");
  assert.ok([...files].some((fileName) => fileName.startsWith("statement-hh-") && fileName.endsWith(".html")),
    "The matrix must compare a household statement HTML file.");
  assert.ok([...files].some((fileName) => fileName.startsWith("statement-hh-") && fileName.endsWith(".txt")),
    "The matrix must compare a household statement text file.");
});

/**
 * Proves the Unicode case reaches the HTML encoder: the accented name is written as numeric entities in the HTML and
 * as the real characters in the text, so the two renderings of one receipt stay in step.
 */
test("the unicode case proves the html encoding", () => {
  const { outputs } = renderCase("unicode-names");

  assert.match(outputs.get("receipt.html"), /Jos&#233; &#209;&#250;&#241;ez 李雷/u);
  assert.match(outputs.get("receipt.txt"), /José Ñúñez 李雷/u);
});
