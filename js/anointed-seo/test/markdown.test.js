// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  acceptsMarkdown,
  createExpressHandler,
  createWebHandler,
  handleMarkdown,
  htmlToMarkdown,
  MARKDOWN_CONTENT_TYPE,
  normalizePath,
} from "../src/markdown.js";

const PAGE =
  "<!doctype html><html><head><title>Pricing</title>" +
  '<script type="application/ld+json">{"@type":"Product","name":"Lamp"}</script>' +
  "<style>.x{color:red}</style></head><body>" +
  '<header><nav><a href="/">Home</a></nav></header>' +
  "<main><h1>Simple pricing</h1><p>One plan, <strong>no surprises</strong>.</p>" +
  "<h2>Included</h2><ul><li>Hosting</li><li>Support</li></ul>" +
  "<table><tr><th>Plan</th><th>Price</th></tr><tr><td>Pro</td><td>$10</td></tr></table>" +
  '<p>Read the <a href="https://example.com/docs">docs</a>.</p></main>' +
  "<footer>Built by us</footer><script>alert('x')</script><svg /></body></html>";

test("converts content and drops chrome", () => {
  const markdown = htmlToMarkdown(PAGE);

  assert.ok(markdown.includes("# Simple pricing"));
  assert.ok(markdown.includes("**no surprises**"));
  assert.ok(markdown.includes("- Hosting"));
  assert.ok(markdown.includes("[docs](https://example.com/docs)"));
  assert.ok(markdown.includes("| Plan | Price |"));
  assert.ok(markdown.includes("| --- | --- |"));
  assert.ok(markdown.includes("| Pro | $10 |"));
  assert.ok(!markdown.includes("Home"));
  assert.ok(!markdown.includes("Built by us"));
  assert.ok(!markdown.includes("alert"));
});

test("keeps JSON-LD facts", () => {
  const markdown = htmlToMarkdown(PAGE);

  assert.ok(markdown.includes("## Structured data"));
  assert.ok(markdown.includes("```json"));
  assert.ok(markdown.includes('"@type":"Product"'));
});

test("blank HTML converts to an empty document", () => {
  assert.equal(htmlToMarkdown(null), "");
  assert.equal(htmlToMarkdown("   "), "");
});

test("tag names that shadow Object.prototype do not crash the renderer", () => {
  assert.equal(htmlToMarkdown("<p>a<constructor>b</constructor></p>"), "ab");
  assert.equal(htmlToMarkdown("<p>a<toString>b</toString>c</p>"), "abc");
  assert.equal(htmlToMarkdown("<p>a<valueOf>b</valueOf></p>"), "ab");
});

test("acceptsMarkdown respects q-values", () => {
  assert.equal(acceptsMarkdown("text/markdown"), true);
  assert.equal(acceptsMarkdown("text/markdown, text/html;q=0.5"), true);
  assert.equal(acceptsMarkdown("text/html;q=0.2, text/markdown;q=0.9"), true);
  assert.equal(acceptsMarkdown("text/html, text/markdown;q=0.9"), false);
  assert.equal(acceptsMarkdown("text/html"), false);
  assert.equal(acceptsMarkdown("*/*"), false);
  assert.equal(acceptsMarkdown(undefined), false);
  assert.equal(acceptsMarkdown(""), false);
});

test("serves Markdown for Accept: text/markdown", () => {
  const response = handleMarkdown({
    method: "GET",
    path: "/pricing",
    accept: "text/markdown",
    htmlFor: (path) => (path === "/pricing" ? PAGE : null),
  });

  assert.equal(response.handled, true);
  assert.equal(response.statusCode, 200);
  assert.equal(response.contentType, MARKDOWN_CONTENT_TYPE);
  assert.equal(response.vary, "Accept");
  assert.ok(response.body.includes("# Simple pricing"));
});

test("passes through HTML by default", () => {
  const response = handleMarkdown({ method: "GET", path: "/pricing", accept: "text/html", htmlFor: () => PAGE });

  assert.equal(response.handled, false);
  assert.equal(response.body, "");
  assert.equal(response.vary, "Accept");
});

