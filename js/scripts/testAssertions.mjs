// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Shared assertions for the SSO kits so the same contract is checked once, not copied per package. Not shipped in any package.

import assert from "node:assert/strict";

/**
 * @summary    Assert the rendered button shows the label, the class and the disabled state.
 * @param {string} html The server-rendered markup.
 * @param {string} label The button text.
 * @param {string} className The class the caller passed.
 * @returns {void}
 */
export function assertLabelClassAndDisabled(html, label, className) {
  assert.ok(html.includes(`>${label}<`));
  assert.ok(html.includes(`class="${className}"`));
  assert.ok(!html.includes("border-radius"));
  assert.match(html, /disabled/);
}

/**
 * @summary    Exercise signIn twice and assert the start route and the encoded return target.
 * @param {(returnTo?: string) => void} signIn The hook or composable navigator.
 * @param {string[]} visited The navigation log.
 * @param {string} startUrl The start route.
 * @returns {void}
 */
export function exerciseSignIn(signIn, visited, startUrl) {
  signIn();
  signIn("/orders?tab=open");
  assert.deepEqual(visited, [startUrl, `${startUrl}?returnTo=%2Forders%3Ftab%3Dopen`]);
}

/**
 * @summary    Assert buildStartUrl keeps the query and hash and rejects invalid input.
 * @param {(startUrl: string, returnTo?: string | null, returnToParam?: string) => string} buildStartUrl The URL builder.
 * @param {string} startUrl The start route.
 * @returns {void}
 */
export function assertBuildStartUrl(buildStartUrl, startUrl) {
  assert.equal(buildStartUrl("https://api.example/start?x=1#h", "/p"), "https://api.example/start?x=1&returnTo=%2Fp#h");
  assert.equal(buildStartUrl(startUrl, null), startUrl);
  assert.throws(() => buildStartUrl(startUrl, 5), /returnTo must be a string/);
  assert.throws(() => buildStartUrl(startUrl, "/p", ""), /returnToParam/);
}
