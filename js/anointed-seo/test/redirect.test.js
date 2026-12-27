// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  RedirectEngine,
  RedirectRule,
  RedirectTable,
  TrailingSlashMode,
  canonicalizePath,
  canonicalizeUrl,
  createExpressRedirectHandler,
  createNextRedirectMiddleware,
  isTrackingParameter,
  toNextRedirects,
} from "../src/redirects.js";

test("an exact rule applies", () => {
  const result = new RedirectTable().add("/old", "/new").apply("/old");

  assert.equal(result.applies, true);
  assert.equal(result.location, "/new");
  assert.equal(result.statusCode, 301);
  assert.equal(result.loop, false);
});

test("308 is kept", () => {
  const result = new RedirectTable().add("/old", "/new", 308).apply("/old");

  assert.equal(result.statusCode, 308);
});

test("query and trailing slash are ignored for matching", () => {
  const result = new RedirectTable().add("/old/", "/new").apply("/old?utm_source=mail");

  assert.equal(result.applies, true);
  assert.equal(result.location, "/new");
});

test("a chain collapses to its final target", () => {
  const table = new RedirectTable().add("/a", "/b").add("/b", "/c");
  const result = table.apply("/a");

  assert.equal(result.location, "/c");
  assert.deepEqual(result.chain, ["/a", "/b"]);
  assert.equal(result.loop, false);
});

test("a loop is detected", () => {
  const table = new RedirectTable().add("/a", "/b").add("/b", "/a");
  const result = table.apply("/a");

  assert.equal(result.loop, true);
  assert.ok(result.chain.includes("/a"));
});

test("a wildcard carries the remainder", () => {
  const result = new RedirectTable().add("/old/*", "/new/*").apply("/old/products/shoe");

  assert.equal(result.location, "/new/products/shoe");
});

test("an unmatched path does not apply", () => {
  const result = new RedirectTable().add("/old", "/new").apply("/other");

  assert.equal(result.applies, false);
  assert.equal(result.location, null);
  assert.equal(result.statusCode, 0);
});

test("duplicate, invalid and self rules are rejected", () => {
  const table = new RedirectTable().add("/old", "/new");

  assert.throws(() => table.add("/old/", "/other"), TypeError);
  assert.throws(() => new RedirectRule("/old", "/new", 302), TypeError);
  assert.throws(() => new RedirectRule("/old", "/old"), TypeError);
  assert.throws(() => new RedirectRule("/old", "//evil.com"), TypeError);
  assert.throws(() => new RedirectRule("/old", "/\\evil.com"), TypeError);
  assert.throws(() => new RedirectRule("/old", "\\evil.com"), TypeError);
});

test("a wildcard remainder cannot escape the origin", () => {
  const result = new RedirectTable().add("/old/*", "/*").apply("/old///evil.com");

  assert.equal(result.applies, true);
  assert.equal(result.location, "/evil.com");
});

test("canonicalizePath collapses leading slashes and backslashes", () => {
  assert.equal(canonicalizePath("//evil.com/"), "/evil.com");
  assert.equal(canonicalizePath("/\\evil.com/"), "/evil.com");
});

test("the engine cannot build a scheme-relative location", () => {
  const engine = new RedirectEngine(new RedirectTable().add("/old/*", "/*"), "https://example.com");

  assert.equal(engine.evaluate("/old//evil.com").location, "https://example.com/evil.com");
});

test("canonicalizeUrl lowercases the host and drops tracking", () => {
  const canonical = canonicalizeUrl("https://Example.COM:443/Path/?utm_source=mail&b=2&a=1#top");

  assert.equal(canonical, "https://example.com/Path?a=1&b=2");
});

test("canonicalizePath handles trailing slash and query", () => {
  assert.equal(canonicalizePath("/Shop/Shoe/?utm_source=x&b=2&a=1"), "/Shop/Shoe?a=1&b=2");
});

test("canonicalizePath can add a trailing slash", () => {
  assert.equal(canonicalizePath("/shop", { trailingSlash: TrailingSlashMode.Add }), "/shop/");
});

