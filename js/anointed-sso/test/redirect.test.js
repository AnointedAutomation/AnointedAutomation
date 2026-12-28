// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The redirectTo 302 helper resolves a target against the request URL and appends cookies.

import { test } from "node:test";
import assert from "node:assert/strict";
import { redirectTo } from "../src/index.js";

test("redirectTo resolves a relative target against the request, returns 302 and appends cookies", () => {
  const res = redirectTo(new Request("https://app.example/api/auth/anointed/callback"), "/home", ["a=1", "b=2"]);
  assert.equal(res.status, 302);
  assert.equal(res.headers.get("location"), "https://app.example/home");
  assert.deepEqual(res.headers.getSetCookie(), ["a=1", "b=2"]);
  assert.equal(res.headers.get("cache-control"), "no-store");
});

test("redirectTo keeps an absolute target unchanged", () => {
  const res = redirectTo(new Request("https://app.example/"), "https://other.example/x");
  assert.equal(res.status, 302);
  assert.equal(res.headers.get("location"), "https://other.example/x");
});

test("redirectTo rejects an empty target with a config error", () => {
  assert.throws(() => redirectTo(new Request("https://app.example/"), ""), { code: "config" });
});

test("redirectTo rejects a non-string target", () => {
  assert.throws(() => redirectTo(new Request("https://app.example/"), null), { code: "config" });
  assert.throws(() => redirectTo(new Request("https://app.example/"), 7), { code: "config" });
});
