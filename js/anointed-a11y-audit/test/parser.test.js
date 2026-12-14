// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { parseHtml } from "../src/index.js";

// Proves a doctype and the whitespace after it do not hide the html element's attributes, so lang survives a real page.
test("a doctype keeps the html attributes", () => {
  const document = parseHtml("<!DOCTYPE html>\n<html lang=\"en\"><head><title>t</title></head><body><main>x</main></body></html>");
  const html = document.allElements.find((element) => element.tagName === "html");

  assert.equal(html.getAttribute("lang"), "en");
  assert.equal(html.line, 2);
});