test("serves the .md URL without the suffix and ignores the query", () => {
  let requested;
  const response = handleMarkdown({
    method: "GET",
    path: "/pricing.md?ref=agent",
    htmlFor: (path) => {
      requested = path;
      return PAGE;
    },
  });

  assert.equal(requested, "/pricing");
  assert.equal(response.handled, true);
  assert.ok(response.body.includes("# Simple pricing"));
});

test("a missing .md page answers 404", () => {
  const response = handleMarkdown({ method: "GET", path: "/missing.md", htmlFor: () => null });

  assert.equal(response.handled, true);
  assert.equal(response.statusCode, 404);
});

test("rejects methods other than GET and HEAD", () => {
  const response = handleMarkdown({ method: "POST", path: "/pricing", accept: "text/markdown", htmlFor: () => PAGE });

  assert.equal(response.handled, true);
  assert.equal(response.statusCode, 405);
});

test("normalizes paths", () => {
  assert.equal(normalizePath(""), "/");
  assert.equal(normalizePath("pricing?x=1"), "/pricing");
  assert.equal(normalizePath("/pricing.md#top"), "/pricing.md");
});

test("the Express handler writes Markdown and calls next otherwise", () => {
  const handler = createExpressHandler({ htmlFor: () => PAGE });
  const written = [];
  let nextCalls = 0;
  const res = {
    headers: {},
    setHeader(name, value) {
      this.headers[name] = value;
    },
    statusCode: 0,
    end(body) {
      written.push(body);
    },
  };

  handler({ method: "GET", url: "/pricing", headers: { accept: "text/markdown" } }, res, () => {
    nextCalls += 1;
  });

  assert.equal(nextCalls, 0);
  assert.equal(res.statusCode, 200);
  assert.equal(res.headers.Vary, "Accept");
  assert.ok(written[0].includes("# Simple pricing"));

  handler({ method: "GET", url: "/pricing", headers: { accept: "text/html" } }, res, () => {
    nextCalls += 1;
  });
  assert.equal(nextCalls, 1);
});

test("the web handler returns a Response or null", async () => {
  const handler = createWebHandler({ htmlFor: () => PAGE });

  const response = await handler(
    new Request("https://example.com/pricing", { headers: { accept: "text/markdown" } }),
  );
  assert.ok(response instanceof Response);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Vary"), "Accept");
  assert.ok((await response.text()).includes("# Simple pricing"));

  const passthrough = await handler(new Request("https://example.com/pricing"));
  assert.equal(passthrough, null);
});

/**
 * Proves the nested-skip helper tracks same-tag depth: a form nested inside a form is removed together with its
 * parent, and the text between the closing tags is not leaked into the output.
 */
test("removes nested chrome tags completely", () => {
  assert.equal(htmlToMarkdown("<form>a<form>b</form>c</form><p>keep</p>"), "keep");
});

/**
 * Proves the attribute reader handles single quotes, whitespace around the equals sign, and unquoted values, which
 * the img renderer depends on for alt and src.
 */
test("renders images with single quotes and spaced equals", () => {
  assert.equal(htmlToMarkdown("<p><img alt='a b' src = 'img.png' ></p>"), "![a b](img.png)");
  assert.equal(htmlToMarkdown("<p><img alt=x src=img.png></p>"), "![x](img.png)");
});

/**
 * Proves the JSON-LD scanner keeps scanning past a non-JSON-LD script and still emits the later JSON-LD block, and
 * that a script left open consumes the rest of the document without throwing.
 */
test("skips non JSON-LD scripts before a JSON-LD block", () => {
  const markdown = htmlToMarkdown("<script>var x=1;</script><script type=\"application/ld+json\">{\"a\":1}</script><p>t</p>");
  assert.ok(markdown.includes("## Structured data"));
  assert.ok(markdown.includes('{"a":1}'));
  assert.ok(!markdown.includes("var x=1"));
  assert.equal(htmlToMarkdown("<script>var x=1;</script<p>t</p>"), "t");
});

/**
 * Proves unknown tags are dropped as markup while their text content is kept, so the tag dispatch leaves custom
 * elements as plain text instead of swallowing them.
 */
test("keeps the text of unknown tags", () => {
  assert.equal(htmlToMarkdown("<custom-el>x</custom-el>"), "x");
  assert.equal(htmlToMarkdown("<p>a<br>b</p><hr><p>c</p>"), "a\nb\n\n---\n\nc");
});