test("tracking parameters are recognised", () => {
  assert.equal(isTrackingParameter("utm_campaign"), true);
  assert.equal(isTrackingParameter("fbclid"), true);
  assert.equal(isTrackingParameter("page"), false);
});

test("kept parameters survive removal", () => {
  const canonical = canonicalizePath("/page?utm_source=mail&fbclid=1", {
    keepQueryParameters: new Set(["utm_source"]),
  });

  assert.equal(canonical, "/page?utm_source=mail");
});

test("the engine resolves against the origin", () => {
  const engine = new RedirectEngine(new RedirectTable().add("/old", "/new"), "https://example.com");

  assert.equal(engine.evaluate("/old").location, "https://example.com/new");
});

test("validate finds loops and chains across the whole table", () => {
  const table = new RedirectTable().add("/a", "/b").add("/b", "/c").add("/x", "/y").add("/y", "/x");

  const report = table.validate();

  assert.equal(report.passed, false);
  assert.ok(report.findings.some((finding) => finding.code === "redirect.chain" && finding.severity === "warning"));
  assert.ok(report.findings.some((finding) => finding.code === "redirect.loop" && finding.severity === "error"));
});

/**
 * Proves an absolute URL with an empty path is canonicalized as the root path, so `https://example.com` and
 * `https://example.com/` share one spelling.
 */
test("canonicalizeUrl treats a URL without a path as the root", () => {
  assert.equal(canonicalizeUrl("https://example.com"), "https://example.com/");
  assert.equal(canonicalizeUrl("https://example.com"), canonicalizeUrl("https://example.com/"));
});

test("canonicalizeUrl can lowercase the path", () => {
  assert.equal(canonicalizeUrl("https://Example.com/Shop/Shoe", { lowercasePath: true }), "https://example.com/shop/shoe");
});

test("the Express handler redirects a matched path", () => {
  const redirects = [];
  let nextCalled = false;
  const handler = createExpressRedirectHandler(new RedirectTable().add("/old", "/new"));
  handler(
    { method: "GET", originalUrl: "/old" },
    { redirect: (statusCode, location) => redirects.push([statusCode, location]) },
    () => {
      nextCalled = true;
    },
  );

  assert.deepEqual(redirects, [[301, "/new"]]);
  assert.equal(nextCalled, false);
});

test("the Express handler passes unmatched paths on", () => {
  let nextCalled = false;
  const handler = createExpressRedirectHandler(new RedirectTable().add("/old", "/new"));
  handler({ method: "GET", originalUrl: "/other" }, { redirect: () => {} }, () => {
    nextCalled = true;
  });

  assert.equal(nextCalled, true);
});

test("the Express handler enforces canonical paths when asked", () => {
  const redirects = [];
  const handler = createExpressRedirectHandler(new RedirectTable(), { enforceCanonical: true });
  handler(
    { method: "GET", originalUrl: "/x/?utm_source=mail" },
    { redirect: (statusCode, location) => redirects.push([statusCode, location]) },
    () => {},
  );

  assert.deepEqual(redirects, [[301, "/x"]]);
});

test("the Express handler leaves an already canonical path alone", () => {
  const redirects = [];
  let nextCalled = false;
  const handler = createExpressRedirectHandler(new RedirectTable(), { enforceCanonical: true });
  handler(
    { method: "GET", originalUrl: "/x" },
    { redirect: (statusCode, location) => redirects.push([statusCode, location]) },
    () => {
      nextCalled = true;
    },
  );

  assert.deepEqual(redirects, []);
  assert.equal(nextCalled, true);
});

test("next.config redirects convert wildcards", () => {
  const redirects = toNextRedirects(new RedirectTable().add("/old/*", "/new/*"));

  assert.deepEqual(redirects, [{ source: "/old/:path*", destination: "/new/:path*", permanent: true }]);
});

test("the Next helper returns a redirect descriptor", () => {
  const middleware = createNextRedirectMiddleware(new RedirectTable().add("/old", "/new"));

  assert.deepEqual(middleware("/old"), { redirect: { destination: "/new", statusCode: 301 } });
  assert.equal(middleware("/other"), null);
});
