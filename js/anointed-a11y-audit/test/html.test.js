// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { parseHtml } from "../src/html.js";

/** Finds the first element with a tag, for a readable assertion. */
function first(document, tagName) {
  const element = document.allElements.find((node) => node.tagName === tagName);
  assert.ok(element, `The page has no ${tagName} element.`);
  return element;
}

test("nested and unclosed tags build the expected tree", () => {
  const document = parseHtml("<div><p>a<p>b</div>");
  const div = first(document, "div");

  assert.equal(div.children.length, 2);
  assert.equal(div.children[0].tagName, "p");
  assert.equal(div.children[1].tagName, "p");
  assert.equal(div.children[0].textContent(), "a");
  assert.equal(div.children[1].textContent(), "b");
});

test("void elements take no children", () => {
  const document = parseHtml("<img src=x><span>t</span>");

  assert.equal(first(document, "img").children.length, 0);
  assert.equal(first(document, "span").parent.tagName, "body");
});

test("every attribute quoting style is read", () => {
  const anchor = first(parseHtml("<a href=\"1\" title='2' data-x=3 hidden>"), "a");

  assert.equal(anchor.getAttribute("href"), "1");
  assert.equal(anchor.getAttribute("title"), "2");
  assert.equal(anchor.getAttribute("data-x"), "3");
  assert.equal(anchor.getAttribute("hidden"), "");
  assert.equal(anchor.hasAttribute("hidden"), true);
});

test("entities decode and an unknown entity stays literal", () => {
  assert.equal(first(parseHtml("<p>&amp;&lt;&#65;&#x42;&nbsp;&foo;</p>"), "p").textContent(), "&<AB\u00A0&foo;");
});

test("an svg attribute keeps the viewBox case", () => {
  const document = parseHtml("<svg viewBox=\"0 0 10 10\"><circle cx=\"5\"></circle></svg>");

  assert.equal(first(document, "svg").getAttribute("viewBox"), "0 0 10 10");
});

test("a template and its subtree are dropped", () => {
  const document = parseHtml("<template><img src=\"x\"></template><p>b</p>");

  assert.equal(document.allElements.some((element) => element.tagName === "img"), false);
});

test("script content and comments are skipped", () => {
  const document = parseHtml("<script>var hidden = 1;</script><!--secret--><p>shown</p>");

  assert.equal(first(document, "script").children.length, 0);
  assert.equal(document.root.textContent().includes("secret"), false);
  assert.equal(document.root.textContent().includes("var hidden"), false);
  assert.equal(first(document, "p").textContent(), "shown");
});

test("noscript content is parsed", () => {
  const image = first(parseHtml("<noscript><img src=\"x\"></noscript>"), "img");

  assert.equal(image.parent.tagName, "noscript");
});

test("line and column point at the tag in the source", () => {
  const bold = first(parseHtml("\n <b>"), "b");

  assert.equal(bold.line, 2);
  assert.equal(bold.column, 2);
});

test("one megabyte parses in under one second", () => {
  const block = "<div class=\"a\"><p>text</p></div>";
  const html = block.repeat(Math.ceil((1024 * 1024) / block.length));
  const started = Date.now();

  const document = parseHtml(html);

  const elapsed = Date.now() - started;
  assert.ok(document.root);
  assert.ok(elapsed < 1000, `The parse took ${elapsed} ms.`);
});

test("a non-string input throws", () => {
  assert.throws(() => parseHtml(null), TypeError);
});
