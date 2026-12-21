// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import { isAbsoluteHttpUrl } from "../src/url.js";

/** Proves an absolute http or https URL is accepted. */
test("isAbsoluteHttpUrl_absoluteHttps_true", () => {
  assert.equal(isAbsoluteHttpUrl("https://a.test/x"), true);
});

/** Proves a relative path, another scheme, an empty string and a non-string are refused. */
test("isAbsoluteHttpUrl_notAbsoluteHttp_false", () => {
  for (const value of ["/x", "mailto:a@b.test", "", 42]) {
    assert.equal(isAbsoluteHttpUrl(value), false, String(value));
  }
});
