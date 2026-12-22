// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// The shared `buildStartUrl` / `requireStartUrl` used by @anointedautomation/sso-react, @anointedautomation/sso-vue
// and @anointedautomation/sso-sveltekit.

import { test } from "node:test";
import assert from "node:assert/strict";
import { buildStartUrl, requireStartUrl } from "../src/startUrl.js";

const START = "/api/auth/anointed/start";

test("buildStartUrl returns the start URL unchanged when there is no returnTo", () => {
  assert.equal(buildStartUrl(START), START);
  assert.equal(buildStartUrl(START, null), START);
  assert.equal(buildStartUrl(START, undefined), START);
});

test("buildStartUrl appends returnTo as a query item and keeps existing query and hash", () => {
  assert.equal(buildStartUrl(START, "/dashboard"), "/api/auth/anointed/start?returnTo=%2Fdashboard");
  assert.equal(buildStartUrl(`${START}?x=1#h`, "/p"), "/api/auth/anointed/start?x=1&returnTo=%2Fp#h");
});

test("buildStartUrl honours returnToParam", () => {
  assert.equal(buildStartUrl(START, "/a b", "next"), "/api/auth/anointed/start?next=%2Fa%20b");
  assert.equal(buildStartUrl(`${START}?x=1`, "/o", "next"), "/api/auth/anointed/start?x=1&next=%2Fo");
});

test("buildStartUrl keeps a relative start URL relative", () => {
  assert.equal(buildStartUrl("/auth/start", "/dashboard"), "/auth/start?returnTo=%2Fdashboard");
});

test("requireStartUrl rejects missing or blank startUrl", () => {
  assert.throws(() => requireStartUrl(undefined), /startUrl is required/);
  assert.throws(() => requireStartUrl(""), /startUrl is required/);
  assert.throws(() => requireStartUrl("   "), /startUrl is required/);
  assert.equal(requireStartUrl("/start"), "/start");
});

test("buildStartUrl rejects non-string returnTo", () => {
  assert.throws(() => buildStartUrl(START, 5), /returnTo must be a string/);
});

test("buildStartUrl rejects blank returnToParam", () => {
  assert.throws(() => buildStartUrl(START, "/p", ""), /returnToParam/);
  assert.throws(() => buildStartUrl(START, "/p", "   "), /returnToParam/);
});
