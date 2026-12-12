// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { DEFAULT_AGENT_TOKEN, parseRobots } from "../src/index.js";

// Proves the longest matching path wins, so a site can allow one path back inside a closed folder.
test("the longest robots path wins", () => {
  const rules = parseRobots("User-agent: *\nDisallow: /private\nAllow: /private/open\n", DEFAULT_AGENT_TOKEN);

  assert.equal(rules.isAllowed("/private/secret"), false);
  assert.equal(rules.isAllowed("/private/open"), true);
});

// Proves an Allow wins a tie with a Disallow of the same length, as RFC 9309 says.
test("an allow wins a robots tie", () => {
  const rules = parseRobots("User-agent: *\nDisallow: /same\nAllow: /same\n", DEFAULT_AGENT_TOKEN);

  assert.equal(rules.isAllowed("/same"), true);
});

// Proves the asterisk and the dollar sign match as RFC 9309 defines them, and no further.
test("a robots wildcard and dollar match as RFC 9309 says", () => {
  const rules = parseRobots("User-agent: *\nDisallow: /*.pdf$\n", DEFAULT_AGENT_TOKEN);

  assert.equal(rules.isAllowed("/guide.pdf"), false);
  assert.equal(rules.isAllowed("/guide.pdf?v=2"), true);
  assert.equal(rules.isAllowed("/guide.pdf.html"), true);
});

// Proves a group that names our crawler beats the star group, so a site can talk to us directly.
test("a specific robots agent group beats the star group", () => {
  const rules = parseRobots(
    "User-agent: *\nDisallow: /\n\nUser-agent: anointed-a11y-audit\nAllow: /\n",
    DEFAULT_AGENT_TOKEN,
  );

  assert.equal(rules.isAllowed("/anything"), true);
});
