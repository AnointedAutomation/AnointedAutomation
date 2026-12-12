// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import {
  allPlainText,
  countSyllables,
  countWords,
  fleschKincaidGrade,
  templateSentences,
} from "../src/index.js";

// Proves the syllable count follows the documented short formula, so two runs of the same text give the same grade.
test("CountSyllables_KnownWords", () => {
  assert.equal(countSyllables("photo"), 2);
  assert.equal(countSyllables("make"), 1);
  assert.equal(countSyllables("table"), 2);
  assert.equal(countSyllables("24"), 1);
  assert.throws(() => countSyllables(" "), /word/);
});

// Proves every plain-language sentence and every fixed report sentence stays at about grade 9 or lower.
test("AllPlainTextAndTemplates_GradeAtMost9", () => {
  const sentences = [];
  for (const row of allPlainText()) {
    sentences.push(row.whatIsWrong, row.whyItMatters, row.howToFix);
  }
  sentences.push(...templateSentences());

  for (const sentence of sentences) {
    const grade = fleschKincaidGrade(sentence);
    assert.ok(grade <= 9, `'${sentence}' grades ${grade.toFixed(2)}`);
  }
});

// Proves blank text scores zero instead of dividing by zero words.
test("FleschKincaidGrade_BlankText_ScoresZero", () => {
  assert.equal(fleschKincaidGrade(""), 0);
  assert.equal(fleschKincaidGrade("   "), 0);
  assert.equal(countWords("Two words"), 2);
});
