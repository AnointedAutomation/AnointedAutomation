// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { toJsonText } from "../src/index.js";

/**
 * Proves a non-ASCII name is escaped as `\uXXXX` with upper-case hex digits, the way the .NET serializer writes it,
 * so the two stacks produce the same bytes for `José Ñúñez 李雷`.
 */
test("json escapes non-ASCII like the dotnet writer", () => {
  assert.equal(toJsonText("José Ñúñez 李雷"), '"Jos\\u00E9 \\u00D1\\u00FA\\u00F1ez \\u674E\\u96F7"');
});

/**
 * Proves the HTML-sensitive printable characters are escaped, so a JSON document can be embedded in a page.
 */
test("json escapes the html-sensitive characters", () => {
  assert.equal(toJsonText("a&b<c>d'e+f"), '"a\\u0026b\\u003Cc\\u003Ed\\u0027e\\u002Bf"');
});

/**
 * Proves a quote, a backslash and a line feed use the short escapes every JSON reader understands.
 */
test("json escapes a quote, a backslash and a line feed", () => {
  assert.equal(toJsonText('a"b\\c\nd'), '"a\\"b\\\\c\\nd"');
});

/**
 * Proves empty containers stay on one line, as the .NET writer prints them.
 */
test("json writes empty containers inline", () => {
  assert.equal(toJsonText({ findings: [], lines: [] }), '{\n  "findings": [],\n  "lines": []\n}');
});

/**
 * Proves the writer indents with two spaces and keeps the member order the document declares, which is what holds the
 * two stacks to the same bytes.
 */
test("json indents with two spaces and keeps order", () => {
  assert.equal(toJsonText({ b: 1, a: true, c: null }), '{\n  "b": 1,\n  "a": true,\n  "c": null\n}');
});

/**
 * Proves an object with a toJSON method is written through that method, so a document controls its own order.
 */
test("json writes an object through toJSON", () => {
  const document = { toJSON: () => ({ only: "this" }) };
  assert.equal(toJsonText(document), '{\n  "only": "this"\n}');
});

/**
 * Proves a fractional amount is refused instead of being written as a floating point number.
 */
test("json refuses a fractional number", () => {
  assert.throws(() => toJsonText({ amountMinor: 1.5 }), TypeError);
});

/**
 * Proves a nested list of objects is indented once per level, so a statement list reads as the .NET output does.
 */
test("json indents nested lists", () => {
  assert.equal(toJsonText([{ a: 1 }]), '[\n  {\n    "a": 1\n  }\n]');
});
